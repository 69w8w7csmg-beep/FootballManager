// מטרה: הכתובות שהאתר פונה אליהן. כל כתובת קוראת לאותה פעולה בשרת שגם ה־WPF משתמש בה.
// מי משתמש: site.js ו־content.js.
// פעולות: MapFootballManagerWebApi, ProtectedResult וקריאת עוגיית Session.
// תלויות: HttpContext, IFootballManagerService ו־FootballManagerService.
// התיקייה: Web = הכתובות שהאתר פונה אליהן (HTTP).
// האסימון נשמר בעוגייה (cookie) בדפדפן, ולכן ה־JavaScript לא רואה אותו.
// מושגים שחובה לדעת בקובץ הזה:
// - HTTP = הדרך שבה לקוח שולח בקשה (request) והשרת מחזיר תשובה (response). GET קורא, POST שולח, PUT שומר, DELETE מוחק.
// - נקודת קצה (Endpoint) = כתובת בשרת שמבצעת פעולה אחת, למשל הכתובת של רשימת השחקנים.
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - עוגייה (cookie) = ערך קטן שהדפדפן שומר ושולח לשרת בכל בקשה. HttpOnly אומר ש־JavaScript לא יכול לקרוא אותה.
// - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - Delegate = משתנה שמחזיק פעולה, וכך מעבירים פעולה כפרמטר. Func מחזיר ערך, ו־Action לא מחזיר.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;
using FootballManager.WCF.Contracts;
using FootballManager.WCF.Services;

namespace FootballManager.WCF.Web;

/// <summary>מחלקה סטטית (static): נקודות הקצה (Endpoints) של האתר. מחברת בין כתובות HTTP לבין הפעולות של FootballManagerService.</summary>
public static class FootballManagerWebApi
{
    // השם של העוגייה ששומרת את האסימון.
    private const string SessionCookie = "fm_session";

    /// <summary>רושמת את כל הכתובות. נקראת פעם אחת מ־Program.cs.</summary>
    public static void MapFootballManagerWebApi(this WebApplication app)
    {
        // האם השרת והמסד מוכנים.
        app.MapGet("/api/status", (IServiceProvider services) =>
            Results.Ok(WithService(services, service => service.GetServiceStatus())));

        // מי מחובר עכשיו.
        app.MapGet("/api/session", (HttpContext context, IServiceProvider services) =>
        {
            var result = WithService(services, service => service.GetCurrentSession(Token(context)));
            return result.Succeeded ? Results.Ok(PublicSession(result)) : Results.Unauthorized();
        });

        // הרשמה.
        app.MapPost("/api/auth/register", (RegisterRequestDto request, IServiceProvider services) =>
            Results.Ok(WithService(services, service => service.Register(request))));

        // התחברות. אם הצליחה, האסימון נשמר בעוגייה (cookie).
        app.MapPost("/api/auth/login", (LoginRequestDto request, HttpContext context, IServiceProvider services) =>
        {
            var result = WithService(services, service => service.Login(request));
            if (!result.Succeeded)
            {
                return Results.Ok(PublicSession(result));
            }

            context.Response.Cookies.Append(SessionCookie, result.SessionToken, new CookieOptions
            {
                // HttpOnly = קוד JavaScript לא יכול לקרוא את העוגייה. SameSite Strict = הדפדפן לא שולח אותה בבקשות שמגיעות מאתר אחר.
                HttpOnly = true,
                Secure = context.Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                IsEssential = true,
                Path = "/",
                MaxAge = TimeSpan.FromHours(8)
            });
            return Results.Ok(PublicSession(result));
        });

        // התנתקות ומחיקת העוגייה.
        app.MapPost("/api/auth/logout", (HttpContext context, IServiceProvider services) =>
        {
            var result = WithService(services, service => service.Logout(Token(context)));
            context.Response.Cookies.Delete(SessionCookie, new CookieOptions { Path = "/", SameSite = SameSiteMode.Strict });
            return Results.Ok(result);
        });

        // רשימת השחקנים, עם סינון. פתוח לכולם.
        app.MapGet("/api/players", (
            string? searchText,
            string? position,
            int? minimumRating,
            int? maximumRating,
            IServiceProvider services) => Results.Ok(WithService(services, service =>
                service.GetPlayers(searchText ?? string.Empty, position ?? string.Empty,
                    minimumRating ?? 0, maximumRating ?? 100))));

        // רשימת הקבוצות. פתוח לכולם.
        app.MapGet("/api/teams", (IServiceProvider services) =>
            Results.Ok(WithService(services, service => service.GetTeams())));

        // הסגל של קבוצה. {teamId:int} הוא מספר שמגיע מתוך הכתובת.
        app.MapGet("/api/teams/{teamId:int}/roster", (int teamId, IServiceProvider services) =>
            Results.Ok(WithService(services, service => service.GetTeamRoster(teamId))));

        // המועדפים של השחקן המחובר: הצגה, הוספה והסרה.
        app.MapGet("/api/favorites", (HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.GetMyFavorites(Token(context))));

        // הוספה למועדפים.
        app.MapPost("/api/favorites/{playerId:int}", (int playerId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.AddFavorite(Token(context), playerId)));

        // הסרה מהמועדפים.
        app.MapDelete("/api/favorites/{playerId:int}", (int playerId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.RemoveFavorite(Token(context), playerId)));

        // דף הניהול של האדמין: רשימת החשבונות.
        app.MapGet("/api/admin/users", (HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.GetManagedUsers(Token(context))));

        // האדמין יוצר חשבון.
        app.MapPost("/api/admin/users", (CreateManagedUserRequestDto request, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.CreateManagedUser(Token(context), request)));

        // האדמין מוחק חשבון.
        app.MapDelete("/api/admin/users/{userId:int}", (int userId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.DeleteManagedUser(Token(context), userId)));

        // האדמין משנה תפקיד.
        app.MapPost("/api/admin/users/{userId:int}/role", (int userId, RoleChangeRequest request, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.UpdateUserRole(Token(context), userId, request.Role)));

        // האדמין חוסם או מבטל חסימה.
        app.MapPost("/api/admin/users/{userId:int}/block", (int userId, BlockUserRequest request, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.SetUserBlocked(Token(context), userId, request.IsBlocked)));

        // הפעולות של המאמן: שמירת שחקן.
        app.MapPost("/api/manager/players", (PlayerDto player, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.SavePlayer(Token(context), player)));

        // מחיקת שחקן.
        app.MapDelete("/api/manager/players/{playerId:int}", (int playerId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.DeletePlayer(Token(context), playerId)));

        // שמירת קבוצה.
        app.MapPost("/api/manager/teams", (TeamDto team, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.SaveTeam(Token(context), team)));

        // מחיקת קבוצה.
        app.MapDelete("/api/manager/teams/{teamId:int}", (int teamId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.DeleteTeam(Token(context), teamId)));

        // הוספת שחקן לסגל.
        app.MapPost("/api/manager/teams/{teamId:int}/players/{playerId:int}", (int teamId, int playerId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.AddPlayerToTeam(Token(context), teamId, playerId)));

        // הסרת שחקן מהסגל.
        app.MapDelete("/api/manager/teams/{teamId:int}/players/{playerId:int}", (int teamId, int playerId, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.RemovePlayerFromTeam(Token(context), teamId, playerId)));

        // משחקים: הצגה, שמירה ומחיקה.
        app.MapGet("/api/matches", (HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.GetMatches(Token(context), string.Empty, null)));
        app.MapPost("/api/matches", (MatchDto match, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.SaveMatch(Token(context), match)));
        app.MapDelete("/api/matches/{id:int}", (int id, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.DeleteMatch(Token(context), id)));

        // העברות: הצגה, שמירה ומחיקה.
        app.MapGet("/api/transfers", (HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.GetTransfers(Token(context))));
        app.MapPost("/api/transfers", (TransferDto transfer, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.SaveTransfer(Token(context), transfer)));
        app.MapDelete("/api/transfers/{id:int}", (int id, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.DeleteTransfer(Token(context), id)));

        // סטטיסטיקות: הצגה, שמירה ומחיקה.
        app.MapGet("/api/statistics", (HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.GetPlayerStatistics(Token(context))));
        app.MapPost("/api/statistics", (PlayerStatisticDto statistic, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.SavePlayerStatistic(Token(context), statistic)));
        app.MapDelete("/api/statistics/{id:int}", (int id, HttpContext context, IServiceProvider services) =>
            ProtectedResult(services, service => service.DeletePlayerStatistic(Token(context), id)));
    }

    /// <summary>מפעילה פעולה אחת בשרת ומחזירה את התוצאה. Func הוא Delegate: הפעולה מגיעה כפרמטר. T היא גנריות: מתאים לכל סוג תשובה.</summary>
    private static T WithService<T>(IServiceProvider services, Func<FootballManagerService, T> action)
    {
        using var scope = services.CreateScope();
        return action(scope.ServiceProvider.GetRequiredService<FootballManagerService>());
    }

    /// <summary>אותו דבר, אבל לפעולה שדורשת הרשאה. מחזירה גם את הקוד: 200, 401 או 403.</summary>
    /// <param name="services">המקום שממנו מקבלים את המחלקות שנרשמו ב־Program.cs (הזרקת תלויות).</param>
    /// <param name="action">הפעולה שתרוץ אם יש הרשאה.</param>
    /// <returns>התשובה של השרת עם קוד HTTP.</returns>
    private static IResult ProtectedResult<T>(IServiceProvider services, Func<IFootballManagerService, T> action)
    {
        using var scope = services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FootballManagerService>();
        var result = action(service);
        return Results.Json(result, statusCode: (int)service.ResponseStatus);
    }

    /// <summary>קוראת את האסימון מהעוגייה.</summary>
    private static string Token(HttpContext context) => context.Request.Cookies[SessionCookie] ?? string.Empty;

    /// <summary>עותק של התשובה בלי האסימון, כדי שהוא לא יגיע ל־JavaScript.</summary>
    private static LoginResponseDto PublicSession(LoginResponseDto result) => new()
    {
        Succeeded = result.Succeeded,
        Message = result.Message,
        Username = result.Username,
        Role = result.Role
    };

    /// <summary>רשומה (record): מה שהאתר שולח כשמשנים תפקיד.</summary>
    public sealed record RoleChangeRequest(string Role);
    /// <summary>רשומה (record): מה שהאתר שולח כשחוסמים חשבון.</summary>
    public sealed record BlockUserRequest(bool IsBlocked);
}

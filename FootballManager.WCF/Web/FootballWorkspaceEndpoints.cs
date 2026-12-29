// מטרה: הכתובת שדרכה workspace.js עובד כשהוא רץ בדפדפן.
// מי משתמש: workspace.js. בתוך WPF ובאפליקציה הוא עובר דרך WCF ולא דרך הכתובת הזאת.
// פעולות: MapFootballWorkspace רושמת את הכתובת /api/workspace.
// תלויות: FootballManagerService ו־FootballHubRequestDto.
// התיקייה: Web = הכתובות שהאתר פונה אליהן (HTTP).
// מושגים שחובה לדעת בקובץ הזה:
// - HTTP = הדרך שבה לקוח שולח בקשה (request) והשרת מחזיר תשובה (response). GET קורא, POST שולח, PUT שומר, DELETE מוחק.
// - נקודת קצה (Endpoint) = כתובת בשרת שמבצעת פעולה אחת, למשל הכתובת של רשימת השחקנים.
// - עוגייה (cookie) = ערך קטן שהדפדפן שומר ושולח לשרת בכל בקשה. HttpOnly אומר ש־JavaScript לא יכול לקרוא אותה.
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;
using FootballManager.WCF.Services;

namespace FootballManager.WCF.Web;

/// <summary>מחלקה סטטית (static): מחברת בין הדפדפן לבין הפעולה FootballHubAsync.</summary>
public static class FootballWorkspaceEndpoints
{
    /// <summary>רושמת את הכתובת /api/workspace. נקראת פעם אחת מ־Program.cs.</summary>
    public static void MapFootballWorkspace(this WebApplication app)
    {
        app.MapPost("/api/workspace", async (FootballHubRequestDto request, HttpContext context, FootballManagerService service) =>
        {
            var result = await service.FootballHubAsync(context.Request.Cookies["fm_session"] ?? "", request);
            // אחרי כניסה או הרשמה שומרים את האסימון בעוגייה ומוחקים אותו מהתשובה.
            if (result.SessionToken.Length > 0)
            {
                context.Response.Cookies.Append("fm_session", result.SessionToken, new CookieOptions
                {
                    HttpOnly = true, Secure = context.Request.IsHttps, SameSite = SameSiteMode.Strict,
                    Path = "/", MaxAge = TimeSpan.FromHours(8), IsEssential = true
                });
                result.SessionToken = "";
            }
            // בהתנתקות מוחקים את העוגייה.
            if (request.Action == "logout") context.Response.Cookies.Delete("fm_session");
            // no-store = הדפדפן לא שומר את התשובה, כי יש בה מידע אישי.
            context.Response.Headers.CacheControl = "no-store";
            return Results.Json(result, statusCode: result.Status);
        });
    }
}

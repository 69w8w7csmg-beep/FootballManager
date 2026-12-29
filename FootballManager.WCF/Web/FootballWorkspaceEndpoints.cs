// מה הקובץ עושה: הכתובת שדרכה workspace.js עובד כשהוא רץ בדפדפן.
// התיקייה: Web = הכתובות שהאתר פונה אליהן (HTTP).
// מי משתמש בו: workspace.js. בתוך WPF ובאפליקציה הוא עובר דרך WCF ולא דרך הכתובת הזאת.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;
using FootballManager.WCF.Services;

namespace FootballManager.WCF.Web;

/// <summary>מחברת בין הדפדפן לבין הפעולה FootballHubAsync.</summary>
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

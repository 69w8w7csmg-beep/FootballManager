using FootballManager.Contracts;
using FootballManager.WCF.Services;

namespace FootballManager.WCF.Web;

/// <summary>מתאם דפדפן לחוזה סביבת הכדורגל; אסימון האתר נשמר בעוגייה שאינה נגישה ל־JavaScript.</summary>
public static class FootballWorkspaceEndpoints
{
    public static void MapFootballWorkspace(this WebApplication app)
    {
        app.MapPost("/api/workspace", async (FootballHubRequestDto request, HttpContext context, FootballManagerService service) =>
        {
            var result = await service.FootballHubAsync(context.Request.Cookies["fm_session"] ?? "", request);
            if (result.SessionToken.Length > 0)
            {
                context.Response.Cookies.Append("fm_session", result.SessionToken, new CookieOptions
                {
                    HttpOnly = true, Secure = context.Request.IsHttps, SameSite = SameSiteMode.Strict,
                    Path = "/", MaxAge = TimeSpan.FromHours(8), IsEssential = true
                });
                result.SessionToken = "";
            }
            if (request.Action == "logout") context.Response.Cookies.Delete("fm_session");
            context.Response.Headers.CacheControl = "no-store";
            return Results.Json(result, statusCode: result.Status);
        });
    }
}

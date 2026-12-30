// מטרה: הכתובות של נתוני הכדורגל האמיתיים באתר.
// מי משתמש: football.js ו־player-performance.js, בעמוד football.html.
// פעולות: MapFootballFeed רושמת את הכתובות, ValidSeason בודקת ליגה ועונה, ReadAsync מביאה נתונים.
// תלויות: FootballFeed ו־LineupEndpoints.
// התיקייה: Web = הכתובות שהאתר פונה אליהן (HTTP).
// הדפדפן פונה לשרת שלנו, והשרת פונה ל־API-Football. כך המפתח נשאר בשרת.
// מושגים שחובה לדעת בקובץ הזה:
// - HTTP = הדרך שבה לקוח שולח בקשה (request) והשרת מחזיר תשובה (response). GET קורא, POST שולח, PUT שומר, DELETE מוחק.
// - נקודת קצה (Endpoint) = כתובת בשרת שמבצעת פעולה אחת, למשל הכתובת של רשימת השחקנים.
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - מפתח API ומשתנה סביבה = המפתח מזהה אותנו אצל שירות חיצוני. הוא נשמר בהגדרות Windows (environment variable) ולא בקוד.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.WCF.Services;

namespace FootballManager.WCF.Web;

/// <summary>מחלקה סטטית (static): נקודות הקצה (Endpoints) של נתוני הכדורגל האמיתיים. מחברת בין כתובות HTTP לבין FootballFeed.</summary>
public static class FootballFeedEndpoints
{
    // הליגות שמוצגות באתר. המספר הוא המספר של הליגה אצל API-Football.
    private static readonly Dictionary<int, string> Leagues = new()
    {
        [383] = "ליגת העל בישראל", [39] = "פרמייר ליג", [140] = "לה ליגה",
        [135] = "סרייה א׳", [78] = "בונדסליגה", [61] = "ליג 1"
    };

    /// <summary>רושמת את כל הכתובות. נקראת פעם אחת מ־Program.cs.</summary>
    public static void MapFootballFeed(this WebApplication app)
    {
        // הנתונים לפתיחת הדף: ליגות, עונה ומערכים. לא פונה לספק.
        app.MapGet("/api/football/catalog", (IConfiguration configuration) =>
        {
            var now = DateTime.UtcNow;
            // עונת כדורגל מתחילה בקיץ, ולכן עד יולי העונה היא של השנה הקודמת.
            var currentSeason = now.Month < 7 ? now.Year - 1 : now.Year;
            var configuredSeason = configuration.GetValue("FootballFeed:DefaultSeason", currentSeason);
            return Results.Ok(new
            {
                season = configuredSeason >= 2000 && configuredSeason <= now.Year ? configuredSeason : currentSeason,
                leagues = Leagues.Select(entry => new { id = entry.Key, name = entry.Value }),
                formations = LineupEndpoints.Formations
            });
        });
        // המשחקים של ליגה בעונה.
        app.MapGet("/api/football/matches", (int league, int season, FootballFeed feed, CancellationToken token) =>
            ValidSeason(league, season)
                ? ReadAsync(feed, FormattableString.Invariant($"fixtures?league={league}&season={season}&timezone=Asia%2FJerusalem"), 10, token)
                : Task.FromResult(Invalid()));
        // הקבוצות של ליגה בעונה.
        app.MapGet("/api/football/teams", (int league, int season, FootballFeed feed, CancellationToken token) =>
            ValidSeason(league, season)
                ? ReadAsync(feed, $"teams?league={league}&season={season}", 60, token)
                : Task.FromResult(Invalid()));
        // טבלת הליגה בעונה: מקום, קבוצה, נקודות ומשחקים.
        app.MapGet("/api/football/standings", (int league, int season, FootballFeed feed, CancellationToken token) =>
            ValidSeason(league, season)
                ? ReadAsync(feed, $"standings?league={league}&season={season}", 60, token)
                : Task.FromResult(Invalid()));
        // הסגל של קבוצה.
        app.MapGet("/api/football/squad/{team:int}", (int team, FootballFeed feed, CancellationToken token) =>
            team > 0 ? ReadAsync(feed, $"players/squads?team={team}", 60, token) : Task.FromResult(Invalid()));
        // ההרכבים שפורסמו למשחק.
        app.MapGet("/api/football/lineups/{match:int}", (int match, FootballFeed feed, CancellationToken token) =>
            match > 0 ? ReadAsync(feed, $"fixtures/lineups?fixture={match}", 10, token) : Task.FromResult(Invalid()));
        // הביצועים של השחקנים במשחק.
        app.MapGet("/api/football/match-players/{match:int}", (int match, FootballFeed feed, CancellationToken token) =>
            match > 0 ? ReadAsync(feed, $"fixtures/players?fixture={match}", 60, token) : Task.FromResult(Invalid()));
        // אירועי המשחק: שערים, כרטיסים וחילופים.
        app.MapGet("/api/football/events/{match:int}", (int match, FootballFeed feed, CancellationToken token) =>
            match > 0 ? ReadAsync(feed, $"fixtures/events?fixture={match}", 10, token) : Task.FromResult(Invalid()));
        // הנתונים של שחקן בעונה.
        app.MapGet("/api/football/player-season", (int player, int league, int season, FootballFeed feed, CancellationToken token) =>
            player > 0 && ValidSeason(league, season)
                ? ReadAsync(feed, $"players?id={player}&league={league}&season={season}", 60, token)
                : Task.FromResult(Invalid()));
        // הכתובות של תכנון ההרכב. הקוד שלהן ב־LineupEndpoints.cs.
        app.MapLineupPlans();
    }

    /// <summary>בדיקת תקינות (validation): הליגה מוכרת והעונה הגיונית.</summary>
    private static bool ValidSeason(int league, int season) =>
        Leagues.ContainsKey(league) && season >= 2000 && season <= DateTime.UtcNow.Year;

    /// <summary>תשובה לבקשה לא תקינה: קוד 400 והודעה.</summary>
    private static IResult Invalid() => Results.BadRequest(new { message = "הליגה, העונה או המזהה אינם תקינים." });

    /// <summary>מביאה נתונים מ־FootballFeed ומחזירה אותם. אם הייתה שגיאה, מחזירה את הקוד וההודעה.</summary>
    private static async Task<IResult> ReadAsync(FootballFeed feed, string path, int cacheMinutes, CancellationToken token)
    {
        try { return Results.Ok(await feed.GetAsync(path, TimeSpan.FromMinutes(cacheMinutes), token)); }
        catch (FootballFeedException error)
        {
            return Results.Json(new { message = error.Message }, statusCode: error.Status);
        }
    }
}

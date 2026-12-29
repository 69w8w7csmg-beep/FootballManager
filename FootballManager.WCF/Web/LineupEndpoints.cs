// מטרה: הכתובות של תכנון ההרכב באתר, והבדיקות של ההרכב.
// מי משתמש: lineup-planner.js. גם FootballManagerService.FootballHub.cs משתמש בבדיקת ההרכב שכאן.
// פעולות: MapLineupPlans רושמת טעינה, שמירה ועצה. CheckPlanAsync בודקת את ההרכב.
// תלויות: FootballManagerService, FootballFeed, LineupPlans ו־GeminiChatProvider.
// התיקייה: Web = הכתובות שהאתר פונה אליהן (HTTP).
// מושגים שחובה לדעת בקובץ הזה:
// - HTTP = הדרך שבה לקוח שולח בקשה (request) והשרת מחזיר תשובה (response). GET קורא, POST שולח, PUT שומר, DELETE מוחק.
// - נקודת קצה (Endpoint) = כתובת בשרת שמבצעת פעולה אחת, למשל הכתובת של רשימת השחקנים.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - Delegate = משתנה שמחזיק פעולה, וכך מעבירים פעולה כפרמטר. Func מחזיר ערך, ו־Action לא מחזיר.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Text.Json;
using FootballManager.WCF.Services;

namespace FootballManager.WCF.Web;

/// <summary>מחלקה סטטית (static): טעינה, שמירה ועצת AI להרכב של מאמן.</summary>
public static class LineupEndpoints
{
    // המערכים שאפשר לבחור.
    internal static readonly string[] Formations = ["4-3-3", "4-2-2-2", "4-4-2", "4-2-3-1", "3-5-2", "3-4-3", "5-3-2"];

    /// <summary>רושמת שלוש כתובות: GET טוען הרכב, PUT שומר הרכב, POST מבקש עצה מה־AI.</summary>
    public static void MapLineupPlans(this WebApplication app)
    {
        const string path = "/api/football/plans/{match:int}/{team:int}";
        // טעינת ההרכב השמור.
        app.MapGet(path, (int match, int team, HttpContext context, FootballManagerService service, LineupPlans plans, CancellationToken token) =>
            ForManagerAsync(context, service, match, team, async owner =>
                Results.Ok(new { plan = await plans.LoadAsync(owner, match, team, token) })));
        // בדיקת ההרכב ואז שמירה.
        app.MapPut(path, (int match, int team, LineupPlan plan, HttpContext context, FootballManagerService service,
            FootballFeed feed, LineupPlans plans, CancellationToken token) =>
            ForManagerAsync(context, service, match, team, async owner =>
            {
                await CheckPlanAsync(feed, match, team, plan, token);
                await plans.SaveAsync(owner, match, team, plan, token);
                return Results.Ok(new { message = "תוכנית ההרכב נשמרה בחשבון שלך." });
            }));
        // בדיקת ההרכב ואז בקשת עצה מה־AI.
        app.MapPost(path + "/advice", (int match, int team, LineupPlan plan, HttpContext context, FootballManagerService service,
            FootballFeed feed, GeminiChatProvider ai, CancellationToken token) =>
            ForManagerAsync(context, service, match, team, async _ =>
            {
                var data = await CheckPlanAsync(feed, match, team, plan, token);
                var snapshot = await CreateSnapshotAsync(feed, match, data, plan, token);
                return Results.Ok(new { advice = await ai.AskLineupAsync(snapshot, token) });
            }));
    }

    /// <summary>עוטפת כל פעולה כאן: בודקת הרשאה (מאמן בלבד), מפעילה את הפעולה והופכת חריגות להודעות.
    /// action הוא Delegate: הפעולה שתרוץ רק אם המשתמש מאמן.</summary>
    private static async Task<IResult> ForManagerAsync(HttpContext context, FootballManagerService service,
        int match, int team, Func<int, Task<IResult>> action)
    {
        var owner = service.GetLineupManagerId(context.Request.Cookies["fm_session"] ?? "");
        if (owner is null)
            return Error((int)service.ResponseStatus, service.ResponseStatus == System.Net.HttpStatusCode.Forbidden
                ? "403 · תכנון ההרכב זמין לחשבון מאמן." : "401 · יש להתחבר כמאמן.");
        if (match <= 0 || team <= 0) return Error(400, "יש לבחור משחק וקבוצה תקינים.");
        try { return await action(owner.Value); }
        catch (FootballFeedException error) { return Error(error.Status, error.Message); }
        catch (GeminiChatException error) { return Error((int)error.Status, error.Message); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        { return Error(503, "לא ניתן לגשת לתוכנית ההרכב השמורה כרגע."); }
    }

    /// <summary>בדיקת תקינות (validation) של הרכב: מערך קיים, 11 פותחים, עד 12 מחליפים, בלי כפילויות, כולם מהסגל ושוער בעמדה הראשונה.</summary>
    internal static async Task<PlanData> CheckPlanAsync(FootballFeed feed, int match, int team, LineupPlan plan, CancellationToken token)
    {
        if (!Formations.Contains(plan.Formation) || plan.Starters?.Length != 11 || plan.Bench is null || plan.Bench.Length > 12)
            throw new FootballFeedException(400, "בחר מערך, 11 פותחים ועד 12 מחליפים.");
        var ids = plan.Starters.Concat(plan.Bench).ToArray();
        if (ids.Any(id => id <= 0) || ids.Distinct().Count() != ids.Length)
            throw new FootballFeedException(400, "כל שחקן יכול להופיע פעם אחת בלבד בהרכב או בספסל.");

        // מוודאים שהקבוצה באמת משחקת במשחק הזה.
        var result = await feed.GetAsync($"fixtures?id={match}", TimeSpan.FromMinutes(15), token);
        var fixture = result.EnumerateArray().FirstOrDefault();
        var teams = Property(fixture, "teams");
        var home = Int(Property(teams, "home"), "id");
        var away = Int(Property(teams, "away"), "id");
        if (team != home && team != away || home <= 0 || away <= 0)
            throw new FootballFeedException(400, "הקבוצה שנבחרה אינה חלק מהמשחק.");

        // מוודאים שכל השחקנים באמת בסגל.
        var squads = await feed.GetAsync($"players/squads?team={team}", TimeSpan.FromHours(1), token);
        var players = Array(Property(squads.EnumerateArray().FirstOrDefault(), "players"))
            .Select(p => new SquadPlayer(Int(p, "id"), Text(p, "name"), Text(p, "position")))
            .Where(p => p.Id > 0).GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
        if (ids.Any(id => !players.ContainsKey(id)))
            throw new FootballFeedException(400, "אחד השחקנים אינו מופיע בסגל הנוכחי של הקבוצה.");
        if (!IsKeeper(players[plan.Starters[0]].Position))
            throw new FootballFeedException(400, "העמדה הראשונה בהרכב שמורה לשוער מהסגל.");

        var league = Property(fixture, "league");
        return new(players, team == home ? away : home, Int(league, "id"), Int(league, "season"));
    }

    /// <summary>אוספת ל־AI את הנתונים: ההרכב, הספסל והשוער של היריבה.</summary>
    private static async Task<string> CreateSnapshotAsync(FootballFeed feed, int match, PlanData data,
        LineupPlan plan, CancellationToken token)
    {
        JsonElement lineups;
        try { lineups = await feed.GetAsync($"fixtures/lineups?fixture={match}", TimeSpan.FromMinutes(10), token); }
        catch (FootballFeedException) { lineups = default; }
        var opposition = Array(lineups).FirstOrDefault(row => Int(Property(row, "team"), "id") == data.Opponent);
        var keeper = Array(Property(opposition, "startXI")).Select(row => Property(row, "player"))
            .FirstOrDefault(player => IsKeeper(Text(player, "pos")));
        var keeperId = Int(keeper, "id");
        var keeperStats = keeperId > 0 ? await StatsAsync(feed, data, keeperId, token) : null;
        var benchStats = new List<object>();
        // מביאים נתונים של עד שלושה חלוצים מהספסל, כדי לחסוך בקשות לספק.
        foreach (var id in plan.Bench.Where(id => IsAttacker(data.Players[id].Position)).Take(3))
            benchStats.Add(new { player = data.Players[id], statistics = await StatsAsync(feed, data, id, token) });
        return JsonSerializer.Serialize(new
        {
            plan.Formation,
            starters = plan.Starters.Select(id => data.Players[id]),
            bench = plan.Bench.Select(id => data.Players[id]),
            opponentKeeper = keeperId > 0 ? Text(keeper, "name") : null,
            keeperSeasonStatistics = keeperStats, benchSeasonStatistics = benchStats,
            instruction = "אם שוער היריבה לא ידוע או אין סטטיסטיקה, אין להסיק שהוא חזק. אל תבלבל בין שערים, הצלות ובישולים."
        });
    }

    /// <summary>מביאה הופעות, שערים והצלות של שחקן בעונה. מחזירה null אם אין נתונים.</summary>
    private static async Task<object?> StatsAsync(FootballFeed feed, PlanData data, int player, CancellationToken token)
    {
        if (data.Season <= 0 || data.League <= 0) return null;
        try
        {
            var response = await feed.GetAsync($"players?id={player}&league={data.League}&season={data.Season}", TimeSpan.FromHours(12), token);
            var stats = Array(Property(response.EnumerateArray().FirstOrDefault(), "statistics")).FirstOrDefault();
            if (stats.ValueKind != JsonValueKind.Object) return null;
            var goals = Property(stats, "goals");
            return new
            {
                appearances = NullableInt(Property(stats, "games"), "appearences"),
                goals = NullableInt(goals, "total"),
                saves = NullableInt(goals, "saves"),
                shotsOnTarget = NullableInt(Property(stats, "shots"), "on")
            };
        }
        catch (FootballFeedException) { return null; }
    }

    /// <summary>חמש פעולות עזר לקריאת JSON בבטחה. אם השדה חסר, אין קריסה. Property = שדה.</summary>
    private static JsonElement Property(JsonElement value, string key) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var field) ? field : default;

    // רשימה.
    private static IEnumerable<JsonElement> Array(JsonElement value) =>
        value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [];
    // מספר, או null אם חסר.
    private static int? NullableInt(JsonElement value, string key) =>
        Property(value, key) is { ValueKind: JsonValueKind.Number } field && field.TryGetInt32(out var number) ? number : null;
    // מספר, או 0 אם חסר.
    private static int Int(JsonElement value, string key) => NullableInt(value, key) ?? 0;
    // טקסט, או טקסט ריק אם חסר.
    private static string Text(JsonElement value, string key) =>
        Property(value, key) is { ValueKind: JsonValueKind.String } field ? field.GetString() ?? "" : "";
    // האם השחקן שוער.
    private static bool IsKeeper(string position) => position.Equals("Goalkeeper", StringComparison.OrdinalIgnoreCase) || position == "G";
    // האם השחקן חלוץ.
    private static bool IsAttacker(string position) => position.Equals("Attacker", StringComparison.OrdinalIgnoreCase) || position == "F";
    // קיצור לתשובת שגיאה עם קוד והודעה.
    private static IResult Error(int status, string message) => Results.Json(new { message }, statusCode: status);
    // שחקן מהסגל: מספר, שם ועמדה.
    internal sealed record SquadPlayer(int Id, string Name, string Position);
    // מה שהבדיקה מצאה: השחקנים, היריבה, הליגה והעונה.
    internal sealed record PlanData(Dictionary<int, SquadPlayer> Players, int Opponent, int League, int Season);
}

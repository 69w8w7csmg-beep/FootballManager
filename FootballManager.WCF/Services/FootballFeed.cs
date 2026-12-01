// מטרה: מביא נתוני ליגות, משחקים, סגלים והרכבים מ־API-Football.
// מי משתמש: נקודות הקריאה של FootballFeedEndpoints בצד השרת.
// פעולות: GetAsync בודקת תצורה, שולחת בקשה ושומרת תשובה בזיכרון.
// תלויות: HttpClient, מטמון השרת ומפתח API במשתנה סביבה.
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace FootballManager.WCF.Services;

public sealed class FootballFeed(HttpClient http, IMemoryCache cache, IConfiguration configuration)
{
    private static readonly SemaphoreSlim Gate = new(1);
    private static readonly Queue<DateTime> RequestTimes = new();
    private readonly string _cacheDirectory = configuration["FootballFeed:CacheDirectory"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "FootballFeed");
    /// <summary>תומכת גם בשם המשתנה שבו נשמר המפתח בגרסאות הקודמות.</summary>
    internal static string? ApiKey
    {
        get
        {
            var key = Environment.GetEnvironmentVariable("FOOTBALLMANAGER_API_FOOTBALL_KEY");
            return (string.IsNullOrWhiteSpace(key) ? Environment.GetEnvironmentVariable("FOOTBALLMANAGER_FOOTBALL_API_KEY") : key)?.Trim();
        }
    }
    /// <summary>מקבלת נתיב פנימי שנבחר בשרת. מחזירה מערך נתונים ציבוריים מהספק.</summary>
    public async Task<JsonElement> GetAsync(string path, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        // המטמון מכיל תשובות ספק אמיתיות בלבד. אין החלפה בנתוני ההדגמה של Access.
        var file = Path.Combine(_cacheDirectory, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path))) + ".json");
        await Gate.WaitAsync(cancellationToken);
        try
        {
            try
            {
                if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < lifetime)
                {
                    using var saved = JsonDocument.Parse(await File.ReadAllTextAsync(file, cancellationToken));
                    if (saved.RootElement.ValueKind == JsonValueKind.Array) return saved.RootElement.Clone();
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { /* מטמון פגום אינו נתון תקין; פונים לספק. */ }
            var data = await FetchAsync(path, lifetime, cancellationToken);
            try
            {
                Directory.CreateDirectory(_cacheDirectory);
                await File.WriteAllTextAsync(file + ".tmp", data.GetRawText(), cancellationToken);
                File.Move(file + ".tmp", file, true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* הנתונים עצמם זמינים גם אם לא ניתן לשמור מטמון. */ }
            return data;
        }
        finally { Gate.Release(); }
    }

    private async Task<JsonElement> FetchAsync(string path, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var key = ApiKey;
        if (string.IsNullOrEmpty(key))
            throw new FootballFeedException(503, "יש להגדיר מפתח API-Football בשרת.");

        var cacheKey = "football-feed:" + path;
        if (cache.TryGetValue<JsonElement>(cacheKey, out var cached)) return cached;

        // במנוי החינמי יש גם הגבלת קצב. התור משותף לכל קריאות הספק בתהליך;
        // עמודי סגל והכנת מאמן לא שולחים עשר בקשות בבת אחת.
        var limit = Math.Clamp(configuration.GetValue("FootballFeed:RequestsPerMinute", 9), 1, 60);
        while (RequestTimes.Count > 0 && DateTime.UtcNow - RequestTimes.Peek() >= TimeSpan.FromSeconds(61)) RequestTimes.Dequeue();
        if (RequestTimes.Count >= limit)
        {
            var delay = RequestTimes.Peek().AddSeconds(61) - DateTime.UtcNow;
            if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
            while (RequestTimes.Count > 0 && DateTime.UtcNow - RequestTimes.Peek() >= TimeSpan.FromSeconds(61)) RequestTimes.Dequeue();
        }
        RequestTimes.Enqueue(DateTime.UtcNow);

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        // המפתח נשלח בכותרת HTTPS רק לספק. הוא אינו חלק מהתשובה לדפדפן.
        request.Headers.Add("x-apisports-key", key);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (response.StatusCode is HttpStatusCode.TooManyRequests)
                throw new FootballFeedException(429, "מגבלת הבקשות של ספק הנתונים הושגה. נסה שוב מאוחר יותר.");
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new FootballFeedException(503, "הספק דחה את הגדרות הגישה של השרת.");
            if (!response.IsSuccessStatusCode)
                throw new FootballFeedException(502, "ספק הנתונים לא הצליח להחזיר תוצאה.");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var payload = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = payload.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new FootballFeedException(502, "התקבלה תשובה במבנה לא צפוי.");
            if (root.TryGetProperty("errors", out var errors) &&
                ((errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0) ||
                 (errors.ValueKind == JsonValueKind.Object && errors.EnumerateObject().Any())))
            {
                // הספק עשוי להחזיר שגיאה גם עם HTTP 200, למשל עונה שאינה זמינה במנוי.
                if (errors.ValueKind == JsonValueKind.Object && errors.EnumerateObject().Any(e =>
                    e.Name.Contains("rate", StringComparison.OrdinalIgnoreCase) || e.Name.Contains("requests", StringComparison.OrdinalIgnoreCase)))
                    throw new FootballFeedException(429, "מכסת הבקשות או קצב הבקשות של ספק הנתונים הושגו. נסה שוב בהמשך.");
                throw new FootballFeedException(502, "הספק לא אישר את הבקשה. בדוק בלוח החשבון את העונה, הכיסוי ומכסת הבקשות.");
            }
            if (!root.TryGetProperty("response", out var items) || items.ValueKind != JsonValueKind.Array)
                throw new FootballFeedException(502, "חסר מערך נתונים בתשובת הספק.");
            return cache.Set(cacheKey, items.Clone(), lifetime);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new FootballFeedException(504, "ספק הנתונים לא ענה בזמן.");
        }
        catch (Exception error) when (error is HttpRequestException or JsonException)
        {
            throw new FootballFeedException(502, "לא התקבלה תשובה תקינה מספק הנתונים.");
        }
    }
}

/// <summary>קוד HTTP והודעה שאפשר להציג בלי לחשוף את מפתח השרת.</summary>
public sealed class FootballFeedException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

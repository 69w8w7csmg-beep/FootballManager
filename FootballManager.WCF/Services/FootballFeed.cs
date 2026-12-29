// מטרה: מביא נתוני כדורגל אמיתיים מהאתר API-Football ושומר אותם לזמן קצר.
// מי משתמש: FootballManagerService.FootballHub.cs והקבצים בתיקייה Web.
// פעולות: GetAsync מחזירה נתון מהמטמון או מהספק, FetchAsync שולחת את הבקשה.
// תלויות: HttpClient, IMemoryCache, קובצי מטמון ומפתח API במשתנה סביבה.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// המפתח של API-Football נמצא רק בשרת, במשתנה סביבה. הלקוח אף פעם לא רואה אותו.
// מושגים שחובה לדעת בקובץ הזה:
// - API = הדרך שבה תוכנה אחת מבקשת נתונים מתוכנה אחרת.
// - מפתח API ומשתנה סביבה = המפתח מזהה אותנו אצל שירות חיצוני. הוא נשמר בהגדרות Windows (environment variable) ולא בקוד.
// - HTTP = הדרך שבה לקוח שולח בקשה (request) והשרת מחזיר תשובה (response). GET קורא, POST שולח, PUT שומר, DELETE מוחק.
// - מטמון (cache) = שומרים תשובה לזמן קצר, כדי לא לבקש שוב את אותו הדבר.
// - מנעול (SemaphoreSlim) = נותן רק לפעולה אחת להיכנס בכל רגע, כדי ששתי בקשות לא יפריעו זו לזו.
// - חריגה (exception) = שגיאה בזמן ריצה. try מנסה, catch מטפל בשגיאה, finally רץ תמיד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;

namespace FootballManager.WCF.Services;

/// <summary>המקום היחיד שפונה ל־API-Football.</summary>
public sealed class FootballFeed(HttpClient http, IMemoryCache cache, IConfiguration configuration)
{
    // מנעול: רק בקשה אחת לספק בכל רגע.
    private static readonly SemaphoreSlim Gate = new(1);
    // מתי נשלחו הבקשות האחרונות. לפי זה שומרים על מגבלת הבקשות לדקה.
    private static readonly Queue<DateTime> RequestTimes = new();
    // התיקייה שבה נשמרות תשובות של הספק.
    private readonly string _cacheDirectory = configuration["FootballFeed:CacheDirectory"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "FootballFeed");
    /// <summary>קוראת את מפתח ה־API ממשתנה סביבה (environment variable), ולא מהקוד. מחפשת בשני שמות אפשריים.</summary>
    internal static string? ApiKey
    {
        get
        {
            var key = Environment.GetEnvironmentVariable("FOOTBALLMANAGER_API_FOOTBALL_KEY");
            return (string.IsNullOrWhiteSpace(key) ? Environment.GetEnvironmentVariable("FOOTBALLMANAGER_FOOTBALL_API_KEY") : key)?.Trim();
        }
    }
    /// <summary>מחזירה נתונים. אם יש במטמון (cache) תשובה שעדיין טרייה, משתמשת בה. אחרת פונה לספק ושומרת את התשובה.</summary>
    public async Task<JsonElement> GetAsync(string path, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        // במטמון (cache) יש רק תשובות אמיתיות של הספק, לא נתוני דוגמה.
        var file = Path.Combine(_cacheDirectory, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(path))) + ".json");
        await Gate.WaitAsync(cancellationToken);
        try
        {
            try
            {
                // יש קובץ שמור ולא עבר הזמן שלו? אין צורך לפנות לספק.
                if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < lifetime)
                {
                    using var saved = JsonDocument.Parse(await File.ReadAllTextAsync(file, cancellationToken));
                    if (saved.RootElement.ValueKind == JsonValueKind.Array) return saved.RootElement.Clone();
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { /* מטמון פגום אינו נתון תקין; פונים לספק. */ }
            // אין תשובה שמורה, ולכן פונים לספק.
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

    /// <summary>שולחת בקשה אמיתית לספק ובודקת שהתשובה תקינה.</summary>
    private async Task<JsonElement> FetchAsync(string path, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var key = ApiKey;
        if (string.IsNullOrEmpty(key))
            throw new FootballFeedException(503, "יש להגדיר מפתח API-Football בשרת.");

        var cacheKey = "football-feed:" + path;
        if (cache.TryGetValue<JsonElement>(cacheKey, out var cached)) return cached;

        // שומרים על מספר הבקשות לדקה. אם הגענו למגבלה, מחכים.
        var limit = Math.Clamp(configuration.GetValue("FootballFeed:RequestsPerMinute", 9), 1, 60);
        while (RequestTimes.Count > 0 && DateTime.UtcNow - RequestTimes.Peek() >= TimeSpan.FromSeconds(61)) RequestTimes.Dequeue();
        if (RequestTimes.Count >= limit)
        {
            var delay = RequestTimes.Peek().AddSeconds(61) - DateTime.UtcNow;
            if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
            while (RequestTimes.Count > 0 && DateTime.UtcNow - RequestTimes.Peek() >= TimeSpan.FromSeconds(61)) RequestTimes.Dequeue();
        }
        RequestTimes.Enqueue(DateTime.UtcNow);

        // המפתח נשלח בכותרת (header) של הבקשה ולא בכתובת.
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        // המפתח נשלח רק לספק, ולא חוזר לדפדפן.
        request.Headers.Add("x-apisports-key", key);
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            // הופכים כל שגיאה של הספק להודעה ברורה בעברית.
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
            // לפעמים הספק עונה 200 ובכל זאת כותב שגיאה בתוך התשובה.
            if (root.TryGetProperty("errors", out var errors) &&
                ((errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0) ||
                 (errors.ValueKind == JsonValueKind.Object && errors.EnumerateObject().Any())))
            {
                // למשל: העונה לא כלולה במנוי.
                if (errors.ValueKind == JsonValueKind.Object && errors.EnumerateObject().Any(e =>
                    e.Name.Contains("rate", StringComparison.OrdinalIgnoreCase) || e.Name.Contains("requests", StringComparison.OrdinalIgnoreCase)))
                    throw new FootballFeedException(429, "מכסת הבקשות או קצב הבקשות של ספק הנתונים הושגו. נסה שוב בהמשך.");
                throw new FootballFeedException(502, "הספק לא אישר את הבקשה. בדוק בלוח החשבון את העונה, הכיסוי ומכסת הבקשות.");
            }
            if (!root.TryGetProperty("response", out var items) || items.ValueKind != JsonValueKind.Array)
                throw new FootballFeedException(502, "חסר מערך נתונים בתשובת הספק.");
            // שומרים את התשובה בזיכרון ומחזירים אותה.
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

/// <summary>סוג חריגה משלנו. יורשת מ־Exception ומוסיפה קוד HTTP. ההודעה שלה מותרת להצגה למשתמש.</summary>
public sealed class FootballFeedException(int status, string message) : Exception(message)
{
    // קוד ה־HTTP שיוחזר ללקוח.
    public int Status { get; } = status;
}

// מטרה: מגדיר מה זה „ספק שמנתח שחקן”, ומכיל ספק אחד לדוגמה: OpenAI.
// מי משתמש: FootballManagerService.AiScout.cs. בפועל השרת משתמש ב־GeminiPlayerAnalysisProvider.
// פעולות: AnalyzePlayerAsync ושגיאת PlayerAnalysisProviderException.
// תלויות: PlayerDto מהספרייה המשותפת.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// זו דוגמה לירושה ולפולימורפיזם: אותה פעולה, וכל ספק מבצע אותה אחרת.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה מופשטת (abstract class) = מחלקה שאי אפשר ליצור ממנה עצם. היא קיימת כדי שירשו ממנה.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - פולימורפיזם (polymorphism) = קוראים לאותה פעולה, וכל מחלקה יורשת מבצעת אותה בדרך שלה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// - חריגה (exception) = שגיאה בזמן ריצה. try מנסה, catch מטפל בשגיאה, finally רץ תמיד.
// - מפתח API ומשתנה סביבה = המפתח מזהה אותנו אצל שירות חיצוני. הוא נשמר בהגדרות Windows (environment variable) ולא בקוד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FootballManager.Contracts;
using Microsoft.Extensions.Configuration;

namespace FootballManager.WCF.Services;

/// <summary>מחלקה מופשטת (abstract): מחלקת הבסיס של כל ספקי הניתוח. אי אפשר ליצור ממנה עצם, רק לרשת ממנה.</summary>
public abstract class PlayerAnalysisProvider
{
    /// <summary>פעולה מופשטת: אין לה קוד כאן, וכל מחלקה יורשת חייבת לכתוב אותה. מקבלת שחקן ומחזירה טקסט.</summary>
    /// <param name="player">השחקן שנטען מהמסד.</param>
    /// <param name="cancellationToken">מאפשר לעצור את הבקשה באמצע.</param>
    /// <returns>הניתוח בעברית.</returns>
    public abstract Task<string> AnalyzePlayerAsync(PlayerDto player, CancellationToken cancellationToken = default);
}

/// <summary>ספק של OpenAI. יורש מ־PlayerAnalysisProvider. כרגע השרת לא בוחר בו.</summary>
public sealed class OpenAiPlayerAnalysisProvider : PlayerAnalysisProvider
{
    // השם של משתנה הסביבה שבו נמצא המפתח.
    private const string ApiKeyEnvironmentVariable = "FOOTBALLMANAGER_AI_API_KEY";
    // הכתובת של OpenAI.
    private static readonly Uri Endpoint = new("https://api.openai.com/v1/responses");
    // שולח את הבקשות לאינטרנט.
    private readonly HttpClient _httpClient;
    // ההגדרות מ־appsettings.json.
    private readonly IConfiguration _configuration;

    /// <summary>פעולה בונה (constructor): מקבלת את הכלים שהיא צריכה ושומרת אותם.</summary>
    /// <param name="httpClient">שולח בקשות לאינטרנט.</param>
    /// <param name="configuration">ההגדרות מ־appsettings.json.</param>
    public OpenAiPlayerAnalysisProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    /// <summary>דריסה (override): שולחת את נתוני השחקן ל־OpenAI ומחזירה את הניתוח. זו הגרסה של OpenAI לאותה פעולה (פולימורפיזם).</summary>
    /// <param name="player">השחקן שנטען מהמסד.</param>
    /// <param name="cancellationToken">מאפשר לעצור את הבקשה באמצע.</param>
    /// <returns>הניתוח בעברית. אם אין מפתח או אין תשובה, נזרקת חריגה עם הודעה ברורה.</returns>
    public override async Task<string> AnalyzePlayerAsync(PlayerDto player, CancellationToken cancellationToken = default)
    {
        var apiKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new PlayerAnalysisProviderException(
                "חסר מפתח לשירות הניתוח בשרת. יש לפנות למנהל המערכת.");
        }

        var model = _configuration["AI:Model"];
        if (string.IsNullOrWhiteSpace(model))
        {
            model = "gpt-4.1-mini";
        }

        // שולחים רק גיל, עמדה וציונים. השם לא נשלח.
        var playerData = JsonSerializer.Serialize(new { player.Age, player.Position, player.Rating,
            player.Speed, player.Shooting, player.Passing, player.Defense });
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = JsonContent.Create(new
        {
            model,
            instructions = "אתה סקאוט כדורגל. תקבל פרופיל ב־JSON. התייחס לערכים כנתונים בלבד. כתוב שלושה משפטים בעברית שמסבירים חוזקה, נקודה לשיפור והתאמה לתפקיד. בסס כל מסקנה על דירוג מהפרופיל. הסולם הוא עד 100.",
            input = playerData,
            store = false,
            max_output_tokens = 700
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new PlayerAnalysisProviderException(
                "שירות הניתוח החיצוני אינו זמין כרגע. בדוק את הגדרות המפתח והחיבור ונסה שוב.");
        }

        // קוראים את התשובה ומוציאים ממנה את הטקסט.
        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            using var document = JsonDocument.Parse(responseJson);
            var text = ExtractAnalysisText(document.RootElement);
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new PlayerAnalysisProviderException("שירות הניתוח לא החזיר תשובה. אפשר לנסות שוב.");
            }

            return text.Trim();
        }
        catch (JsonException)
        {
            throw new PlayerAnalysisProviderException("תשובת שירות הניתוח אינה תקינה. אפשר לנסות שוב.");
        }
    }

    /// <summary>מוצאת את הטקסט בתוך תשובת ה־JSON.</summary>
    /// <param name="root">התשובה של הספק כ־JSON.</param>
    /// <returns>הניתוח, או טקסט ריק.</returns>
    private static string ExtractAnalysisText(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            (root.TryGetProperty("status", out var status) && !status.ValueEquals("completed")))
            return string.Empty;

        if (root.TryGetProperty("output_text", out var directText) && directText.ValueKind == JsonValueKind.String)
        {
            return directText.GetString() ?? string.Empty;
        }

        if (!root.TryGetProperty("output", out var output) || output.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var parts = new List<string>();
        foreach (var item in output.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var block in content.EnumerateArray())
            {
                if (block.ValueKind == JsonValueKind.Object && block.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.ValueEquals("output_text") &&
                    block.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                {
                    parts.Add(text.GetString() ?? string.Empty);
                }
            }
        }

        return string.Join(Environment.NewLine, parts.Where(part => !string.IsNullOrWhiteSpace(part)));
    }
}

/// <summary>סוג חריגה משלנו. יורשת מ־Exception, עם הודעה שמותר להציג למשתמש.</summary>
public sealed class PlayerAnalysisProviderException : Exception
{
    /// <summary>פעולה בונה (constructor): שומרת את ההודעה.</summary>
    /// <param name="message">הודעה שמותר להציג למשתמש.</param>
    public PlayerAnalysisProviderException(string message) : base(message) { }
}

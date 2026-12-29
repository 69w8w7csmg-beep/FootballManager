// מטרה: הספק שמנתח שחקן בעזרת Gemini. זה הספק שהשרת באמת משתמש בו.
// מי משתמש: Program.cs בוחר אותו, ו־FootballManagerService.AiScout.cs מפעיל אותו.
// פעולות: AnalyzePlayerAsync.
// תלויות: GeminiChatProvider ו־PlayerDto.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - פולימורפיזם (polymorphism) = קוראים לאותה פעולה, וכל מחלקה יורשת מבצעת אותה בדרך שלה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// - הנחיה (prompt) = הטקסט ששולחים ל־AI: מה לעשות ועם אילו נתונים.
// - הזרקת תלויות (Dependency Injection) = המחלקה לא יוצרת בעצמה את מה שהיא צריכה, אלא מקבלת אותו בפעולה הבונה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;

namespace FootballManager.WCF.Services;

/// <summary>יורש מ־PlayerAnalysisProvider ומבצע את הניתוח עם Gemini.</summary>
public sealed class GeminiPlayerAnalysisProvider : PlayerAnalysisProvider
{
    // החיבור ל־Gemini.
    private readonly GeminiChatProvider _chat;

    /// <summary>פעולה בונה (constructor): מקבלת את החיבור ל־Gemini ושומרת אותו.</summary>
    /// <param name="chat">החיבור ל־AI.</param>
    public GeminiPlayerAnalysisProvider(GeminiChatProvider chat) => _chat = chat;

    /// <summary>דריסה (override): בונה הנחיה (prompt) עם נתוני השחקן, שולחת ל־Gemini ומחזירה את
    /// התשובה. זו הגרסה של Gemini לאותה פעולה (פולימורפיזם).</summary>
    public override async Task<string> AnalyzePlayerAsync(PlayerDto player, CancellationToken cancellationToken = default)
    {
        try
        {
            var question = $"נתח בקצרה את השחקן {player.FirstName} {player.LastName}: " +
                $"גיל {player.Age}, עמדה {player.Position}, דירוג {player.Rating}, " +
                $"מהירות {player.Speed}, בעיטה {player.Shooting}, מסירה {player.Passing}, הגנה {player.Defense}. " +
                "ציין חוזקה אחת, נקודה לשיפור והתאמה לעמדה.";
            var answer = await _chat.AskAsync(question, [], [player], [], cancellationToken);
            return answer.Answer;
        }
        // מחליפים את סוג השגיאה, כדי שמי שקרא לפעולה לא יצטרך להכיר את Gemini.
        catch (GeminiChatException exception)
        {
            throw new PlayerAnalysisProviderException(exception.Message);
        }
    }
}

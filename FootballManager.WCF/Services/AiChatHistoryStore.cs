// מטרה: זוכר את השיחה של כל שחקן עם ה־AI, כדי שהוא יבין שאלות המשך.
// מי משתמש: FootballManagerService.AiChat.cs. השיחות נשמרות בזיכרון בלבד ונמחקות כשהשרת נסגר.
// פעולות: ForUser מחזירה את השיחה של המשתמש, ויוצרת שיחה חדשה אם אין.
// תלויות: ConcurrentDictionary ו־SemaphoreSlim.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה ועצם (class, object) = מחלקה היא תבנית. עצם הוא דבר אחד שנוצר ממנה, בעזרת new.
// - מילון (Dictionary) = אוסף של מפתח וערך. לפי המפתח מוצאים מיד את הערך.
// - מנעול (SemaphoreSlim) = נותן רק לפעולה אחת להיכנס בכל רגע, כדי ששתי בקשות לא יפריעו זו לזו.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Collections.Concurrent;

namespace FootballManager.WCF.Services;

/// <summary>שומר שיחה נפרדת לכל משתמש.</summary>
public sealed class AiChatHistoryStore
{
    // מילון (Dictionary): המפתח הוא מספר המשתמש, והערך הוא השיחה שלו. Concurrent אומר שכמה בקשות יכולות להשתמש בו באותו זמן.
    private readonly ConcurrentDictionary<int, UserConversation> _conversations = new();

    /// <summary>מחזירה את השיחה של המשתמש. אם אין, יוצרת שיחה ריקה.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    /// <returns>השיחה של המשתמש.</returns>
    public UserConversation ForUser(int userId) => _conversations.GetOrAdd(userId, _ => new UserConversation());

    /// <summary>השיחה של משתמש אחד.</summary>
    public sealed class UserConversation
    {
        // מנעול: רק שאלה אחת של אותו משתמש מטופלת בכל רגע.
        public SemaphoreSlim Gate { get; } = new(1, 1);
        // השאלות והתשובות לפי הסדר.
        public List<AiChatTurn> Turns { get; } = [];
    }
}

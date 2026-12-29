// מה הקובץ עושה: משחק לדוגמה שהאורח רואה במסך הבית, לפני שהתחבר.
// התיקייה: Models = מחלקות נתונים שקיימות רק בלקוח.
// מי משתמש בו: GuestMatchesViewModel. הנתונים כתובים כאן בקוד ולא מגיעים מהמסד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
namespace FootballManager.WPF.Models;

/// <summary>משחק אחד לדוגמה. sealed אומר שאי אפשר לרשת מהמחלקה.</summary>
public sealed class GuestMatch
{
    // שם הליגה.
    public string League { get; init; } = "";
    // קבוצת הבית.
    public string HomeTeam { get; init; } = "";
    // קבוצת החוץ.
    public string AwayTeam { get; init; } = "";
    // התוצאה אם המשחק נגמר, או השעה אם הוא עוד לא התחיל.
    public string ScoreOrTime { get; init; } = "";
    // הטקסט שמוצג למשתמש: „הסתיים” או „בקרוב”.
    public string StatusLabel { get; init; } = "";
    // תאריך המשחק כטקסט לתצוגה.
    public string MatchDate { get; init; } = "";
    // true אם המשחק נגמר. לפי זה עובד הסינון.
    public bool IsFinished { get; init; }

    /// <summary>ארבעה משחקים לדוגמה למסך האורח.</summary>
    public static IReadOnlyList<GuestMatch> DemoFixtures =>
    [
        new()
        {
            League = "ליגת העל",
            HomeTeam = "מכבי נתניה",
            AwayTeam = "הפועל חיפה",
            ScoreOrTime = "2 : 1",
            StatusLabel = "הסתיים",
            MatchDate = "03.11.2026",
            IsFinished = true
        },
        new()
        {
            League = "ליגת העל",
            HomeTeam = "הפועל חיפה",
            AwayTeam = "בני סכנין",
            ScoreOrTime = "1 : 1",
            StatusLabel = "הסתיים",
            MatchDate = "07.11.2026",
            IsFinished = true
        },
        new()
        {
            League = "ליגת העל",
            HomeTeam = "בני סכנין",
            AwayTeam = "מכבי נתניה",
            ScoreOrTime = "0 : 2",
            StatusLabel = "הסתיים",
            MatchDate = "10.11.2026",
            IsFinished = true
        },
        new()
        {
            League = "ליגת העל",
            HomeTeam = "מכבי נתניה",
            AwayTeam = "בני סכנין",
            ScoreOrTime = "20:30",
            StatusLabel = "בקרוב",
            MatchDate = "26.11.2026 · 20:30",
            IsFinished = false
        }
    ];
}

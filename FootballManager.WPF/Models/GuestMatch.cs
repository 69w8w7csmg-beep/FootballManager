// מטרה: משחק לדוגמה שהאורח רואה במסך הבית, לפני שהתחבר.
// מי משתמש: GuestMatchesViewModel. הנתונים כתובים כאן בקוד ולא מגיעים מהמסד.
// פעולות: GuestMatch ו־DemoFixtures.
// תלויות: נתוני דוגמה בקוד התצוגה.
// התיקייה: Models = מחלקות נתונים שקיימות רק בלקוח.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה ועצם (class, object) = מחלקה היא תבנית. עצם הוא דבר אחד שנוצר ממנה, בעזרת new.
// - תכונה ומאפיין (field, property) = תכונה היא משתנה של המחלקה, בדרך כלל פרטי. מאפיין
//     הוא דרך מסודרת לקרוא ערך (get) ולשנות אותו (set).
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - פעולה סטטית (static) = שייכת למחלקה עצמה. משתמשים בה בלי ליצור עצם.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
namespace FootballManager.WPF.Models;

/// <summary>משחק אחד לדוגמה. זה Model: מחזיק נתונים בלבד. sealed אומר שאי אפשר לרשת מהמחלקה.</summary>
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

    /// <summary>ארבעה משחקים לדוגמה. static אומר שהרשימה שייכת למחלקה, ולא צריך ליצור עצם כדי לקרוא אותה.</summary>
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

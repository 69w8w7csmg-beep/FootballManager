// מטרה: הסינון של משחקי הדוגמה במסך האורח: הכול, הסתיימו או בקרוב.
// מי משתמש: MainWindow, בפעולה ApplyMatchFilter.
// פעולות: בחירת משחקים לפי מסנן מצב.
// תלויות: GuestMatch.DemoFixtures.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מושגים שחובה לדעת בקובץ הזה:
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - LINQ = סינון וחיפוש ברשימות בתוך הקוד, עם פעולות כמו Where, Select ו־Any.
// - ביטוי למבדה (lambda) = פעולה קצרה בלי שם, שכותבים עם חץ. לפני החץ הפרמטרים, ואחריו מה עושים.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.WPF.Models;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של משחקי האורח.</summary>
public sealed class GuestMatchesViewModel
{
    // ארבעת משחקי הדוגמה.
    private readonly IReadOnlyList<GuestMatch> _fixtures = GuestMatch.DemoFixtures;

    /// <summary>מחזירה את המשחקים שמתאימים לסינון. Where הוא LINQ: משאיר רק פריטים שעומדים בתנאי. התנאי כתוב כביטוי למבדה.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public IReadOnlyList<GuestMatch> Filter(string filter) => filter switch
    {
        "Finished" => _fixtures.Where(match => match.IsFinished).ToList(),
        "Upcoming" => _fixtures.Where(match => !match.IsFinished).ToList(),
        _ => _fixtures.ToList()
    };
}

// מה הקובץ עושה: הסינון של משחקי הדוגמה במסך האורח: הכול, הסתיימו או בקרוב.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מי משתמש בו: MainWindow, בפעולה ApplyMatchFilter.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.WPF.Models;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של משחקי האורח.</summary>
public sealed class GuestMatchesViewModel
{
    // ארבעת משחקי הדוגמה.
    private readonly IReadOnlyList<GuestMatch> _fixtures = GuestMatch.DemoFixtures;

    /// <summary>מחזירה את המשחקים המתאימים. Where משאיר רק שורות שעומדות בתנאי (LINQ).</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public IReadOnlyList<GuestMatch> Filter(string filter) => filter switch
    {
        "Finished" => _fixtures.Where(match => match.IsFinished).ToList(),
        "Upcoming" => _fixtures.Where(match => !match.IsFinished).ToList(),
        _ => _fixtures.ToList()
    };
}

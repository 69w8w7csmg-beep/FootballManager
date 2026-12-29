// מה הקובץ עושה: זוכר מי מחובר עכשיו: אסימון, שם משתמש ותפקיד.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מי משתמש בו: MainWindow וכל החלונות שנפתחים ממנו.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;

namespace FootballManager.WPF.ViewModels;

/// <summary>פרטי ההתחברות הנוכחית. נשמרים רק בזיכרון ונעלמים כשסוגרים את התוכנה.</summary>
public sealed class AccountSessionViewModel
{
    // האסימון שהשרת נתן בכניסה. שולחים אותו בכל בקשה כדי שהשרת ידע מי אנחנו.
    public string SessionToken { get; private set; } = string.Empty;
    // שם המשתמש המחובר.
    public string Username { get; private set; } = string.Empty;
    // התפקיד: Player, Manager או Admin.
    public string Role { get; private set; } = string.Empty;

    /// <summary>שומרת את פרטי המשתמש אחרי כניסה מוצלחת.</summary>
    public void Start(LoginResponseDto login)
    {
        SessionToken = login.SessionToken;
        Username = login.Username;
        Role = login.Role;
    }

    /// <summary>מוחקת את הפרטים בהתנתקות.</summary>
    public void Clear()
    {
        SessionToken = string.Empty;
        Username = string.Empty;
        Role = string.Empty;
    }
}

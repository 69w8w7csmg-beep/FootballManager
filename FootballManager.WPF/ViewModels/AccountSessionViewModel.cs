// מטרה: זוכר מי מחובר עכשיו: אסימון, שם משתמש ותפקיד.
// מי משתמש: MainWindow וכל החלונות שנפתחים ממנו.
// פעולות: Start ו־Clear של מצב Session.
// תלויות: LoginResponseDto מהחוזה.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מושגים שחובה לדעת בקובץ הזה:
// - הכמסה (encapsulation) = מסתירים את הפרטים הפנימיים (private), ומבחוץ משתמשים רק במה שהמחלקה מרשה (public).
// - תכונה ומאפיין (field, property) = תכונה היא משתנה של המחלקה, בדרך כלל פרטי. מאפיין
//     הוא דרך מסודרת לקרוא ערך (get) ולשנות אותו (set).
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;

namespace FootballManager.WPF.ViewModels;

/// <summary>פרטי ההתחברות הנוכחית (session). נשמרים רק בזיכרון ונעלמים כשסוגרים את התוכנה.</summary>
public sealed class AccountSessionViewModel
{
    // האסימון (token) שהשרת נתן בכניסה. שולחים אותו בכל בקשה, כדי שהשרת ידע מי אנחנו.
    // private set = רק המחלקה הזאת יכולה לשנות אותו (הכמסה).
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

// מטרה: הקוד שרץ ראשון כשפותחים את תוכנת ה־WPF.
// מי משתמש: App.xaml, דרך Startup.
// פעולות: OpenWorkspace פותחת את החלון הראשון.
// תלויות: FootballWorkspaceWindow ו־App.xaml.
// התיקייה: FootballManager.WPF = תוכנת הלקוח למחשב.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה ועצם (class, object) = מחלקה היא תבנית. עצם הוא דבר אחד שנוצר ממנה, בעזרת new.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - Code-behind = הקובץ xaml.cs. בו נמצא הקוד שרץ כשהמשתמש לוחץ או מקליד.
// - מטפל באירוע (event handler) = הפעולה שרצה כשקורה אירוע. Click מחבר בין לחיצה על כפתור לבין הפעולה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Configuration;
using System.Data;
using System.Windows;

namespace FootballManager.WPF
{
    /// <summary>מחלקה חלקית (partial): התוכנה עצמה. יורשת מ־Application. החצי השני של המחלקה נמצא ב־App.xaml.</summary>
    public partial class App : Application
    {
    /// <summary>מטפל באירוע (event handler): הפעולה הראשונה שרצה. יוצרת עצם מסוג FootballWorkspaceWindow ומציגה אותו
    /// עם Show. ממנו מגיעים ל־MainWindow בכפתור „ניהול ויכולות קודמות”.</summary>
    private void OpenWorkspace(object sender, StartupEventArgs e) => new Views.FootballWorkspaceWindow().Show();

    }

}

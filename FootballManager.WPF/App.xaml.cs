// מה הקובץ עושה: הקוד שרץ ראשון כשפותחים את תוכנת ה־WPF.
// התיקייה: FootballManager.WPF = תוכנת הלקוח למחשב.
// מי משתמש בו: App.xaml, דרך Startup.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Configuration;
using System.Data;
using System.Windows;

namespace FootballManager.WPF
{
    /// <summary>מחלקת התוכנה עצמה. partial אומר שהחצי השני של המחלקה נמצא ב־App.xaml.</summary>
    public partial class App : Application
    {
    /// <summary>פותחת את החלון הראשון של התוכנה: FootballWorkspaceWindow. ממנו אפשר להגיע ל־MainWindow בכפתור „ניהול ויכולות קודמות”.</summary>
    private void OpenWorkspace(object sender, StartupEventArgs e) => new Views.FootballWorkspaceWindow().Show();

    }

}

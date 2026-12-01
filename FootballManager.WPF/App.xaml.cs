// מטרה: מחזיק את מחלקת האתחול של WPF.
// מי משתמש: WPF וקוד שנוצר מ־App.xaml.
// פעולות: Application של FootballManager.
// תלויות: App.xaml ותשתית WPF.
using System.Configuration;
using System.Data;
using System.Windows;

namespace FootballManager.WPF
{
    /// <summary>
    /// נקודת הכניסה של יישום WPF ומחלקת הקוד שמאחורי App.xaml.
    /// </summary>
    public partial class App : Application
    {
    /// <summary>פותחת את סביבת נתוני האמת כברירת המחדל של לקוח Windows.</summary>
    private void OpenWorkspace(object sender, StartupEventArgs e) => new Views.FootballWorkspaceWindow().Show();

    }

}

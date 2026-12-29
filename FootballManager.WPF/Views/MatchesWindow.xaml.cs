// מטרה: הקוד של חלון המשחקים. קצר, כי הלוגיקה נמצאת ב־MatchesViewModel.
// מי משתמש: MainWindow ו־MatchesWindow.xaml.
// פעולות: אתחול וסגירת החלון.
// תלויות: MatchesViewModel ו־WcfServiceClient.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: MatchesWindow.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// מושגים שחובה לדעת בקובץ הזה:
// - Code-behind = הקובץ xaml.cs. בו נמצא הקוד שרץ כשהמשתמש לוחץ או מקליד.
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - DataContext = העצם שממנו המסך לוקח את הנתונים בשביל הקישור.
// - חלון מודאלי (modal) = חלון שנפתח עם ShowDialog. חייבים לסגור אותו לפני שחוזרים לחלון הקודם.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>מחלקה חלקית (partial): חלון המשחקים והתוצאות. נפתח מ־MainWindow, לשחקן ולמאמן.</summary>
public partial class MatchesWindow : Window
{
    /// <summary>פעולה בונה (constructor): יוצרת את ה־ViewModel, מחברת אותו למסך דרך DataContext וטוענת נתונים כשהחלון נפתח.</summary>
    public MatchesWindow(WcfServiceClient service, AccountSessionViewModel session)
    {
        InitializeComponent();
        var model = new MatchesViewModel(service, session, ConfirmDelete);
        DataContext = model;
        Loaded += async (_, _) => await model.InitializeAsync();
    }

    /// <summary>מציגה חלון הודעה (MessageBox) „למחוק?” ומחזירה true רק אם לחצו „כן”.</summary>
    private bool ConfirmDelete(string description) =>
        MessageBox.Show(this, $"למחוק את המשחק {description}?", "מחיקת משחק",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No,
            MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) == MessageBoxResult.Yes;
}

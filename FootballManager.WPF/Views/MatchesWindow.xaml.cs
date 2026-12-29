// מה הקובץ עושה: הקוד של חלון המשחקים. קצר, כי הלוגיקה נמצאת ב־MatchesViewModel.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: MatchesWindow.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>חלון המשחקים והתוצאות. נפתח מ־MainWindow, לשחקן ולמאמן.</summary>
public partial class MatchesWindow : Window
{
    /// <summary>יוצר את ה־ViewModel, מחבר אותו למסך דרך DataContext וטוען נתונים כשהחלון נפתח.</summary>
    public MatchesWindow(WcfServiceClient service, AccountSessionViewModel session)
    {
        InitializeComponent();
        var model = new MatchesViewModel(service, session, ConfirmDelete);
        DataContext = model;
        Loaded += async (_, _) => await model.InitializeAsync();
    }

    /// <summary>מציגה חלון „למחוק?” ומחזירה true רק אם לחצו „כן”.</summary>
    private bool ConfirmDelete(string description) =>
        MessageBox.Show(this, $"למחוק את המשחק {description}?", "מחיקת משחק",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No,
            MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) == MessageBoxResult.Yes;
}

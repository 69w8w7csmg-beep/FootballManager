// מה הקובץ עושה: הקוד של חלון הסקאוט. מחבר בין המסך לבין AiScoutViewModel.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: AiScoutWindow.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>חלון הסקאוט. כמעט כל העבודה נעשית ב־ViewModel.</summary>
public partial class AiScoutWindow : Window
{
    // הנתונים והפעולות של המסך.
    private readonly AiScoutViewModel _viewModel;

    /// <summary>יוצר את ה־ViewModel ושם אותו ב־DataContext. מכאן ה־Binding שב־xaml יודע מאיפה לקחת נתונים.</summary>
    /// <param name="serviceClient">החיבור לשרת.</param>
    /// <param name="session">אסימון ושם המשתמש שהתקבלו לאחר התחברות.</param>
    public AiScoutWindow(WcfServiceClient serviceClient, AccountSessionViewModel session)
    {
        InitializeComponent();
        _viewModel = new AiScoutViewModel(serviceClient, session);
        DataContext = _viewModel;
        Loaded += Window_Loaded;
    }

    /// <summary>רצה כשהחלון נפתח. טוענת את רשימת השחקנים.</summary>
    private async void Window_Loaded(object sender, RoutedEventArgs e) => await _viewModel.LoadPlayersAsync();

    /// <summary>לחיצה על „נתח שחקן”. נועלת את הכפתור, מבקשת ניתוח ופותחת אותו חזרה.</summary>
    private async void Analyze_Click(object sender, RoutedEventArgs e)
    {
        AnalyzeButton.IsEnabled = false;
        try
        {
            await _viewModel.AnalyzeSelectedPlayerAsync();
        }
        finally
        {
            AnalyzeButton.IsEnabled = true;
        }
    }
}

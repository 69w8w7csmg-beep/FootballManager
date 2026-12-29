// מטרה: הקוד של חלון הסקאוט. מחבר בין המסך לבין AiScoutViewModel.
// מי משתמש: AiScoutWindow.xaml ו־MainWindow.
// פעולות: טעינת החלון וניתוח שחקן.
// תלויות: AiScoutViewModel, WcfServiceClient ו־Session.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: AiScoutWindow.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// מושגים שחובה לדעת בקובץ הזה:
// - Code-behind = הקובץ xaml.cs. בו נמצא הקוד שרץ כשהמשתמש לוחץ או מקליד.
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - DataContext = העצם שממנו המסך לוקח את הנתונים בשביל הקישור.
// - מטפל באירוע (event handler) = הפעולה שרצה כשקורה אירוע. Click מחבר בין לחיצה על כפתור לבין הפעולה.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>מחלקה חלקית (partial): חלון הסקאוט. כמעט כל העבודה נעשית ב־ViewModel.</summary>
public partial class AiScoutWindow : Window
{
    // הנתונים והפעולות של המסך.
    private readonly AiScoutViewModel _viewModel;

    /// <summary>פעולה בונה (constructor): יוצרת את ה־ViewModel ושמה אותו ב־DataContext. מכאן ה־Binding שב־XAML יודע מאיפה לקחת נתונים.</summary>
    /// <param name="serviceClient">החיבור לשרת.</param>
    /// <param name="session">פרטי המשתמש המחובר.</param>
    public AiScoutWindow(WcfServiceClient serviceClient, AccountSessionViewModel session)
    {
        InitializeComponent();
        _viewModel = new AiScoutViewModel(serviceClient, session);
        DataContext = _viewModel;
        Loaded += Window_Loaded;
    }

    /// <summary>מטפל באירוע (event handler): רצה כשהחלון נפתח. טוענת את רשימת השחקנים.</summary>
    private async void Window_Loaded(object sender, RoutedEventArgs e) => await _viewModel.LoadPlayersAsync();

    /// <summary>מטפל באירוע (event handler): לחיצה על „נתח שחקן”. נועלת את הכפתור, מבקשת ניתוח ופותחת אותו חזרה.</summary>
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

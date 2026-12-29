// מטרה: הקוד של חלון ההעברות והסטטיסטיקות. קצר, כי הלוגיקה נמצאת ב־Cycle4ContentViewModel.
// מי משתמש: MainWindow ו־Cycle4Window.xaml.
// פעולות: אתחול, אירועי בחירה וסגירת החלון.
// תלויות: Cycle4ContentViewModel.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: Cycle4Window.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// מושגים שחובה לדעת בקובץ הזה:
// - Code-behind = הקובץ xaml.cs. בו נמצא הקוד שרץ כשהמשתמש לוחץ או מקליד.
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - DataContext = העצם שממנו המסך לוקח את הנתונים בשביל הקישור.
// - חלון מודאלי (modal) = חלון שנפתח עם ShowDialog. חייבים לסגור אותו לפני שחוזרים לחלון הקודם.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.Contracts;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>מחלקה חלקית (partial): חלון ההעברות והסטטיסטיקות. נפתח מ־MainWindow, ומוצג רק למאמן.</summary>
public partial class Cycle4Window : Window
{
    /// <summary>פעולה בונה (constructor): יוצרת את ה־ViewModel, מחברת אותו למסך דרך DataContext וטוענת נתונים כשהחלון נפתח.</summary>
    public Cycle4Window(
        WcfServiceClient service, AccountSessionViewModel session, Action<TransferDto> rememberTransfer)
    {
        InitializeComponent();
        var model = new Cycle4ContentViewModel(service, session, ConfirmDelete, rememberTransfer);
        DataContext = model;
        Loaded += async (_, _) => await model.InitializeAsync();
    }

    /// <summary>מטפל באירוע (event handler): לחיצה על „חזרה”. סוגרת את החלון וחוזרת ל־MainWindow.</summary>
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>מציגה חלון הודעה (MessageBox) „למחוק?” ומחזירה true רק אם לחצו „כן”.</summary>
    private bool ConfirmDelete(string description) =>
        MessageBox.Show(this, $"למחוק את {description}?", "אישור מחיקה",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No,
            MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) == MessageBoxResult.Yes;
}

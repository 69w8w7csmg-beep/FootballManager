// מה הקובץ עושה: הקוד של חלון ההעברות והסטטיסטיקות. קצר, כי הלוגיקה נמצאת ב־Cycle4ContentViewModel.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: Cycle4Window.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.Contracts;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>חלון ההעברות והסטטיסטיקות. נפתח מ־MainWindow, ומוצג רק למאמן.</summary>
public partial class Cycle4Window : Window
{
    /// <summary>יוצר את ה־ViewModel, מחבר אותו למסך דרך DataContext וטוען נתונים כשהחלון נפתח.</summary>
    public Cycle4Window(
        WcfServiceClient service, AccountSessionViewModel session, Action<TransferDto> rememberTransfer)
    {
        InitializeComponent();
        var model = new Cycle4ContentViewModel(service, session, ConfirmDelete, rememberTransfer);
        DataContext = model;
        Loaded += async (_, _) => await model.InitializeAsync();
    }

    /// <summary>לחיצה על „חזרה”. סוגרת את החלון וחוזרת ל־MainWindow.</summary>
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>מציגה חלון „למחוק?” ומחזירה true רק אם לחצו „כן”.</summary>
    private bool ConfirmDelete(string description) =>
        MessageBox.Show(this, $"למחוק את {description}?", "אישור מחיקה",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No,
            MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) == MessageBoxResult.Yes;
}

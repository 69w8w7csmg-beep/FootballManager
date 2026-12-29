// מטרה: הקוד של חלון הצ׳אט: מה קורה כשלוחצים על הכפתורים.
// מי משתמש: AiChatWindow.xaml ו־MainWindow.
// פעולות: Send_Click, Reset_Click ועדכון התשובה.
// תלויות: WcfServiceClient ו־AccountSessionViewModel.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: AiChatWindow.xaml הוא העיצוב, הקובץ הזה הוא הקוד.
// מושגים שחובה לדעת בקובץ הזה:
// - Code-behind = הקובץ xaml.cs. בו נמצא הקוד שרץ כשהמשתמש לוחץ או מקליד.
// - מטפל באירוע (event handler) = הפעולה שרצה כשקורה אירוע. Click מחבר בין לחיצה על כפתור לבין הפעולה.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using FootballManager.Contracts;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>מחלקה חלקית (partial): חלון הצ׳אט. יורש מ־Window. נפתח מהכפתור „צ׳אט בינה” שב־MainWindow.</summary>
public partial class AiChatWindow : Window
{
    // החיבור לשרת.
    private readonly WcfServiceClient _service;
    // פרטי המשתמש המחובר.
    private readonly AccountSessionViewModel _session;

    /// <summary>פעולה בונה (constructor): פותחת את החלון. InitializeComponent קורא את קובץ ה־XAML ויוצר את הפקדים.</summary>
    /// <param name="service">החיבור לשרת.</param>
    /// <param name="session">פרטי המשתמש המחובר.</param>
    public AiChatWindow(WcfServiceClient service, AccountSessionViewModel session)
    {
        InitializeComponent();
        _service = service;
        _session = session;
    }

    /// <summary>מטפל באירוע (event handler): לחיצה על „שלח שאלה”. בדיקת תקינות (3 עד 1000 תווים), שליחה
    /// לשרת, והוספת התשובה לשיחה. await מחכה בלי לתקוע את החלון.</summary>
    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        var question = QuestionBox.Text.Trim();
        if (question.Length < 3 || question.Length > 1000)
        {
            StatusText.Text = "יש להזין שאלה באורך 3 עד 1000 תווים.";
            return;
        }
        // נועלים את הכפתורים כדי שלא ישלחו פעמיים.
        SendButton.IsEnabled = false;
        ResetButton.IsEnabled = false;
        StatusText.Text = "ממתין לתשובת השרת…";
        try
        {
            var result = await _service.ChatAsync(new AiChatRequestDto
            {
                SessionToken = _session.SessionToken, Question = question
            });
            StatusText.Text = result.Message;
            if (!result.Succeeded) return;
            if (TranscriptText.Text == "אפשר לשאול שאלה כדי להתחיל.") TranscriptText.Text = string.Empty;
            TranscriptText.Text += $"אני: {question}\n\nעוזר: {result.Answer}\n";
            // הצ׳אט יכול גם להוסיף שחקן למועדפים. אם זה קרה, כותבים את זה בשיחה.
            if (result.AddedFavoritePlayerId > 0) TranscriptText.Text += "המועדף נשמר במסד.\n";
            TranscriptText.Text += "\n";
            QuestionBox.Clear();
            ChatScroll.ScrollToEnd();
        }
        catch (Exception)
        {
            StatusText.Text = "לא ניתן לקבל תשובה כרגע. בדוק שהשרת פועל ונסה שוב.";
        }
        finally { SendButton.IsEnabled = true; ResetButton.IsEnabled = true; }
    }

    /// <summary>מטפל באירוע (event handler): לחיצה על „אפס שיחה”. השרת מוחק את היסטוריית השיחה והמסך מתנקה.</summary>
    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        SendButton.IsEnabled = false;
        ResetButton.IsEnabled = false;
        try
        {
            var result = await _service.ChatAsync(new AiChatRequestDto
            {
                SessionToken = _session.SessionToken, ResetHistory = true
            });
            StatusText.Text = result.Message;
            if (result.Succeeded) TranscriptText.Text = "אפשר לשאול שאלה כדי להתחיל.";
        }
        catch (Exception) { StatusText.Text = "לא ניתן לאפס את השיחה כרגע."; }
        finally { SendButton.IsEnabled = true; ResetButton.IsEnabled = true; }
    }
}

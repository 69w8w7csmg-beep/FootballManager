// מטרה: החלון הראשון שנפתח. מציג בתוך WPF את דף workspace.html, אותו דף שיש באתר ובאנדרואיד.
// מי משתמש: App.xaml.cs, שפותח אותו ראשון.
// פעולות: Initialize מציגה את הדף, Receive מעבירה בקשות מהדף לשרת.
// תלויות: WcfServiceClient, WebView2 והקובץ workspace.html.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// אין לו קובץ xaml: החלון נבנה כולו בקוד C#.
// מושגים שחובה לדעת בקובץ הזה:
// - WebView = פקד שמציג דף אינטרנט בתוך תוכנה.
// - גשר (bridge) = העברת הודעות בין דף האינטרנט לבין התוכנה שמציגה אותו.
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using FootballManager.Contracts;
using FootballManager.WPF.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace FootballManager.WPF.Views;

/// <summary>חלון עם דפדפן פנימי (WebView2). הדף שולח הודעות לחלון, והחלון שולח אותן לשרת. החלון הוא הגשר (bridge) ביניהם.</summary>
public sealed class FootballWorkspaceWindow : Window
{
    // הדפדפן הפנימי.
    private readonly WebView2 _view = new();
    // החיבור לשרת.
    private readonly WcfServiceClient _service = new();
    // אסימון הכניסה. נשמר כאן ולא עובר לדף.
    private string _token;
    // איזה מסך לפתוח בדף, למשל home או scout.
    private readonly string _initialView;
    // true אחרי שהחלון נסגר, כדי לא לשלוח תשובה לחלון סגור.
    private bool _closed;
    // הגדרות הסריאליזציה: איך להפוך עצם לטקסט JSON.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>פעולה בונה (constructor): בונה את החלון: גודל, כותרת, כפתור למעלה ודפדפן מתחתיו.</summary>
    public FootballWorkspaceWindow(string token = "", string initialView = "home")
    {
        _token = token; _initialView = initialView;
        Title = "FootballManager · כדורגל אמיתי";
        Width = 1280; Height = 860; MinWidth = 800; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var layout = new DockPanel { Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(11,20,33)) };
        // כפתור „ניהול ויכולות קודמות”. לחיצה עליו פותחת את MainWindow.
        var legacy = new Button { Content = "ניהול ויכולות קודמות", Padding = new Thickness(14, 7, 14, 7), HorizontalAlignment = HorizontalAlignment.Right, Background = System.Windows.Media.Brushes.Transparent, Foreground = System.Windows.Media.Brushes.White, BorderThickness = new Thickness(0) };
        legacy.Click += (_, _) => new MainWindow().Show();
        // מצמידים את הכפתור למעלה, והדפדפן ממלא את שאר החלון.
        DockPanel.SetDock(legacy, Dock.Top); layout.Children.Add(legacy); layout.Children.Add(_view); Content = layout;
        Loaded += Initialize;
        Closed += (_, _) => { _closed = true; _view.Dispose(); };
    }

    /// <summary>מטפל באירוע (event handler): רצה כשהחלון נפתח. מכינה את הדפדפן וטוענת את הדף.</summary>
    private async void Initialize(object sender, RoutedEventArgs args)
    {
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(null,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "WpfWebView"));
            await _view.EnsureCoreWebView2Async(environment);
            // הדף נטען מתיקייה במחשב, דרך כתובת פנימית.
            _view.CoreWebView2.SetVirtualHostNameToFolderMapping("footballmanager.local", Path.Combine(AppContext.BaseDirectory, "Workspace"), CoreWebView2HostResourceAccessKind.DenyCors);
            // חוסמים מעבר לכל כתובת אחרת.
            _view.CoreWebView2.NavigationStarting += (_, e) =>
            {
                if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "footballmanager.local") e.Cancel = true;
            };
            // חוסמים פתיחה של חלונות נוספים.
            _view.CoreWebView2.NewWindowRequested += (_, e) => e.Handled = true;
            // הרשמה לאירוע: כשהדף שולח הודעה, הפעולה Receive מטפלת בה.
            _view.CoreWebView2.WebMessageReceived += Receive;
            _view.Source = new Uri("https://footballmanager.local/workspace.html?view=" + Uri.EscapeDataString(_initialView));
        }
        catch (Exception)
        {
            MessageBox.Show(this, "לא ניתן לטעון את סביבת הכדורגל. יש לוודא ש־Microsoft Edge WebView2 Runtime מותקן.", "FootballManager");
        }
    }

    /// <summary>מטפל באירוע (event handler): מקבלת בקשה מהדף, שולחת אותה לשרת ומחזירה לדף את התשובה.</summary>
    private async void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        // אבטחה: מקבלים הודעות רק מהדף שלנו.
        if (!Uri.TryCreate(args.Source, UriKind.Absolute, out var source) || source.Host != "footballmanager.local") return;
        int id = 0;
        FootballHubResponseDto response;
        try
        {
            // קוראים מההודעה את מספר הבקשה, שם הפעולה והנתונים.
            using var message = JsonDocument.Parse(args.WebMessageAsJson);
            id = message.RootElement.GetProperty("id").GetInt32();
            var request = new FootballHubRequestDto
            {
                Action = message.RootElement.GetProperty("action").GetString() ?? "",
                PayloadJson = message.RootElement.GetProperty("payloadJson").GetString() ?? "{}"
            };
            response = await _service.FootballHubAsync(_token, request);
            // אחרי כניסה שומרים את האסימון בחלון, ומוחקים אותו מהתשובה כדי שהדף לא יראה אותו.
            if (response.SessionToken.Length > 0) _token = response.SessionToken;
            if (request.Action == "logout") _token = "";
            response.SessionToken = "";
        }
        catch (Exception)
        {
            response = new FootballHubResponseDto { Status = 503, Message = "לא ניתן להגיע לשרת WCF. ודא שהשרת פועל." };
        }
        if (!_closed) _view.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { id, response }, Json));
    }
}

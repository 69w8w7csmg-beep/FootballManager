// מטרה: המסך הראשון באפליקציה: מציג את workspace.html בתוך WebView ומחבר אותו לשרת.
// מי משתמש: App.cs. ב־WPF יש מסך דומה: FootballWorkspaceWindow.
// פעולות: OnAppearing טוענת את הדף, Receive מקבלת ממנו בקשה ומחזירה תשובה.
// תלויות: WcfClient, MainPage, WebView והקובץ workspace.html.
// התיקייה: Views = המסכים של האפליקציה.
// המסך כתוב כולו ב־C#, בלי קובץ XAML.
// מושגים שחובה לדעת בקובץ הזה:
// - ContentPage = מסך אחד באפליקציה.
// - WebView = פקד שמציג דף אינטרנט בתוך תוכנה.
// - גשר (bridge) = העברת הודעות בין דף האינטרנט לבין התוכנה שמציגה אותו.
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Text.Json;
using FootballManager.AndroidClient.Services;
using FootballManager.Contracts;

namespace FootballManager.AndroidClient.Views;

/// <summary>מסך (ContentPage) עם כפתור למעלה ו־WebView מתחתיו. הוא הגשר (bridge) בין הדף לשרת.</summary>
public sealed class FootballWorkspacePage : ContentPage
{
    // הפקד שמציג את דף ה־HTML.
    private readonly WebView _view = new();
    // החיבור לשרת.
    private readonly WcfClient _service;
    // האסימון של המשתמש. נשמר כאן ולא עובר לדף.
    private string _token = "";
    // הגדרות הכתיבה ל־JSON.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    // האם הדף כבר נטען, כדי לא לטעון אותו פעמיים.
    private bool _loaded;
    // המסך של הניהול והיכולות הקודמות.
    private readonly MainPage _legacy;

    /// <summary>פעולה בונה (constructor): בונה את המסך: כפתור (Button) „ניהול ויכולות קודמות” ומתחתיו ה־WebView.</summary>
    public FootballWorkspacePage(WcfClient service, MainPage legacy)
    {
        _service = service; _legacy = legacy;
        Title = "FootballManager";
        var layout = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
        var old = new Button { Text = "ניהול ויכולות קודמות", BackgroundColor = Color.FromArgb("#0B1421"), TextColor = Color.FromArgb("#F4C928") };
        // לחיצה על הכפתור פותחת את MainPage מעל המסך הזה (PushModalAsync).
        old.Clicked += async (_, _) => await Navigation.PushModalAsync(_legacy);
        layout.Add(old, 0, 0); layout.Add(_view, 0, 1); Content = layout;
        // כל בקשה של הדף עוברת דרך הפעולה Receive.
        _view.Navigating += Receive;
    }

    /// <summary>דריסה (override): כשהמסך מוצג בפעם הראשונה: טוענת את קובצי workspace מתוך האפליקציה ומחברת אותם לדף אחד.</summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        try
        {
            async Task<string> Asset(string file)
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync(file);
                using var reader = new StreamReader(stream);
                return await reader.ReadToEndAsync();
            }
            // העיצוב והקוד מוכנסים לתוך ה־HTML, כי באפליקציה אין שרת שמגיש אותם.
            var html = await Asset("workspace.html");
            html = html.Replace("<link rel=\"stylesheet\" href=\"workspace.css\">", "<style>" + await Asset("workspace.css") + "</style>")
                .Replace("<script defer src=\"workspace.js\"></script>", "")
                .Replace("</body>", "<script>window.fmMaui=true;</script><script>" + await Asset("workspace.js") + "</script></body>");
            _view.Source = new HtmlWebViewSource { Html = html, BaseUrl = "https://footballmanager.local/" };
        }
        catch (Exception)
        { await DisplayAlert("FootballManager", "לא ניתן לטעון את מסכי הכדורגל מהחבילה.", "אישור"); }
    }

    /// <summary>מטפל באירוע (event handler): מקבלת בקשה מהדף, שולחת אותה לשרת ומחזירה לדף את התשובה.</summary>
    private async void Receive(object? sender, WebNavigatingEventArgs args)
    {
        // כתובת שמתחילה ב־fmbridge היא בקשה של הדף שלנו ולא מעבר לאתר אחר.
        if (args.Url.StartsWith("fmbridge://request?data=", StringComparison.Ordinal))
        {
            args.Cancel = true;
            int id = 0; FootballHubResponseDto response;
            try
            {
                using var document = JsonDocument.Parse(Uri.UnescapeDataString(args.Url["fmbridge://request?data=".Length..]));
                var message = document.RootElement;
                id = message.GetProperty("id").GetInt32();
                var request = new FootballHubRequestDto { Action = message.GetProperty("action").GetString() ?? "", PayloadJson = message.GetProperty("payloadJson").GetString() ?? "{}" };
                response = await _service.FootballHubAsync(_token, request);
                // שומרים את האסימון כאן ומוחקים אותו מהתשובה לדף.
                if (response.SessionToken.Length > 0) _token = response.SessionToken;
                if (request.Action == "logout") _token = "";
                response.SessionToken = "";
            }
            catch (Exception)
            { response = new FootballHubResponseDto { Status = 503, Message = "לא ניתן להגיע לשרת. בדוק את חיבור הטלפון לשרת." }; }
            try { await _view.EvaluateJavaScriptAsync("window.fmBridgeReceive(" + JsonSerializer.Serialize(new { id, response }, Json) + ")"); }
            catch (Exception) { /* המסך עשוי להיסגר בזמן שהבקשה מסתיימת. */ }
        }
        // חוסמים מעבר לכל אתר אחר.
        else if (args.Url is not ("about:blank" or "https://footballmanager.local/"))
        { args.Cancel = true; }
    }
}

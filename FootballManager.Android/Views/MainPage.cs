// מה הקובץ עושה: מסך הניהול באפליקציה, חלק ראשון: תפריט, כניסה, הרשמה והפקדים המשותפים.
// התיקייה: Views = המסכים של האפליקציה.
// מי משתמש בו: FootballWorkspacePage, דרך הכפתור „ניהול ויכולות קודמות”.
// החלק השני נמצא ב־MainPage.Content.cs. שני הקבצים הם אותה מחלקה (partial).
// הניווט: יש מסך אחד. בכל מעבר מנקים אותו ובונים את הפקדים מחדש.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Net;
using System.Runtime.Serialization;
using System.Xml;
using FootballManager.AndroidClient.Services;
using FootballManager.Contracts;

namespace FootballManager.AndroidClient.Views;

/// <summary>המסך עצמו. הפקדים נוצרים בקוד C#, בלי XAML.</summary>
public sealed partial class MainPage : ContentPage
{
    // צבע הרקע.
    private static readonly Color Ink = Color.FromArgb("#0C1724");
    // צבע של כרטיסים ושדות.
    private static readonly Color Panel = Color.FromArgb("#1C2C40");
    // הצהוב של הכפתורים החשובים.
    private static readonly Color Amber = Color.FromArgb("#F4C842");
    // צבע הטקסט.
    private static readonly Color Light = Color.FromArgb("#F0F5FA");
    // החיבור לשרת.
    private readonly WcfClient _service;
    // האזור שבו מסודרים הפקדים זה מתחת לזה.
    private readonly VerticalStackLayout _screen = new() { Spacing = 12, Padding = new Thickness(22, 16) };
    // טקסט: מי מחובר.
    private readonly Label _account = new() { TextColor = Light };
    // טקסט: הודעות למשתמש.
    private readonly Label _notice = new() { TextColor = Light, FontSize = 15, Margin = new Thickness(0, 5) };
    // האסימון של המשתמש המחובר.
    private string _token = "";
    // התפקיד. Guest = אורח.
    private string _role = "Guest";
    // שם המשתמש.
    private string _username = "";
    // האם מחכים עכשיו לשרת. מונע לחיצה כפולה.
    private bool _busy;

    /// <summary>מגדיר כיוון מימין לשמאל ומציג את התפריט.</summary>
    /// <param name="service">מתאם חוזה WCF של Android.</param>
    public MainPage(WcfClient service)
    {
        _service = service;
        FlowDirection = FlowDirection.RightToLeft;
        BackgroundColor = Ink;
        Content = new ScrollView { Content = _screen };
        ShowMenu();
    }

    /// <summary>מתחילה מסך חדש: מנקה, ומציגה לוגו, שם משתמש, כפתור חזרה וכותרת.</summary>
    /// <param name="title">טקסט הכותרת או הכפתור.</param>
    /// <param name="showBack">האם להציג כפתור חזרה לתפריט הראשי.</param>
    private void StartScreen(string title, bool showBack = true)
    {
        _screen.Children.Clear();
        var brand = Text("FOOTBALL MANAGER", 15, Amber);
        brand.FontAttributes = FontAttributes.Bold;
        brand.FlowDirection = FlowDirection.LeftToRight;
        brand.HorizontalOptions = LayoutOptions.End;
        _screen.Children.Add(brand);
        _account.Text = _role == "Guest" ? "מצב אורח" : $"{_username} · {RoleLabel(_role)}";
        _screen.Children.Add(_account);
        if (showBack) _screen.Children.Add(Button("חזרה לתפריט", ShowMenu));
        var heading = Text(title, 28);
        heading.FontAttributes = FontAttributes.Bold;
        _screen.Children.Add(heading);
        _notice.Text = "";
        _screen.Children.Add(_notice);
    }

    /// <summary>התפריט הראשי. הכפתורים משתנים לפי התפקיד.</summary>
    private void ShowMenu()
    {
        StartScreen("תפריט ראשי", showBack: false);
        if (_role == "Guest")
        {
            _screen.Children.Add(Button("כניסה לחשבון", () => ShowAccount(false), primary: true));
            _screen.Children.Add(Button("הרשמה כשחקן", () => ShowAccount(true)));
        }
        else
        {
            _screen.Children.Add(AsyncButton("התנתקות", LogoutAsync));
        }
        _screen.Children.Add(AsyncButton("שחקנים", () => ShowPlayersAsync(false)));
        _screen.Children.Add(AsyncButton("קבוצות וסגלים", ShowTeamsAsync));
        _screen.Children.Add(AsyncButton("משחקים ותוצאות", ShowMatchesAsync));
        if (_role == "Player") _screen.Children.Add(AsyncButton("המועדפים שלי", () => ShowPlayersAsync(true)));
        if (_role == "Admin") _screen.Children.Add(AsyncButton("ניהול משתמשים", ShowUsersAsync));
    }

    /// <summary>טופס כניסה או הרשמה. registering אומר איזה מהם.</summary>
    /// <param name="registering">האם המסך מציג הרשמה במקום כניסה.</param>
    private void ShowAccount(bool registering)
    {
        StartScreen(registering ? "הרשמה כשחקן" : "כניסה לחשבון");
        var username = Field("שם משתמש");
        var password = Field("סיסמה", secret: true);
        username.MaxLength = 30;
        password.MaxLength = 128;
        Entry? confirmation = registering ? Field("אימות סיסמה", secret: true) : null;
        // הכפתור נעול עד שהשדות תקינים.
        var submit = AsyncButton(registering ? "יצירת חשבון" : "התחברות",
            () => registering ? RegisterAsync(username.Text.Trim(), password.Text) : LoginAsync(username.Text.Trim(), password.Text),
            primary: true);
        // נבדק בכל הקלדה.
        void Validate(object? sender, TextChangedEventArgs args)
        {
            var name = username.Text?.Trim() ?? "";
            var pass = password.Text ?? "";
            submit.IsEnabled = ValidUsername(name) && pass.Length is >= 8 and <= 128 &&
                (!registering || confirmation!.Text == pass);
        }
        username.TextChanged += Validate;
        password.TextChanged += Validate;
        if (confirmation != null) confirmation.TextChanged += Validate;
        submit.IsEnabled = false;
        _screen.Children.Add(submit);
    }

    /// <summary>התחברות: שולחת שם וסיסמה, שומרת אסימון ותפקיד ומציגה את התפריט.</summary>
    /// <param name="username">שם החשבון מהטופס.</param>
    /// <param name="password">הסיסמה שהוקלדה בטופס.</param>
    private async Task LoginAsync(string username, string password)
    {
        var result = await _service.CallAsync<LoginResponseDto>("Login",
            ("request", new LoginRequestDto { Username = username, Password = password }));
        if (result.Succeeded)
        {
            _token = result.SessionToken;
            _role = result.Role;
            _username = result.Username;
            ShowMenu();
        }
        SetNotice(result.Message, !result.Succeeded);
    }

    /// <summary>הרשמה כשחקן. אחרי הצלחה עוברת לטופס הכניסה.</summary>
    /// <param name="username">שם החשבון מהטופס.</param>
    /// <param name="password">הסיסמה שהוקלדה בטופס.</param>
    private async Task RegisterAsync(string username, string password)
    {
        var result = await _service.CallAsync<OperationResultDto>("Register",
            ("request", new RegisterRequestDto { Username = username, Password = password }));
        if (result.Succeeded) ShowAccount(false);
        SetNotice(result.Message, !result.Succeeded);
    }

    /// <summary>התנתקות. מוחקת את האסימון גם אם השרת לא ענה.</summary>
    private async Task LogoutAsync()
    {
        try { await _service.CallAsync<OperationResultDto>("Logout", ("sessionToken", _token)); }
        finally
        {
            _token = "";
            _username = "";
            _role = "Guest";
            ShowMenu();
        }
    }

    /// <summary>מפעילה כל פעולה שפונה לשרת: מונעת לחיצה כפולה והופכת שגיאות להודעה בעברית. action הוא Delegate.</summary>
    /// <param name="action">הפעולה שמפעילים כשהמשתמש לוחץ.</param>
    private async Task RunAsync(Func<Task> action)
    {
        if (_busy) return;
        _busy = true;
        try { await action(); }
        catch (WcfRequestException error)
        {
            // Status הוא מתשובת HTTP של WCF. התפריט המקומי משמש להצגת מסכים בלבד.
            SetNotice(error.Status switch
            {
                HttpStatusCode.Unauthorized => "401 Unauthorized · יש להתחבר לחשבון.",
                HttpStatusCode.Forbidden => "403 Forbidden · אין הרשאה לפעולה זו.",
                _ => $"שגיאה מהשרת ({(int)error.Status})."
            }, true);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or XmlException or SerializationException)
        {
            SetNotice("לא התקבלה תשובה תקינה משרת WCF. בדוק שהשרת וחיבור ה־USB פעילים.", true);
        }
        finally { _busy = false; }
    }

    /// <summary>מציגה הודעה. שגיאה מוצגת בצבע אחר.</summary>
    /// <param name="message">ההודעה שמוצגת למשתמש.</param>
    /// <param name="error">האם להדגיש את ההודעה כשגיאה.</param>
    private void SetNotice(string message, bool error = false)
    {
        _notice.Text = message;
        _notice.TextColor = error ? Color.FromArgb("#FFD0C9") : Color.FromArgb("#ABD9EE");
    }

    /// <summary>יוצרת כפתור לפעולה רגילה (Action).</summary>
    /// <param name="title">טקסט הכותרת או הכפתור.</param>
    /// <param name="action">הפעולה שמפעילים כשהמשתמש לוחץ.</param>
    /// <param name="primary">האם להשתמש בצבע של כפתור הפעולה העיקרית.</param>
    private Button Button(string title, Action action, bool primary = false)
    {
        var button = StyledButton(title, primary);
        button.Clicked += (_, _) => { if (!_busy) action(); };
        return button;
    }

    /// <summary>יוצרת כפתור לפעולה שפונה לשרת (Func שמחזיר Task).</summary>
    /// <param name="title">טקסט הכותרת או הכפתור.</param>
    /// <param name="action">הפעולה שמפעילים כשהמשתמש לוחץ.</param>
    /// <param name="primary">האם להשתמש בצבע של כפתור הפעולה העיקרית.</param>
    private Button AsyncButton(string title, Func<Task> action, bool primary = false)
    {
        var button = StyledButton(title, primary);
        button.Clicked += async (_, _) => await RunAsync(action);
        return button;
    }

    /// <summary>העיצוב המשותף של כל הכפתורים.</summary>
    /// <param name="title">טקסט הכותרת או הכפתור.</param>
    /// <param name="primary">האם להשתמש בצבע של כפתור הפעולה העיקרית.</param>
    private static Button StyledButton(string title, bool primary) => new()
    {
        Text = title, BackgroundColor = primary ? Amber : Panel, TextColor = primary ? Ink : Light,
        CornerRadius = 10, MinimumHeightRequest = 46, FontSize = 15
    };

    /// <summary>יוצרת כיתוב ותיבת הקלדה (Entry). secret מסתיר את הטקסט, כמו בסיסמה.</summary>
    /// <param name="label">שם השדה שמוצג ליד הפקד.</param>
    /// <param name="value">הערך הראשוני לתצוגה.</param>
    /// <param name="number">האם לפתוח מקלדת מספרית.</param>
    /// <param name="secret">האם להסתיר את התווים בזמן ההקלדה.</param>
    private Entry Field(string label, string? value = null, bool number = false, bool secret = false)
    {
        _screen.Children.Add(Text(label, 14));
        var entry = new Entry { Text = value, Placeholder = label, IsPassword = secret, TextColor = Light,
            PlaceholderColor = Color.FromArgb("#9DB1C6"), BackgroundColor = Panel,
            Keyboard = number ? Keyboard.Numeric : Keyboard.Text, MinimumHeightRequest = 48 };
        _screen.Children.Add(entry);
        return entry;
    }

    /// <summary>יוצרת רשימת בחירה (Picker).</summary>
    /// <param name="label">שם השדה שמוצג ליד הפקד.</param>
    /// <param name="rows">רשימת הערכים בתפריט הבחירה.</param>
    /// <param name="selected">אינדקס הבחירה הראשונית, או ‎-1 בלי בחירה.</param>
    private Picker Choice<T>(string label, IList<T> rows, int selected = -1)
    {
        _screen.Children.Add(Text(label, 14));
        var picker = new Picker { Title = label, ItemsSource = (System.Collections.IList)rows, TextColor = Light,
            TitleColor = Light, BackgroundColor = Panel, SelectedIndex = selected };
        _screen.Children.Add(picker);
        return picker;
    }

    /// <summary>יוצרת טקסט להצגה (Label).</summary>
    /// <param name="size">גודל הגופן.</param>
    /// <param name="color">צבע מותאם, או null לשימוש בצבע הרגיל.</param>
    private static Label Text(string text, double size, Color? color = null) =>
        new() { Text = text, FontSize = size, TextColor = color ?? Light, LineBreakMode = LineBreakMode.WordWrap };

    /// <summary>אותם חוקים כמו בשרת: 3 עד 30 תווים באנגלית, ספרות וקו תחתון.</summary>
    /// <param name="name">שם המשתמש מהטופס.</param>
    private static bool ValidUsername(string name) =>
        name.Length is >= 3 and <= 30 && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');

    /// <summary>שם התפקיד בעברית.</summary>
    /// <param name="role">שם התפקיד שהשרת החזיר.</param>
    private static string RoleLabel(string role) => role switch
    {
        "Player" => "שחקן", "Manager" => "מאמן", "Admin" => "אדמין", _ => "אורח"
    };
}

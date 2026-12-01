using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using FootballManager.Contracts;
using FootballManager.WPF.Services;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace FootballManager.WPF.Views;

/// <summary>מארח WPF למסכי הכדורגל. HTML הוא שכבת התצוגה בלבד; כל הנתונים עוברים בגשר C# אל חוזה SOAP.</summary>
public sealed class FootballWorkspaceWindow : Window
{
    private readonly WebView2 _view = new();
    private readonly WcfServiceClient _service = new();
    private string _token;
    private readonly string _initialView;
    private bool _closed;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>פותח את המסכים המעודכנים, ויכול לקבל חיבור קיים מחלון ותיק.</summary>
    public FootballWorkspaceWindow(string token = "", string initialView = "home")
    {
        _token = token; _initialView = initialView;
        Title = "FootballManager · כדורגל אמיתי";
        Width = 1280; Height = 860; MinWidth = 800; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var layout = new DockPanel { Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(11,20,33)) };
        var legacy = new Button { Content = "ניהול ויכולות קודמות", Padding = new Thickness(14, 7, 14, 7), HorizontalAlignment = HorizontalAlignment.Right, Background = System.Windows.Media.Brushes.Transparent, Foreground = System.Windows.Media.Brushes.White, BorderThickness = new Thickness(0) };
        legacy.Click += (_, _) => new MainWindow().Show();
        DockPanel.SetDock(legacy, Dock.Top); layout.Children.Add(legacy); layout.Children.Add(_view); Content = layout;
        Loaded += Initialize;
        Closed += (_, _) => { _closed = true; _view.Dispose(); };
    }

    /// <summary>טוען קבצים מקומיים תחת מקור מוגדר; חוסם ניווט למקור אחר בעל גישה לגשר.</summary>
    private async void Initialize(object sender, RoutedEventArgs args)
    {
        try
        {
            var environment = await CoreWebView2Environment.CreateAsync(null,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "WpfWebView"));
            await _view.EnsureCoreWebView2Async(environment);
            _view.CoreWebView2.SetVirtualHostNameToFolderMapping("footballmanager.local", Path.Combine(AppContext.BaseDirectory, "Workspace"), CoreWebView2HostResourceAccessKind.DenyCors);
            _view.CoreWebView2.NavigationStarting += (_, e) =>
            {
                if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "footballmanager.local") e.Cancel = true;
            };
            _view.CoreWebView2.NewWindowRequested += (_, e) => e.Handled = true;
            _view.CoreWebView2.WebMessageReceived += Receive;
            _view.Source = new Uri("https://footballmanager.local/workspace.html?view=" + Uri.EscapeDataString(_initialView));
        }
        catch (Exception)
        {
            MessageBox.Show(this, "לא ניתן לטעון את סביבת הכדורגל. יש לוודא ש־Microsoft Edge WebView2 Runtime מותקן.", "FootballManager");
        }
    }

    /// <summary>מקבל פעולה מהעמוד המקומי, שומר את האסימון במארח ומחזיר תשובה בלי לחשוף אותו ל־JavaScript.</summary>
    private async void Receive(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (!Uri.TryCreate(args.Source, UriKind.Absolute, out var source) || source.Host != "footballmanager.local") return;
        int id = 0;
        FootballHubResponseDto response;
        try
        {
            using var message = JsonDocument.Parse(args.WebMessageAsJson);
            id = message.RootElement.GetProperty("id").GetInt32();
            var request = new FootballHubRequestDto
            {
                Action = message.RootElement.GetProperty("action").GetString() ?? "",
                PayloadJson = message.RootElement.GetProperty("payloadJson").GetString() ?? "{}"
            };
            response = await _service.FootballHubAsync(_token, request);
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

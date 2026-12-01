using System.Text.Json;
using FootballManager.AndroidClient.Services;
using FootballManager.Contracts;

namespace FootballManager.AndroidClient.Views;

/// <summary>מארח MAUI למסכים מותאמי טלפון. הגשר מפעיל SOAP באמצעות WcfClient; אין גישה ישירה לספק או למסד.</summary>
public sealed class FootballWorkspacePage : ContentPage
{
    private readonly WebView _view = new();
    private readonly WcfClient _service;
    private string _token = "";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private bool _loaded;
    private readonly MainPage _legacy;

    public FootballWorkspacePage(WcfClient service, MainPage legacy)
    {
        _service = service; _legacy = legacy;
        Title = "FootballManager";
        var layout = new Grid { RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)] };
        var old = new Button { Text = "ניהול ויכולות קודמות", BackgroundColor = Color.FromArgb("#0B1421"), TextColor = Color.FromArgb("#F4C928") };
        old.Clicked += async (_, _) => await Navigation.PushModalAsync(_legacy);
        layout.Add(old, 0, 0); layout.Add(_view, 0, 1); Content = layout;
        _view.Navigating += Receive;
    }

    /// <summary>טוען את נכסי התצוגה מחבילת היישום ומגדיר גשר לפני אתחול המסכים.</summary>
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
            var html = await Asset("workspace.html");
            html = html.Replace("<link rel=\"stylesheet\" href=\"workspace.css\">", "<style>" + await Asset("workspace.css") + "</style>")
                .Replace("<script defer src=\"workspace.js\"></script>", "")
                .Replace("</body>", "<script>window.fmMaui=true;</script><script>" + await Asset("workspace.js") + "</script></body>");
            _view.Source = new HtmlWebViewSource { Html = html, BaseUrl = "https://footballmanager.local/" };
        }
        catch (Exception)
        { await DisplayAlert("FootballManager", "לא ניתן לטעון את מסכי הכדורגל מהחבילה.", "אישור"); }
    }

    /// <summary>מיירט הודעות מהמסך המקומי. ניווט חיצוני אינו מקבל גישה לאסימון החשבון.</summary>
    private async void Receive(object? sender, WebNavigatingEventArgs args)
    {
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
                if (response.SessionToken.Length > 0) _token = response.SessionToken;
                if (request.Action == "logout") _token = "";
                response.SessionToken = "";
            }
            catch (Exception)
            { response = new FootballHubResponseDto { Status = 503, Message = "לא ניתן להגיע לשרת. בדוק את חיבור הטלפון לשרת." }; }
            try { await _view.EvaluateJavaScriptAsync("window.fmBridgeReceive(" + JsonSerializer.Serialize(new { id, response }, Json) + ")"); }
            catch (Exception) { /* המסך עשוי להיסגר בזמן שהבקשה מסתיימת. */ }
        }
        else if (args.Url is not ("about:blank" or "https://footballmanager.local/"))
        { args.Cancel = true; }
    }
}

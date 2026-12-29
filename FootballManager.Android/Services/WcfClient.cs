// מה הקובץ עושה: המקום היחיד באפליקציה שמדבר עם השרת. בונה הודעת SOAP, שולח אותה וקורא את התשובה.
// התיקייה: Services = הקוד שמדבר עם השרת.
// מי משתמש בו: MainPage ו־FootballWorkspacePage.
// ב־WPF יש ספרייה מוכנה ל־WCF. כאן ההודעה נבנית בקוד שלנו.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Net;
using System.Runtime.Serialization;
using System.Text;
using System.Xml.Linq;
using FootballManager.Contracts;

namespace FootballManager.AndroidClient.Services;

/// <summary>הלקוח של שרת ה־WCF באפליקציה.</summary>
public sealed class WcfClient(HttpClient http)
{
    /// <summary>שולחת פעולה של מסך הכדורגל האמיתי. הופכת 401 ו־403 להודעה בעברית.</summary>
    public async Task<FootballHubResponseDto> FootballHubAsync(string token, FootballHubRequestDto request)
    {
        try { return await CallAsync<FootballHubResponseDto>("FootballHub", ("sessionToken", token), ("request", request)); }
        catch (WcfRequestException error) when (error.Status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return new FootballHubResponseDto { Status = (int)error.Status, Message = error.Status == HttpStatusCode.Unauthorized
                ? "נדרשת התחברות פעילה." : "אין לחשבון הרשאה לפעולה זו." };
        }
    }
    // הכתובת של השרת. בטלפון מחובר בכבל, Start-MAUI.ps1 מחבר את הפורט 5152 של הטלפון למחשב.
    private static readonly Uri Address = new("http://localhost:5152/FootballManagerService");
    // שמות קבועים שחייבים להופיע בהודעת SOAP.
    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    // השם של השירות שלנו. זהה לשם שכתוב ב־IFootballManagerService.
    private static readonly XNamespace Service = "urn:footballmanager:services";
    // השם שמאפשר לכתוב שערך הוא ריק (nil).
    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

    /// <summary>שולחת כל פעולה לשרת לפי השם שלה, ומחזירה תשובה מהסוג T. &lt;T&gt; הוא טיפוס גנרי: פעולה אחת לכל סוגי התשובות.</summary>
    /// <param name="operation">שם הפעולה בחוזה ה־SOAP.</param>
    /// <param name="arguments">שמות פרמטרים וערכים לפי חוזה WCF.</param>
    /// <returns>ה־DTO שחזר מהשירות. דחיית HTTP מועברת למסך כ־WcfRequestException.</returns>
    public async Task<T> CallAsync<T>(string operation, params (string Name, object? Value)[] arguments)
    {
        // בונים את הודעת ה־XML: מעטפה, גוף, שם הפעולה והפרמטרים.
        var payload = new XElement(Soap + "Envelope",
            new XElement(Soap + "Body", new XElement(Service + operation, arguments.Select(WriteArgument))));
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        // SOAPAction אומר לשרת איזו פעולה מבקשים.
        request.Headers.TryAddWithoutValidation("SOAPAction", $"\"{Service}/IFootballManagerService/{operation}\"");
        request.Content = new StringContent(payload.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml");
        using var response = await http.SendAsync(request);
        // קוד שגיאה, למשל 401 או 403.
        if (!response.IsSuccessStatusCode)
        {
            throw new WcfRequestException(response.StatusCode);
        }

        // מוציאים את התוצאה מתוך ה־XML והופכים אותה לאובייקט.
        var envelope = XElement.Parse(await response.Content.ReadAsStringAsync());
        var result = envelope.Element(Soap + "Body")?.Element(Service + (operation + "Response"))
            ?.Element(Service + (operation + "Result"));
        if (result is null) throw new SerializationException("תשובת WCF לא כוללת תוצאה.");

        var serializer = new DataContractSerializer(typeof(T), operation + "Result", Service.NamespaceName);
        using var reader = result.CreateReader();
        return serializer.ReadObject(reader) is T value
            ? value
            : throw new SerializationException("סוג התשובה של WCF אינו תואם.");
    }

    /// <summary>הופכת פרמטר אחד ל־XML.</summary>
    /// <param name="argument">שם פרמטר WCF והערך שמקודד עבורו.</param>
    private static XElement WriteArgument((string Name, object? Value) argument)
    {
        var name = Service + argument.Name;
        return argument.Value switch
        {
            null => new XElement(name, new XAttribute(Xsi + "nil", true)),
            string or int or bool or DateTime => new XElement(name, argument.Value),
            _ => WriteDto(name, argument.Value)
        };
    }

    /// <summary>הופכת אובייקט שלם (DTO) ל־XML.</summary>
    /// <param name="value">הערך הראשוני לתצוגה.</param>
    private static XElement WriteDto(XName name, object value)
    {
        var serializer = new DataContractSerializer(value.GetType(), name.LocalName, name.NamespaceName);
        var document = new XDocument();
        using (var writer = document.CreateWriter()) serializer.WriteObject(writer, value);
        return document.Root!;
    }
}

/// <summary>שגיאה ששומרת את קוד ה־HTTP של השרת.</summary>
public sealed class WcfRequestException(HttpStatusCode status) : Exception
{
    // הקוד שחזר מהשרת.
    public HttpStatusCode Status { get; } = status;
}

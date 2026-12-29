// מטרה: שומר את קוד התשובה של השרת, למשל 401 (לא מחובר) או 403 (אין הרשאה).
// מי משתמש: WcfServiceClient, כדי להציג הודעה ברורה כשהשרת חוסם פעולה.
// פעולות: AddBindingParameters ו־ResponseHandler.SendAsync.
// תלויות: IEndpointBehavior ו־HttpMessageHandler.
// התיקייה: Services = הקוד שמדבר עם השרת.
// מושגים שחובה לדעת בקובץ הזה:
// - ממשק (interface) = רשימה של פעולות בלי הקוד שלהן. מחלקה שמממשת את הממשק חייבת לכתוב את כולן.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
// - HTTP = הדרך שבה לקוח שולח בקשה (request) והשרת מחזיר תשובה (response). GET קורא, POST שולח, PUT שומר, DELETE מוחק.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Net;
using System.Net.Http;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;

namespace FootballManager.WPF.Services;

// WCF זורק את אותה חריגה גם על 401 וגם על 403 (MessageSecurityException).
// לכן שומרים כאן את הקוד המקורי, כדי שהמסך יידע מה להסביר.
/// <summary>מממשת את הממשק IEndpointBehavior, וכך מתחברת לקריאת ה־WCF ורואה איזה קוד תשובה (status code) חזר.</summary>
internal sealed class ServiceHttpStatus : IEndpointBehavior
{
    // הקוד שחזר. סימן השאלה אומר שהערך יכול להיות ריק.
    public HttpStatusCode? Status { get; private set; }

    /// <summary>מוסיפה את ResponseHandler לדרך שבה הבקשה עוברת, כדי לקרוא את התשובה.</summary>
    public void AddBindingParameters(ServiceEndpoint endpoint, BindingParameterCollection parameters)
    {
        parameters.Add(new Func<HttpClientHandler, HttpMessageHandler>(
            transport => new ResponseHandler(transport, this)));
    }

    /// <summary>הממשק מחייב לכתוב את הפעולה הזאת. אין בה צורך כאן, ולכן היא ריקה.</summary>
    public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime runtime) { }
    /// <summary>גם היא חובה לפי הממשק, וגם היא ריקה.</summary>
    public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher dispatcher) { }
    /// <summary>גם היא חובה לפי הממשק, וגם היא ריקה.</summary>
    public void Validate(ServiceEndpoint endpoint) { }

    /// <summary>יורשת מ־DelegatingHandler. עומדת בדרך בין הלקוח לשרת ורואה כל תשובה שחוזרת.</summary>
    private sealed class ResponseHandler(HttpMessageHandler transport, ServiceHttpStatus result)
        : DelegatingHandler(transport)
    {
        /// <summary>דריסה (override): שולחת את הבקשה (request) לשרת, שומרת את קוד התשובה ומחזירה את התשובה (response) כמו שהיא.</summary>
        /// <param name="token">האסימון של המשתמש המחובר.</param>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var response = await base.SendAsync(request, token).ConfigureAwait(false);
            result.Status = response.StatusCode;
            return response;
        }
    }
}

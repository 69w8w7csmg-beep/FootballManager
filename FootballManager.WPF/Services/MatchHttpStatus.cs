// מטרה: שומר את קוד התשובה של השרת, למשל 401 או 403.
// מי משתמש: כרגע אף אחד. WcfServiceClient משתמש ב־ServiceHttpStatus, שעושה את אותו הדבר.
// פעולות: התקנת ResponseHandler וקריאת Status.
// תלויות: HttpMessageHandler ו־IEndpointBehavior.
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

// BasicHttpBinding converts both 401 and 403 into the same MessageSecurityException.
// Retain the actual HTTP status for this service call so the view can explain the denial.
/// <summary>מממשת את הממשק IEndpointBehavior, וכך מתחברת לקריאת ה־WCF ורואה איזה קוד תשובה (status code) חזר.</summary>
internal sealed class MatchHttpStatus : IEndpointBehavior
{
    // הקוד שחזר. סימן השאלה אומר שהערך יכול להיות ריק.
    public HttpStatusCode? Status { get; private set; }

    /// <summary>מוסיפה את ResponseHandler לדרך שבה הבקשה עוברת, כדי לקרוא את התשובה.</summary>
    public void AddBindingParameters(ServiceEndpoint endpoint, BindingParameterCollection parameters)
    {
        parameters.Add(new Func<HttpClientHandler, HttpMessageHandler>(
            transport => new ResponseHandler(transport, this)));
    }

    /// <summary>הממשק מחייב את הפעולה הזאת. אין בה צורך כאן, ולכן היא ריקה.</summary>
    public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime runtime) { }
    /// <summary>גם היא חובה לפי הממשק, וגם היא ריקה.</summary>
    /// <param name="dispatcher">השרת שאליו מוסיפים את הכתובות.</param>
    public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher dispatcher) { }
    /// <summary>גם היא חובה לפי הממשק, וגם היא ריקה.</summary>
    public void Validate(ServiceEndpoint endpoint) { }

    /// <summary>יורשת מ־DelegatingHandler. עומדת בדרך בין הלקוח לשרת ורואה כל תשובה שחוזרת.</summary>
    private sealed class ResponseHandler(HttpMessageHandler transport, MatchHttpStatus result)
        : DelegatingHandler(transport)
    {
        /// <summary>דריסה (override): שולחת את הבקשה (request) לשרת, שומרת את קוד התשובה ומחזירה את התשובה (response) כמו שהיא.</summary>
        /// <param name="request">הנתונים שנשלחו בבקשה.</param>
        /// <param name="token">מאפשר לעצור את הבקשה באמצע. זה לא האסימון של ההתחברות.</param>
        /// <returns>התשובה של השרת, בלי שינוי.</returns>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var response = await base.SendAsync(request, token).ConfigureAwait(false);
            result.Status = response.StatusCode;
            return response;
        }
    }
}

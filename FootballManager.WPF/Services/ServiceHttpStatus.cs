// מה הקובץ עושה: שומר את קוד התשובה של השרת, למשל 401 (לא מחובר) או 403 (אין הרשאה).
// התיקייה: Services = הקוד שמדבר עם השרת.
// מי משתמש בו: WcfServiceClient, כדי להציג הודעה ברורה כשהשרת חוסם פעולה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Net;
using System.Net.Http;
using System.ServiceModel.Channels;
using System.ServiceModel.Description;
using System.ServiceModel.Dispatcher;

namespace FootballManager.WPF.Services;

// BasicHttpBinding מציג גם 401 וגם 403 כ־MessageSecurityException.
// המחלקה שומרת את קוד HTTP המקורי כדי שהמסך יוכל להסביר את סיבת החסימה.
/// <summary>מתחבר לקריאת ה־WCF כדי לראות איזה קוד HTTP חזר מהשרת.</summary>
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

    /// <summary>הממשק מחייב את הפעולה הזאת. אין בה צורך כאן, ולכן היא ריקה.</summary>
    public void ApplyClientBehavior(ServiceEndpoint endpoint, ClientRuntime runtime) { }
    /// <summary>גם היא חובה לפי הממשק, וגם היא ריקה.</summary>
    public void ApplyDispatchBehavior(ServiceEndpoint endpoint, EndpointDispatcher dispatcher) { }
    /// <summary>גם היא חובה לפי הממשק, וגם היא ריקה.</summary>
    public void Validate(ServiceEndpoint endpoint) { }

    /// <summary>עומד בדרך בין הלקוח לשרת ורואה כל תשובה שחוזרת.</summary>
    private sealed class ResponseHandler(HttpMessageHandler transport, ServiceHttpStatus result)
        : DelegatingHandler(transport)
    {
        /// <summary>שולחת את הבקשה לשרת, שומרת את קוד התשובה ומחזירה את התשובה כמו שהיא.</summary>
        /// <param name="token">האסימון של המשתמש המחובר.</param>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var response = await base.SendAsync(request, token).ConfigureAwait(false);
            result.Status = response.StatusCode;
            return response;
        }
    }
}

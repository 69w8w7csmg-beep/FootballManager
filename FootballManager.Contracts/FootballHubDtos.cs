using System.Runtime.Serialization;

namespace FootballManager.Contracts;

/// <summary>בקשה לחוזה סביבת הכדורגל. הזהות נקבעת מהאסימון ולא משדות בתוך JSON.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class FootballHubRequestDto
{
    [DataMember(Order = 1)] public string Action { get; set; } = "catalog";
    [DataMember(Order = 2)] public string PayloadJson { get; set; } = "{}";
}

/// <summary>תשובה משותפת ל־SOAP ולמתאם האתר. המידע הציבורי של הספק נשמר כ־JSON בלי להמציא מדדים.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class FootballHubResponseDto
{
    [DataMember(Order = 1)] public int Status { get; set; } = 200;
    [DataMember(Order = 2)] public string Message { get; set; } = "";
    [DataMember(Order = 3)] public string DataJson { get; set; } = "{}";
    [DataMember(Order = 4)] public string SessionToken { get; set; } = "";
}

// מטרה: הבקשה והתשובה של מסך הכדורגל האמיתי.
// מי משתמש: FootballWorkspaceWindow, האתר והאפליקציה, ו־FootballManagerService.FootballHub.cs בשרת.
// פעולות: FootballHubRequestDto ו־FootballHubResponseDto.
// תלויות: DataContract של WCF.
// התיקייה: FootballManager.Contracts = מבני הנתונים שעוברים בין הלקוח לשרת (DTO).
// מושגים שחובה לדעת בקובץ הזה:
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - DataContract ו־DataMember = מסמנים איזו מחלקה ואילו מאפיינים מותר לשלוח ברשת. Order קובע את הסדר בהודעה.
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Runtime.Serialization;

namespace FootballManager.Contracts;

/// <summary>הבקשה: מה לעשות ועם אילו נתונים.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class FootballHubRequestDto
{
    /// <summary>שם הפעולה, למשל login, teams או scout.</summary>
    [DataMember(Order = 1)] public string Action { get; set; } = "catalog";
    /// <summary>הנתונים של הפעולה, כטקסט JSON.</summary>
    [DataMember(Order = 2)] public string PayloadJson { get; set; } = "{}";
}

/// <summary>התשובה של השרת.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class FootballHubResponseDto
{
    /// <summary>קוד התשובה: 200 = הצליח, 401 = לא מחובר, 403 = אין הרשאה.</summary>
    [DataMember(Order = 1)] public int Status { get; set; } = 200;
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = "";
    /// <summary>הנתונים שחזרו, כטקסט JSON.</summary>
    [DataMember(Order = 3)] public string DataJson { get; set; } = "{}";
    /// <summary>האסימון אחרי התחברות. נשאר אצל מי שמארח את הדף, ולא עובר ל־JavaScript.</summary>
    [DataMember(Order = 4)] public string SessionToken { get; set; } = "";
}

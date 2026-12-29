// מטרה: מבני הנתונים של ההעברות והסטטיסטיקות.
// מי משתמש: Cycle4Window בלקוח ו־FootballManagerService.CycleFour.cs בשרת.
// פעולות: TransferDto, PlayerStatisticDto ותשובות הרשימות.
// תלויות: DataContract של WCF.
// התיקייה: FootballManager.Contracts = מבני הנתונים שעוברים בין הלקוח לשרת (DTO).
// מושגים שחובה לדעת בקובץ הזה:
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - DataContract ו־DataMember = מסמנים איזו מחלקה ואילו מאפיינים מותר לשלוח ברשת. Order קובע את הסדר בהודעה.
// - תכונה ומאפיין (field, property) = תכונה היא משתנה של המחלקה, בדרך כלל פרטי. מאפיין
//     הוא דרך מסודרת לקרוא ערך (get) ולשנות אותו (set).
// - מפתח זר (Foreign Key) = עמודה שמצביעה על רשומה בטבלה אחרת. המסד לא מרשה להצביע על רשומה שלא קיימת.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Runtime.Serialization;

namespace FootballManager.Contracts;

/// <summary>העברה אחת של שחקן מקבוצה לקבוצה.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class TransferDto
{
    /// <summary>מספר ההעברה. 0 = העברה חדשה שעוד לא נשמרה.</summary>
    [DataMember(Order = 1)] public int TransferId { get; set; }
    /// <summary>מספר השחקן.</summary>
    [DataMember(Order = 2)] public int PlayerId { get; set; }
    /// <summary>הקבוצה שממנה עבר.</summary>
    [DataMember(Order = 3)] public int FromTeamId { get; set; }
    /// <summary>הקבוצה שאליה עבר.</summary>
    [DataMember(Order = 4)] public int ToTeamId { get; set; }
    /// <summary>תאריך ההעברה.</summary>
    [DataMember(Order = 5)] public DateTime TransferDate { get; set; }
    /// <summary>המחיר. decimal מתאים לכסף כי הוא מדויק.</summary>
    [DataMember(Order = 6)] public decimal Price { get; set; }
    /// <summary>שם השחקן, להצגה בטבלה.</summary>
    [DataMember(Order = 7)] public string PlayerName { get; set; } = string.Empty;
    /// <summary>שם הקבוצה הקודמת, להצגה בטבלה.</summary>
    [DataMember(Order = 8)] public string FromTeamName { get; set; } = string.Empty;
    /// <summary>שם הקבוצה החדשה, להצגה בטבלה.</summary>
    [DataMember(Order = 9)] public string ToTeamName { get; set; } = string.Empty;
}

/// <summary>תשובת השרת עם רשימת ההעברות.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class TransfersResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>ההעברות עצמן.</summary>
    [DataMember(Order = 3)] public List<TransferDto> Transfers { get; set; } = [];
}

/// <summary>מה שחקן אחד עשה במשחק אחד.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class PlayerStatisticDto
{
    /// <summary>מספר הסטטיסטיקה. 0 = חדשה.</summary>
    [DataMember(Order = 1)] public int StatisticId { get; set; }
    /// <summary>מספר השחקן.</summary>
    [DataMember(Order = 2)] public int PlayerId { get; set; }
    /// <summary>מספר המשחק.</summary>
    [DataMember(Order = 3)] public int MatchId { get; set; }
    /// <summary>כמה שערים הבקיע.</summary>
    [DataMember(Order = 4)] public int Goals { get; set; }
    /// <summary>כמה בישולים.</summary>
    [DataMember(Order = 5)] public int Assists { get; set; }
    /// <summary>כמה דקות שיחק.</summary>
    [DataMember(Order = 6)] public int MinutesPlayed { get; set; }
    /// <summary>הציון במשחק, מ־0 עד 100.</summary>
    [DataMember(Order = 7)] public float Rating { get; set; }
    /// <summary>שם השחקן, להצגה בטבלה.</summary>
    [DataMember(Order = 8)] public string PlayerName { get; set; } = string.Empty;
    /// <summary>תיאור המשחק, להצגה בטבלה.</summary>
    [DataMember(Order = 9)] public string MatchLabel { get; set; } = string.Empty;
}

/// <summary>תשובת השרת עם רשימת הסטטיסטיקות.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class PlayerStatisticsResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>הסטטיסטיקות עצמן.</summary>
    [DataMember(Order = 3)] public List<PlayerStatisticDto> Statistics { get; set; } = [];
}

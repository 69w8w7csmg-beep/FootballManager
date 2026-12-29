// מטרה: מה שנשלח לצ׳אט ה־AI ומה שחוזר ממנו.
// מי משתמש: AiChatWindow בלקוח ו־FootballManagerService.AiChat.cs בשרת.
// פעולות: AiChatRequestDto ו־AiChatResponseDto.
// תלויות: DataContract של WCF.
// התיקייה: FootballManager.Contracts = מבני הנתונים שעוברים בין הלקוח לשרת (DTO).
// מושגים שחובה לדעת בקובץ הזה:
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - DataContract ו־DataMember = מסמנים איזו מחלקה ואילו מאפיינים מותר לשלוח ברשת. Order קובע את הסדר בהודעה.
// - תכונה ומאפיין (field, property) = תכונה היא משתנה של המחלקה, בדרך כלל פרטי. מאפיין
//     הוא דרך מסודרת לקרוא ערך (get) ולשנות אותו (set).
// - סריאליזציה (serialization) = הופכים עצם לטקסט (JSON או XML) כדי לשלוח או לשמור אותו, ובחזרה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Runtime.Serialization;

namespace FootballManager.Contracts;

/// <summary>הבקשה: השאלה של השחקן.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class AiChatRequestDto
{
    /// <summary>האסימון של המשתמש המחובר.</summary>
    [DataMember(Order = 1)] public string SessionToken { get; set; } = string.Empty;
    /// <summary>השאלה שהמשתמש כתב.</summary>
    [DataMember(Order = 2)] public string Question { get; set; } = string.Empty;
    /// <summary>true = להתחיל שיחה חדשה ולשכוח את הקודמת.</summary>
    [DataMember(Order = 3)] public bool ResetHistory { get; set; }
}

/// <summary>התשובה של השרת.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class AiChatResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>התשובה של ה־AI.</summary>
    [DataMember(Order = 3)] public string Answer { get; set; } = string.Empty;
    /// <summary>מספר השחקן שנוסף למועדפים. 0 = לא נוסף אף אחד.</summary>
    [DataMember(Order = 4)] public int AddedFavoritePlayerId { get; set; }
}

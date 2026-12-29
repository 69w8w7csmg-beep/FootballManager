// מטרה: מבני הנתונים של משחקים ותוצאות.
// מי משתמש: MatchesWindow בלקוח ו־FootballManagerService.Matches.cs בשרת.
// פעולות: MatchDto ו־MatchesResponseDto.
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

/// <summary>משחק אחד.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class MatchDto
{
    /// <summary>מספר המשחק. 0 = משחק חדש.</summary>
    [DataMember(Order = 1)] public int MatchId { get; set; }
    /// <summary>מספר קבוצת הבית.</summary>
    [DataMember(Order = 2)] public int HomeTeamId { get; set; }
    /// <summary>מספר קבוצת החוץ.</summary>
    [DataMember(Order = 3)] public int AwayTeamId { get; set; }
    /// <summary>תאריך המשחק.</summary>
    [DataMember(Order = 4)] public DateTime MatchDate { get; set; }
    /// <summary>השערים של קבוצת הבית.</summary>
    [DataMember(Order = 5)] public int HomeScore { get; set; }
    /// <summary>השערים של קבוצת החוץ.</summary>
    [DataMember(Order = 6)] public int AwayScore { get; set; }
    /// <summary>שם קבוצת הבית, להצגה.</summary>
    [DataMember(Order = 7)] public string HomeTeamName { get; set; } = string.Empty;
    /// <summary>שם קבוצת החוץ, להצגה.</summary>
    [DataMember(Order = 8)] public string AwayTeamName { get; set; } = string.Empty;
}

/// <summary>תשובת השרת עם רשימת המשחקים.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class MatchesResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>המשחקים עצמם.</summary>
    [DataMember(Order = 3)] public List<MatchDto> Matches { get; set; } = [];
}

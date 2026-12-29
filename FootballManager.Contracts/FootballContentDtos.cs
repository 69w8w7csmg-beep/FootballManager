// מטרה: מבני הנתונים של שחקנים, קבוצות וניתוח AI.
// מי משתמש: כל הלקוחות והשרת.
// פעולות: PlayerDto, TeamDto ותשובות השחקנים, הקבוצות והסקאוט.
// תלויות: DataContract של WCF.
// התיקייה: FootballManager.Contracts = מבני הנתונים שעוברים בין הלקוח לשרת (DTO).
// מושגים שחובה לדעת בקובץ הזה:
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - DataContract ו־DataMember = מסמנים איזו מחלקה ואילו מאפיינים מותר לשלוח ברשת. Order קובע את הסדר בהודעה.
// - תכונה ומאפיין (field, property) = תכונה היא משתנה של המחלקה, בדרך כלל פרטי. מאפיין
//     הוא דרך מסודרת לקרוא ערך (get) ולשנות אותו (set).
// - סריאליזציה (serialization) = הופכים עצם לטקסט (JSON או XML) כדי לשלוח או לשמור אותו, ובחזרה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Runtime.Serialization;

namespace FootballManager.Contracts;

/// <summary>שחקן אחד.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class PlayerDto
{
    /// <summary>מספר השחקן. 0 = שחקן חדש שעוד לא נשמר.</summary>
    [DataMember(Order = 1)] public int PlayerId { get; set; }
    /// <summary>שם פרטי.</summary>
    [DataMember(Order = 2)] public string FirstName { get; set; } = string.Empty;
    /// <summary>שם משפחה.</summary>
    [DataMember(Order = 3)] public string LastName { get; set; } = string.Empty;
    /// <summary>גיל.</summary>
    [DataMember(Order = 4)] public int Age { get; set; }
    /// <summary>העמדה, למשל Goalkeeper (שוער) או Forward (חלוץ).</summary>
    [DataMember(Order = 5)] public string Position { get; set; } = string.Empty;
    /// <summary>דירוג כללי, 0 עד 100.</summary>
    [DataMember(Order = 6)] public int Rating { get; set; }
    /// <summary>מהירות, 0 עד 100.</summary>
    [DataMember(Order = 7)] public int Speed { get; set; }
    /// <summary>בעיטה, 0 עד 100.</summary>
    [DataMember(Order = 8)] public int Shooting { get; set; }
    /// <summary>מסירה, 0 עד 100.</summary>
    [DataMember(Order = 9)] public int Passing { get; set; }
    /// <summary>הגנה, 0 עד 100.</summary>
    [DataMember(Order = 10)] public int Defense { get; set; }

    /// <summary>איך השחקן נראה כטקסט ברשימה. override = במקום הטקסט הרגיל של C#.</summary>
    public override string ToString() =>
        $"{FirstName} {LastName} · {Position} · דירוג {Rating} · גיל {Age}";
}

/// <summary>קבוצה אחת.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class TeamDto
{
    /// <summary>מספר הקבוצה. 0 = קבוצה חדשה.</summary>
    [DataMember(Order = 1)] public int TeamId { get; set; }
    /// <summary>שם הקבוצה.</summary>
    [DataMember(Order = 2)] public string Name { get; set; } = string.Empty;
    /// <summary>המדינה.</summary>
    [DataMember(Order = 3)] public string Country { get; set; } = string.Empty;
    /// <summary>הליגה.</summary>
    [DataMember(Order = 4)] public string League { get; set; } = string.Empty;
    /// <summary>התקציב.</summary>
    [DataMember(Order = 5)] public decimal Budget { get; set; }

    /// <summary>דריסה (override): איך הקבוצה נראית כטקסט ברשימה.</summary>
    public override string ToString() => $"{Name} · {Country} · {League}";
}

/// <summary>תשובת השרת עם רשימת שחקנים.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class PlayersResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>השחקנים עצמם.</summary>
    [DataMember(Order = 3)] public List<PlayerDto> Players { get; set; } = [];
}

/// <summary>תשובת השרת עם ניתוח AI של שחקן.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class PlayerAnalysisResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>שם השחקן שנותח.</summary>
    [DataMember(Order = 3)] public string PlayerName { get; set; } = string.Empty;
    /// <summary>הטקסט של הניתוח.</summary>
    [DataMember(Order = 4)] public string Analysis { get; set; } = string.Empty;
}

/// <summary>תשובת השרת עם רשימת קבוצות.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class TeamsResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)] public bool Succeeded { get; set; }
    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)] public string Message { get; set; } = string.Empty;
    /// <summary>הקבוצות עצמן.</summary>
    [DataMember(Order = 3)] public List<TeamDto> Teams { get; set; } = [];
}

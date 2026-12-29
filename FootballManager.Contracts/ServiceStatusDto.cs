// מטרה: מבני הנתונים של מצב השרת, הרשמה, התחברות וניהול חשבונות.
// מי משתמש: כל הלקוחות והשרת.
// פעולות: LoginRequestDto, LoginResponseDto, ManagedUserDto ותשובת פעולה.
// תלויות: DataContract של WCF.
// התיקייה: FootballManager.Contracts = מבני הנתונים שעוברים בין הלקוח לשרת (DTO).
// מושגים שחובה לדעת בקובץ הזה:
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - DataContract ו־DataMember = מסמנים איזו מחלקה ואילו מאפיינים מותר לשלוח ברשת. Order קובע את הסדר בהודעה.
// - תכונה ומאפיין (field, property) = תכונה היא משתנה של המחלקה, בדרך כלל פרטי. מאפיין
//     הוא דרך מסודרת לקרוא ערך (get) ולשנות אותו (set).
// - Hash ו־Salt = Hash הוא חישוב לכיוון אחד: אי אפשר להחזיר ממנו את הסיסמה. Salt הוא
//     תוספת אקראית, ולכן גם שתי סיסמאות זהות נשמרות אחרת.
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Runtime.Serialization;

namespace FootballManager.Contracts;

/// <summary>האם השרת והמסד מוכנים.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class ServiceStatusDto
{
    /// <summary>שם השרת.</summary>
    [DataMember(Order = 1)]
    public string ApplicationName { get; set; } = string.Empty;

    /// <summary>true אם מסד הנתונים מוכן.</summary>
    [DataMember(Order = 2)]
    public bool DatabaseReady { get; set; }

    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 3)]
    public string Message { get; set; } = string.Empty;
}

/// <summary>מה שנשלח בהרשמה.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class RegisterRequestDto
{
    /// <summary>שם המשתמש שנבחר.</summary>
    [DataMember(Order = 1)]
    public string Username { get; set; } = string.Empty;

    /// <summary>הסיסמה. נשלחת לשרת, ושם נשמר רק ה־Hash שלה.</summary>
    [DataMember(Order = 2)]
    public string Password { get; set; } = string.Empty;

    /// <summary>התפקיד המבוקש. אם לא שלחו תפקיד, הוא Player.</summary>
    [DataMember(Order = 3)]
    public string Role { get; set; } = "Player";
}

/// <summary>מה שהאדמין שולח כדי ליצור חשבון.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class CreateManagedUserRequestDto
{
    /// <summary>שם המשתמש החדש.</summary>
    [DataMember(Order = 1)]
    public string Username { get; set; } = string.Empty;

    /// <summary>הסיסמה הראשונה של החשבון.</summary>
    [DataMember(Order = 2)]
    public string Password { get; set; } = string.Empty;

    /// <summary>התפקיד שהאדמין בחר.</summary>
    [DataMember(Order = 3)]
    public string Role { get; set; } = "Player";
}

/// <summary>תשובה פשוטה: הצליח או לא, והודעה. משמשת ברוב פעולות השמירה והמחיקה.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class OperationResultDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)]
    public bool Succeeded { get; set; }

    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)]
    public string Message { get; set; } = string.Empty;
}

/// <summary>מה שנשלח בהתחברות.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class LoginRequestDto
{
    /// <summary>שם המשתמש.</summary>
    [DataMember(Order = 1)]
    public string Username { get; set; } = string.Empty;

    /// <summary>הסיסמה שהוקלדה.</summary>
    [DataMember(Order = 2)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>מה שהשרת מחזיר אחרי התחברות.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class LoginResponseDto
{
    /// <summary>האם ההתחברות הצליחה.</summary>
    [DataMember(Order = 1)]
    public bool Succeeded { get; set; }

    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)]
    public string Message { get; set; } = string.Empty;

    /// <summary>האסימון. הלקוח שולח אותו בכל בקשה אחרי ההתחברות.</summary>
    [DataMember(Order = 3)]
    public string SessionToken { get; set; } = string.Empty;

    /// <summary>שם המשתמש המחובר.</summary>
    [DataMember(Order = 4)]
    public string Username { get; set; } = string.Empty;

    /// <summary>התפקיד. לפיו הלקוח מחליט אילו כפתורים להציג.</summary>
    [DataMember(Order = 5)]
    public string Role { get; set; } = string.Empty;
}

/// <summary>חשבון אחד במסך האדמין. אין כאן סיסמה או Hash.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class ManagedUserDto
{
    /// <summary>מספר המשתמש.</summary>
    [DataMember(Order = 1)]
    public int UserId { get; set; }

    /// <summary>שם המשתמש.</summary>
    [DataMember(Order = 2)]
    public string Username { get; set; } = string.Empty;

    /// <summary>התפקיד.</summary>
    [DataMember(Order = 3)]
    public string Role { get; set; } = string.Empty;

    /// <summary>true אם החשבון חסום.</summary>
    [DataMember(Order = 4)]
    public bool IsBlocked { get; set; }

    /// <summary>דריסה (override): איך החשבון נראה כטקסט ברשימה.</summary>
    public override string ToString()
    {
        return $"{Username} | {Role} | {(IsBlocked ? "חסום" : "פעיל")}";
    }
}

/// <summary>תשובת השרת עם רשימת החשבונות.</summary>
[DataContract(Namespace = "urn:footballmanager:contracts")]
public sealed class ManagedUsersResponseDto
{
    /// <summary>האם הפעולה הצליחה.</summary>
    [DataMember(Order = 1)]
    public bool Succeeded { get; set; }

    /// <summary>הודעה להצגה במסך.</summary>
    [DataMember(Order = 2)]
    public string Message { get; set; } = string.Empty;

    /// <summary>החשבונות עצמם.</summary>
    [DataMember(Order = 3)]
    public List<ManagedUserDto> Users { get; set; } = [];
}

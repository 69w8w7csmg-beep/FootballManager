// מטרה: החוקים של שם משתמש וסיסמה.
// מי משתמש: ההרשמה, יצירת חשבון על ידי האדמין ויצירת האדמין הראשון. אותם חוקים בכל מקום.
// פעולות: ValidateUsername ו־ValidatePassword.
// תלויות: כללי אורך ותווים של החשבון.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// - פעולה סטטית (static) = שייכת למחלקה עצמה. משתמשים בה בלי ליצור עצם.
// - null = אין ערך. סימן שאלה אחרי הטיפוס, למשל int?, אומר שמותר שהערך יהיה ריק.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
namespace FootballManager.WCF.Services;

/// <summary>בדיקת התקינות (validation) של חשבונות, במקום אחד. static אומר שלא צריך ליצור עצם כדי להשתמש במחלקה.</summary>
public static class AccountRules
{
    /// <summary>בודקת שם משתמש: 3 עד 30 תווים, רק אותיות באנגלית, ספרות וקו תחתון. מחזירה הודעת שגיאה, או null אם השם תקין.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <returns>הודעת שגיאה, או null אם הכול תקין.</returns>
    public static string? ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return "יש להזין שם משתמש.";
        }

        if (username.Length < 3 || username.Length > 30)
        {
            return "שם המשתמש צריך להכיל 3 עד 30 תווים.";
        }

        if (username.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_'))
        {
            return "אפשר להשתמש רק באותיות באנגלית, ספרות וקו תחתון.";
        }

        return null;
    }

    /// <summary>בודקת סיסמה: 8 עד 128 תווים. מחזירה הודעת שגיאה, או null אם הסיסמה תקינה.</summary>
    /// <param name="password">הסיסמה שהוקלדה, לפני שהפכו אותה ל־Hash.</param>
    /// <returns>הודעת שגיאה, או null אם הכול תקין.</returns>
    public static string? ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "יש להזין סיסמה.";
        }

        if (password.Length < 8 || password.Length > 128)
        {
            return "הסיסמה צריכה להכיל 8 עד 128 תווים.";
        }

        return null;
    }
}

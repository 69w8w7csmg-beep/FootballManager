// מה הקובץ עושה: החוקים של שם משתמש וסיסמה.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מי משתמש בו: ההרשמה, יצירת חשבון על ידי האדמין ויצירת האדמין הראשון. אותם חוקים בכל מקום.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
namespace FootballManager.WCF.Services;

/// <summary>החוקים במקום אחד. static אומר שלא צריך ליצור אובייקט כדי להשתמש במחלקה.</summary>
public static class AccountRules
{
    /// <summary>בודקת שם משתמש: 3 עד 30 תווים, רק אותיות באנגלית, ספרות וקו תחתון. מחזירה הודעת שגיאה, או null אם השם תקין.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <returns>הודעת שגיאה אם הבדיקה נכשלה, או null אם הנתונים תקינים.</returns>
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
    /// <returns>הודעת שגיאה אם הבדיקה נכשלה, או null אם הנתונים תקינים.</returns>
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

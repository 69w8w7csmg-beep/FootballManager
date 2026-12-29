// מה הקובץ עושה: בודק את טפסי ההתחברות וההרשמה עוד לפני ששולחים לשרת.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מי משתמש בו: MainWindow. השרת בודק שוב את אותם הכללים ב־AccountRules.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
namespace FootballManager.WPF.ViewModels;

/// <summary>כללי הטפסים: אורך שם משתמש, אורך סיסמה ואישור סיסמה.</summary>
public sealed class AuthenticationViewModel
{
    // „Touched” אומר שהמשתמש כבר הקליד בשדה. לפני זה לא מציגים שגיאה אדומה.
    public bool LoginUsernameTouched { get; set; }
    // המשתמש כבר הקליד סיסמה בכניסה.
    public bool LoginPasswordTouched { get; set; }
    // המשתמש כבר הקליד שם בהרשמה.
    public bool RegisterUsernameTouched { get; set; }
    // המשתמש כבר הקליד סיסמה בהרשמה.
    public bool RegisterPasswordTouched { get; set; }
    // המשתמש כבר הקליד אישור סיסמה.
    public bool RegisterConfirmationTouched { get; set; }

    /// <summary>בודקת את טופס הכניסה. מחזירה הודעת שגיאה ואומרת אם מותר ללחוץ על „התחבר”.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="password">הסיסמה שהוקלדה.</param>
    public LoginValidation EvaluateLogin(string? username, string? password)
    {
        var usernameError = ValidateUsername(username);
        var passwordError = ValidatePassword(password);
        var message = LoginUsernameTouched && usernameError is not null
            ? usernameError
            : LoginPasswordTouched && passwordError is not null
                ? passwordError
                : string.Empty;

        return new LoginValidation(message, usernameError is null && passwordError is null);
    }

    /// <summary>בודקת את טופס ההרשמה. מחזירה הודעה לכל שדה ואומרת אם מותר ללחוץ על „יצירת חשבון”.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="password">הסיסמה שהוקלדה.</param>
    public RegistrationValidation EvaluateRegistration(
        string? username, string? password, string? confirmation)
    {
        var usernameError = ValidateUsername(username);
        var passwordError = ValidatePassword(password);
        var confirmationError = string.IsNullOrEmpty(confirmation)
            ? "יש להזין שוב את הסיסמה לאישור."
            : password != confirmation
                ? "הסיסמאות אינן תואמות."
                : null;
        var canSubmit = usernameError is null && passwordError is null && confirmationError is null;
        var hasStartedTyping = RegisterUsernameTouched || RegisterPasswordTouched || RegisterConfirmationTouched;
        var message = !hasStartedTyping
            ? string.Empty
            : canSubmit
                ? "הפרטים תקינים ואפשר להמשיך."
                : "ההערות יופיעו ליד השדות בזמן ההקלדה.";

        return new RegistrationValidation(
            RegisterUsernameTouched ? usernameError : null,
            RegisterPasswordTouched ? passwordError : null,
            RegisterConfirmationTouched ? confirmationError : null,
            message,
            canSubmit);
    }

    /// <summary>כללי שם המשתמש: 3 עד 30 תווים, רק אותיות באנגלית, ספרות וקו תחתון.
    /// מחזירה הודעת שגיאה, או null אם השם תקין.</summary>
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

        return username.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_')
            ? "אפשר להשתמש רק באותיות באנגלית, ספרות וקו תחתון."
            : null;
    }

    /// <summary>כללי הסיסמה: 8 עד 128 תווים. מחזירה הודעת שגיאה, או null אם היא תקינה.</summary>
    /// <param name="password">הסיסמה שהוקלדה.</param>
    /// <returns>הודעת שגיאה אם הבדיקה נכשלה, או null אם הנתונים תקינים.</returns>
    public static string? ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return "יש להזין סיסמה.";
        }

        return password.Length < 8 || password.Length > 128
            ? "הסיסמה צריכה להכיל 8 עד 128 תווים."
            : null;
    }
}

/// <summary>תוצאת הבדיקה של טופס הכניסה: הודעה והאם אפשר לשלוח.</summary>
public readonly record struct LoginValidation(string Message, bool CanSubmit);

/// <summary>תוצאת הבדיקה של טופס ההרשמה: הודעה לכל שדה והאם אפשר לשלוח.</summary>
public readonly record struct RegistrationValidation(
    string? UsernameHint, string? PasswordHint, string? ConfirmationHint,
    string Message, bool CanSubmit);

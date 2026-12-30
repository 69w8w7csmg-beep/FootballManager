// מטרה: המחלקה הראשית של השרת: כאן הקוד של הפעולות שהלקוח מבקש.
// מי משתמש: CoreWCF בשביל WPF והטלפון, ו־FootballManagerWebApi בשביל האתר.
// פעולות: Login, Register, GetManagedUsers, GetPlayers ופעולות המועדפים והסגלים.
// תלויות: AccessUserRepository, AccessFootballRepository, LoginSessionStore ו־PasswordHasher.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// זה החלק הראשון: הרשמה, התחברות, ניהול חשבונות, שחקנים, קבוצות, סגלים ומועדפים.
// המחלקה מחולקת לכמה קבצים (partial): Matches, CycleFour, AiChat, AiScout, FootballHub.
// כל פעולה מוגנת עובדת באותו סדר: בודקים הרשאה, בודקים את הנתונים, ורק אז פונים למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - ארכיטקטורת שכבות (layers) = כל שכבה עושה דבר אחד: תצוגה, לוגיקה (Services) וגישה לנתונים (Data).
// - ממשק (interface) = רשימה של פעולות בלי הקוד שלהן. מחלקה שמממשת את הממשק חייבת לכתוב את כולן.
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - הזרקת תלויות (Dependency Injection) = המחלקה לא יוצרת בעצמה את מה שהיא צריכה, אלא מקבלת אותו בפעולה הבונה.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// - Hash ו־Salt = Hash הוא חישוב לכיוון אחד: אי אפשר להחזיר ממנו את הסיסמה. Salt הוא
//     תוספת אקראית, ולכן גם שתי סיסמאות זהות נשמרות אחרת.
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using CoreWCF;
using CoreWCF.Channels;
using System.Net;
using Microsoft.AspNetCore.Identity;
using FootballManager.Contracts;
using FootballManager.WCF.Contracts;
using FootballManager.WCF.Data;

namespace FootballManager.WCF.Services;

/// <summary>מחלקה חלקית (partial): השרת עצמו: שכבת הלוגיקה. מממשת את החוזה
/// IFootballManagerService. PerCall אומר שלכל קריאה נוצר עצם חדש.</summary>
[ServiceBehavior(InstanceContextMode = InstanceContextMode.PerCall)]
public sealed partial class FootballManagerService : IFootballManagerService
{
    // מסד הנתונים.
    private readonly AccessDatabase _database;
    // הפעולות על טבלת המשתמשים.
    private readonly AccessUserRepository _users;
    // הפעולות על שחקנים, קבוצות, סגלים ומועדפים.
    private readonly AccessFootballRepository _football;
    // הפעולות על משחקים.
    private readonly AccessMatchRepository _matches;
    // הפעולות על העברות.
    private readonly AccessTransferRepository _transfers;
    // הפעולות על סטטיסטיקות.
    private readonly AccessPlayerStatisticRepository _statistics;
    // יוצר Hash מסיסמה ובודק סיסמה מול Hash.
    private readonly PasswordHasher<UserRecord> _passwordHasher;
    // מי מחובר עכשיו.
    private readonly LoginSessionStore _sessions;
    // קוד התשובה שיוחזר ללקוח: 200 = הצליח, 401 = לא מחובר, 403 = אין הרשאה.
    internal HttpStatusCode ResponseStatus { get; private set; } = HttpStatusCode.OK;

    /// <summary>פעולה בונה (constructor): מקבלת את כל המחלקות שהיא צריכה (הזרקת תלויות). השרת מעביר אותן לבד, לפי הרישום ב־Program.cs.</summary>
    public FootballManagerService(
        AccessDatabase database,
        AccessUserRepository users,
        AccessFootballRepository football,
        AccessMatchRepository matches,
        AccessTransferRepository transfers,
        AccessPlayerStatisticRepository statistics,
        PasswordHasher<UserRecord> passwordHasher,
        LoginSessionStore sessions,
        PlayerAnalysisProvider playerAnalysis,
        GeminiChatProvider geminiChat,
        AiChatHistoryStore chatHistory, FootballFeed feed, FootballProfiles profiles, LineupPlans plans, IConfiguration configuration)
    {
        _database = database;
        _users = users;
        _football = football;
        _matches = matches;
        _transfers = transfers;
        _statistics = statistics;
        _passwordHasher = passwordHasher;
        _sessions = sessions;
        _playerAnalysis = playerAnalysis;
        _geminiChat = geminiChat;
        _chatHistory = chatHistory;
        _feed = feed; _profiles = profiles; _plans = plans; _configuration = configuration;
    }

    /// <summary>אומרת אם השרת והמסד מוכנים.</summary>
    /// <returns>שם השרת, האם המסד מוכן והודעה.</returns>
    public ServiceStatusDto GetServiceStatus()
    {
        return new ServiceStatusDto
        {
            ApplicationName = "FootballManager WCF",
            DatabaseReady = _database.IsReady,
            Message = _database.IsReady
                ? "שירות WCF ומסד Access מוכנים."
                : "מסד Access עדיין לא מוכן."
        };
    }

    /// <summary>הרשמה.
    /// 1. בדיקת תקינות (validation) של השם והסיסמה. 2. כל מי שנרשם הוא Player. רק אדמין יכול לשנות תפקיד.
    /// 3. הסיסמה הופכת ל־Hash. 4. נוספת רשומה לטבלת Users (INSERT).</summary>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto Register(RegisterRequestDto request)
    {
        // גם אם הלקוח בדק את הטופס, השרת בודק שוב. אפשר לעקוף בדיקה שנעשית רק בלקוח.
        var username = request?.Username?.Trim() ?? string.Empty;
        var usernameError = AccountRules.ValidateUsername(username);
        if (usernameError is not null)
        {
            return Failure(usernameError);
        }

        var passwordError = AccountRules.ValidatePassword(request?.Password);
        if (passwordError is not null)
        {
            return Failure(passwordError);
        }

        // התפקיד נקבע כאן בשרת ולא מגיע מהלקוח. לכן אי אפשר להירשם כמאמן או כאדמין.
        var account = new UserRecord { Username = username, Role = "Player" };
        var passwordHash = _passwordHasher.HashPassword(account, request!.Password);
        try
        {
            return _users.TryCreatePublicAccount(username, passwordHash)
                ? Success("החשבון נוצר. אפשר להתחבר.")
                : Failure("שם המשתמש כבר קיים.");
        }
        catch
        {
            return Failure("לא ניתן ליצור את החשבון כרגע. בדוק את מסד הנתונים ונסה שוב.");
        }
    }

    /// <summary>התחברות, כלומר אימות (authentication).
    /// 1. מחפשת את המשתמש במסד. 2. בודקת את הסיסמה מול ה־Hash. 3. בודקת שהחשבון לא חסום.
    /// 4. יוצרת אסימון (token) ומחזירה אותו עם התפקיד.</summary>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>אם הצליח: אסימון, שם ותפקיד. אם לא: הודעת שגיאה.</returns>
    public LoginResponseDto Login(LoginRequestDto request)
    {
        var username = request?.Username?.Trim() ?? string.Empty;
        // אותה הודעה לשם שגוי ולסיסמה שגויה, כדי לא לגלות אילו שמות קיימים במערכת.
        var invalid = new LoginResponseDto { Succeeded = false, Message = "שם המשתמש או הסיסמה שגויים." };

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(request?.Password))
        {
            return invalid;
        }

        // מכאן האימות (authentication): בודקים שהמשתמש קיים ושהסיסמה נכונה.
        var user = _users.FindByUsername(username);
        if (user is null ||
            // לא מפענחים את ה־Hash. בודקים אם הסיסמה שהוקלדה מתאימה לו.
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request!.Password) ==
            PasswordVerificationResult.Failed)
        {
            return invalid;
        }

        // חשבון חסום לא נכנס, גם עם סיסמה נכונה.
        if (user.IsBlocked)
        {
            return new LoginResponseDto { Succeeded = false, Message = "החשבון חסום. פנה למנהל המערכת." };
        }

        // האימות הצליח. מחזירים אסימון (token), שם ותפקיד.
        return new LoginResponseDto
        {
            Succeeded = true,
            Message = "התחברת בהצלחה.",
            // מכאן הלקוח שולח את האסימון בכל בקשה, ולא את הסיסמה.
            SessionToken = _sessions.Create(user.UserId),
            Username = user.Username,
            Role = user.Role
        };
    }

    /// <summary>האתר שואל מי מחובר, למשל אחרי רענון של הדף.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    public LoginResponseDto GetCurrentSession(string sessionToken)
    {
        if (!TryGetAuthenticatedUser(sessionToken, out var user))
        {
            SetAccessDenial(HttpStatusCode.Unauthorized);
            return new LoginResponseDto { Message = "פג תוקף החיבור. יש להתחבר מחדש." };
        }

        return new LoginResponseDto
        {
            Succeeded = true,
            Username = user.Username,
            Role = user.Role,
            Message = "החיבור פעיל."
        };
    }

    /// <summary>התנתקות: מוחקת את האסימון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto Logout(string sessionToken)
    {
        _sessions.Remove(sessionToken);
        return Success("התנתקת.");
    }

    /// <summary>מחזירה את כל החשבונות למסך הניהול. לאדמין בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת החשבונות, בלי סיסמאות.</returns>
    public ManagedUsersResponseDto GetManagedUsers(string sessionToken)
    {
        if (!TryGetAdmin(sessionToken))
        {
            return new ManagedUsersResponseDto
            {
                Succeeded = false,
                Message = "אין הרשאה. נדרשת התחברות כמנהל."
            };
        }

        return new ManagedUsersResponseDto
        {
            Succeeded = true,
            Message = "רשימת המשתמשים נטענה.",
            Users = _users.GetAll().ToList()
        };
    }

    /// <summary>האדמין יוצר חשבון. בודקת הרשאה, שם, סיסמה ותפקיד, ואז שומרת.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto CreateManagedUser(string sessionToken, CreateManagedUserRequestDto request)
    {
        if (!TryGetAdmin(sessionToken))
        {
            return Failure("אין הרשאה. נדרשת התחברות כמנהל.");
        }

        var username = request?.Username?.Trim() ?? string.Empty;
        var role = request?.Role?.Trim() ?? string.Empty;
        var usernameError = AccountRules.ValidateUsername(username);
        if (usernameError is not null)
        {
            return Failure(usernameError);
        }

        var passwordError = AccountRules.ValidatePassword(request?.Password);
        if (passwordError is not null)
        {
            return Failure(passwordError);
        }

        if (role is not ("Player" or "Manager" or "Admin"))
        {
            return Failure("התפקיד שנבחר אינו תקין.");
        }

        var account = new UserRecord { Username = username, Role = role };
        var hash = _passwordHasher.HashPassword(account, request!.Password);
        try
        {
            return _users.TryCreateManagedAccount(username, role, hash)
                ? Success($"חשבון {username} נוצר.")
                : Failure("שם המשתמש כבר קיים.");
        }
        catch
        {
            return Failure("לא ניתן ליצור את החשבון כרגע.");
        }
    }

    /// <summary>האדמין מוחק חשבון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto DeleteManagedUser(string sessionToken, int userId)
    {
        if (!TryGetAdmin(sessionToken))
        {
            return Failure("אין הרשאה. נדרשת התחברות כמנהל.");
        }

        var target = _users.FindById(userId);
        if (target is null)
        {
            return Failure("המשתמש לא נמצא.");
        }

        // לא מוחקים את האדמין האחרון, כי אז אף אחד לא יוכל לנהל את המערכת.
        if (target.Role == "Admin" && !target.IsBlocked && _users.CountActiveAdmins() <= 1)
        {
            return Failure("אי אפשר למחוק את המנהל הפעיל האחרון.");
        }

        return _users.DeleteUser(userId)
            ? Success($"החשבון של {target.Username} נמחק.")
            : Failure("לא הצלחתי למחוק את החשבון.");
    }

    /// <summary>האדמין משנה תפקיד. אי אפשר להוריד את האדמין האחרון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto UpdateUserRole(string sessionToken, int userId, string role)
    {
        if (!TryGetAdmin(sessionToken))
        {
            return Failure("אין הרשאה. נדרשת התחברות כמנהל.");
        }

        if (role is not ("Player" or "Manager" or "Admin"))
        {
            return Failure("התפקיד שנבחר אינו תקין.");
        }

        var target = _users.FindById(userId);
        if (target is null)
        {
            return Failure("המשתמש לא נמצא.");
        }

        if (target.Role == "Admin" && role != "Admin" && !target.IsBlocked && _users.CountActiveAdmins() <= 1)
        {
            return Failure("אי אפשר להסיר את תפקיד המנהל האחרון הפעיל.");
        }

        if (!_users.UpdateRole(userId, role))
        {
            return Failure("לא הצלחתי לעדכן את התפקיד.");
        }

        return Success($"התפקיד של {target.Username} עודכן.");
    }

    /// <summary>האדמין חוסם או מבטל חסימה. אי אפשר לחסום את האדמין האחרון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="isBlocked">true = לחסום. false = לבטל את החסימה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto SetUserBlocked(string sessionToken, int userId, bool isBlocked)
    {
        if (!TryGetAdmin(sessionToken))
        {
            return Failure("אין הרשאה. נדרשת התחברות כמנהל.");
        }

        var target = _users.FindById(userId);
        if (target is null)
        {
            return Failure("המשתמש לא נמצא.");
        }

        if (isBlocked && target.Role == "Admin" && !target.IsBlocked && _users.CountActiveAdmins() <= 1)
        {
            return Failure("אי אפשר לחסום את המנהל הפעיל האחרון.");
        }

        if (!_users.SetBlocked(userId, isBlocked))
        {
            return Failure("לא הצלחתי לעדכן את מצב המשתמש.");
        }

        return Success(isBlocked
            ? $"המשתמש {target.Username} נחסם."
            : $"החסימה של {target.Username} בוטלה.");
    }

    /// <summary>מחזירה שחקנים לפי הסינון. פתוחה גם לאורח. בודקת קודם שטווח הדירוג הגיוני.</summary>
    /// <param name="searchText">שם או חלק משם. ריק = בלי סינון.</param>
    /// <param name="position">העמדה באנגלית. ריק = כל העמדות.</param>
    /// <param name="minimumRating">הדירוג הנמוך ביותר.</param>
    /// <param name="maximumRating">הדירוג הגבוה ביותר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public PlayersResponseDto GetPlayers(string searchText, string position, int minimumRating, int maximumRating)
    {
        // אין כאן בדיקת הרשאה, כי גם אורח יכול לצפות. בודקים רק שהטווח תקין (validation).
        if (minimumRating < 0 || maximumRating > 100 || minimumRating > maximumRating)
        {
            return new PlayersResponseDto { Succeeded = false, Message = "טווח הדירוג אינו תקין." };
        }

        return new PlayersResponseDto
        {
            Succeeded = true,
            Message = "רשימת השחקנים נטענה.",
            Players = _football.GetPlayers(searchText ?? string.Empty, position ?? string.Empty, minimumRating, maximumRating).ToList()
        };
    }

    /// <summary>מחזירה את כל הקבוצות. פתוחה גם לאורח.</summary>
    /// <returns>רשימת הקבוצות, או הודעת שגיאה.</returns>
    public TeamsResponseDto GetTeams() => new()
    {
        Succeeded = true,
        Message = "רשימת הקבוצות נטענה.",
        Teams = _football.GetTeams().ToList()
    };

    /// <summary>מחזירה את הסגל של קבוצה אחת. פתוחה גם לאורח.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public PlayersResponseDto GetTeamRoster(int teamId)
    {
        if (teamId <= 0)
        {
            return new PlayersResponseDto { Succeeded = false, Message = "הקבוצה שנבחרה אינה תקינה." };
        }

        return new PlayersResponseDto
        {
            Succeeded = true,
            Message = "הסגל נטען.",
            Players = _football.GetTeamRoster(teamId).ToList()
        };
    }

    /// <summary>מחזירה את המועדפים. המשתמש נקבע לפי האסימון, ולכן אי אפשר לראות מועדפים של מישהו אחר.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public PlayersResponseDto GetMyFavorites(string sessionToken)
    {
        if (!TryGetUserWithRole(sessionToken, "Player", out var player))
        {
            return new PlayersResponseDto { Succeeded = false, Message = "נדרשת התחברות כשחקן." };
        }

        return new PlayersResponseDto
        {
            Succeeded = true,
            Message = "המועדפים שלך נטענו.",
            Players = _football.GetFavorites(player.UserId).ToList()
        };
    }

    /// <summary>מוסיפה שחקן למועדפים. לשחקן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto AddFavorite(string sessionToken, int playerId)
    {
        if (!TryGetUserWithRole(sessionToken, "Player", out var owner))
        {
            return Failure("נדרשת התחברות כשחקן.");
        }

        if (playerId <= 0)
        {
            return Failure("השחקן שנבחר אינו תקין.");
        }

        try
        {
            _football.AddFavorite(owner.UserId, playerId);
            return Success("השחקן נוסף למועדפים.");
        }
        // המסד לא מרשה לשמור את אותו שחקן פעמיים. במקרה כזה מחזירים הודעה.
        catch
        {
            return Failure("לא ניתן להוסיף את השחקן. ייתכן שהוא כבר במועדפים או שאינו קיים.");
        }
    }

    /// <summary>מסירה שחקן מהמועדפים. לשחקן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto RemoveFavorite(string sessionToken, int playerId)
    {
        if (!TryGetUserWithRole(sessionToken, "Player", out var player))
        {
            return Failure("נדרשת התחברות כשחקן.");
        }

        return _football.RemoveFavorite(player.UserId, playerId)
            ? Success("השחקן הוסר מהמועדפים.")
            : Failure("השחקן לא נמצא ברשימת המועדפים שלך.");
    }

    /// <summary>שומרת שחקן חדש או קיים. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="player">פרטי השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto SavePlayer(string sessionToken, PlayerDto player)
    {
        if (!TryGetUserWithRole(sessionToken, "Manager", out _))
        {
            return Failure("נדרשת התחברות כמאמן כדי לנהל שחקנים.");
        }

        var validationError = ValidatePlayer(player);
        if (validationError is not null)
        {
            return Failure(validationError);
        }

        try
        {
            return _football.SavePlayer(player)
                ? Success(player.PlayerId == 0 ? "השחקן נוסף." : "פרטי השחקן עודכנו.")
                : Failure("השחקן לא נמצא.");
        }
        catch
        {
            return Failure("לא ניתן לשמור את פרטי השחקן.");
        }
    }

    /// <summary>מוחקת שחקן. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto DeletePlayer(string sessionToken, int playerId)
    {
        if (!TryGetUserWithRole(sessionToken, "Manager", out _))
        {
            return Failure("נדרשת התחברות כמאמן כדי לנהל שחקנים.");
        }

        try
        {
            return _football.DeletePlayer(playerId)
                ? Success("השחקן נמחק.")
                : Failure("השחקן לא נמצא.");
        }
        // המסד חסם את המחיקה, כי יש לשחקן סטטיסטיקה או העברה (מפתח זר).
        catch
        {
            return Failure("לא ניתן למחוק שחקן שמשויך לסטטיסטיקה או להעברה קיימת.");
        }
    }

    /// <summary>שומרת קבוצה חדשה או קיימת. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="team">פרטי הקבוצה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto SaveTeam(string sessionToken, TeamDto team)
    {
        if (!TryGetUserWithRole(sessionToken, "Manager", out _))
        {
            return Failure("נדרשת התחברות כמאמן כדי לנהל קבוצות.");
        }

        var validationError = ValidateTeam(team);
        if (validationError is not null)
        {
            return Failure(validationError);
        }

        try
        {
            return _football.SaveTeam(team)
                ? Success(team.TeamId == 0 ? "הקבוצה נוספה." : "פרטי הקבוצה עודכנו.")
                : Failure("הקבוצה לא נמצאה.");
        }
        catch
        {
            return Failure("לא ניתן לשמור את פרטי הקבוצה.");
        }
    }

    /// <summary>מוחקת קבוצה. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto DeleteTeam(string sessionToken, int teamId)
    {
        if (!TryGetUserWithRole(sessionToken, "Manager", out _))
        {
            return Failure("נדרשת התחברות כמאמן כדי לנהל קבוצות.");
        }

        try
        {
            return _football.DeleteTeam(teamId)
                ? Success("הקבוצה נמחקה.")
                : Failure("הקבוצה לא נמצאה.");
        }
        // המסד חסם את המחיקה, כי הקבוצה מופיעה במשחק או בהעברה (מפתח זר).
        catch
        {
            return Failure("לא ניתן למחוק קבוצה שמופיעה במשחק או בהעברה קיימת.");
        }
    }

    /// <summary>מוסיפה שחקן לסגל. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto AddPlayerToTeam(string sessionToken, int teamId, int playerId)
    {
        if (!TryGetUserWithRole(sessionToken, "Manager", out _))
        {
            return Failure("נדרשת התחברות כמאמן כדי לנהל סגלים.");
        }

        if (teamId <= 0 || playerId <= 0)
        {
            return Failure("צריך לבחור קבוצה ושחקן תקינים.");
        }

        try
        {
            _football.AddPlayerToTeam(teamId, playerId);
            return Success("השחקן נוסף לסגל.");
        }
        catch
        {
            return Failure("לא ניתן לשייך את השחקן. בדוק שהשחקן והקבוצה קיימים ושהוא עדיין לא משויך.");
        }
    }

    /// <summary>מסירה שחקן מהסגל. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto RemovePlayerFromTeam(string sessionToken, int teamId, int playerId)
    {
        if (!TryGetUserWithRole(sessionToken, "Manager", out _))
        {
            return Failure("נדרשת התחברות כמאמן כדי לנהל סגלים.");
        }

        return _football.RemovePlayerFromTeam(teamId, playerId)
            ? Success("השחקן הוסר מהסגל.")
            : Failure("השחקן לא נמצא בסגל הזה.");
    }

    /// <summary>בודקת שהמשתמש הוא אדמין.</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    private bool TryGetAdmin(string token)
    {
        return TryGetUserWithRole(token, "Admin", out _);
    }

    /// <summary>בדיקת ההרשאה הראשית (authorization). לא מחובר = 401 Unauthorized. מחובר עם תפקיד אחר = 403 Forbidden.</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    private bool TryGetUserWithRole(string token, string role, out UserRecord user)
    {
        if (!TryGetAuthenticatedUser(token, out user))
        {
            SetAccessDenial(HttpStatusCode.Unauthorized);
            return false;
        }

        if (user.Role == role) return true;

        SetAccessDenial(HttpStatusCode.Forbidden);
        return false;
    }

    /// <summary>מחזירה את מספר המאמן המחובר, או null אם זה לא מאמן. משמשת את שמירת ההרכבים באתר.</summary>
    internal int? GetLineupManagerId(string token) =>
        TryGetUserWithRole(token, "Manager", out var user) ? user.UserId : null;

    /// <summary>קובעת את קוד התשובה שיוחזר ללקוח, למשל 401 או 403.</summary>
    /// <param name="status">קוד התשובה: 401 לא מחובר, 403 אין הרשאה.</param>
    private void SetAccessDenial(HttpStatusCode status)
    {
        ResponseStatus = status;
        if (OperationContext.Current is { } context)
        {
            context.OutgoingMessageProperties[HttpResponseMessageProperty.Name] =
                new HttpResponseMessageProperty { StatusCode = status };
        }
    }

    /// <summary>האימות בכל בקשה: בודקת את האסימון וטוענת את המשתמש מהמסד. כך חסימה או שינוי תפקיד משפיעים מיד, גם על מי שכבר מחובר.</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    private bool TryGetAuthenticatedUser(string token, out UserRecord user)
    {
        // שני שלבים: מוצאים למי שייך האסימון, ואז טוענים את המשתמש מהמסד.
        var userId = _sessions.FindUserId(token);
        var currentUser = userId is null ? null : _users.FindById(userId.Value);
        if (currentUser is null || currentUser.IsBlocked)
        {
            _sessions.Remove(token);
            user = new UserRecord();
            return false;
        }

        user = currentUser;
        return true;
    }

    /// <summary>בדיקת תקינות (validation) של שחקן לפני שמירה: שמות, אורך, גיל וציונים בין 0 ל־100. מחזירה הודעת שגיאה או null.</summary>
    /// <param name="player">פרטי השחקן.</param>
    /// <returns>הודעת שגיאה, או null אם הכול תקין.</returns>
    private static string? ValidatePlayer(PlayerDto? player)
    {
        if (player is null || string.IsNullOrWhiteSpace(player.FirstName) || string.IsNullOrWhiteSpace(player.LastName))
        {
            return "יש להזין שם פרטי ושם משפחה.";
        }

        if (player.FirstName.Trim().Length > 50 || player.LastName.Trim().Length > 50)
        {
            return "אחד מפרטי השחקן ארוך מהמותר.";
        }

        // רק ארבע העמדות האלה. עמדה אחרת לא הייתה נמצאת בסינון לפי עמדה.
        if (player.Position?.Trim() is not ("Goalkeeper" or "Defender" or "Midfielder" or "Forward"))
        {
            return "יש לבחור עמדה: שוער, הגנה, קישור או התקפה.";
        }

        if (player.Age < 1 || player.Age > 120 ||
            new[] { player.Rating, player.Speed, player.Shooting, player.Passing, player.Defense }
                .Any(value => value is < 0 or > 100))
        {
            return "הגיל או אחד הדירוגים אינם בטווח המותר.";
        }

        player.FirstName = player.FirstName.Trim();
        player.LastName = player.LastName.Trim();
        player.Position = player.Position.Trim();
        return null;
    }

    /// <summary>בדיקת תקינות (validation) של קבוצה לפני שמירה: שמות, אורך ותקציב שאינו שלילי. מחזירה הודעת שגיאה או null.</summary>
    /// <param name="team">פרטי הקבוצה.</param>
    /// <returns>הודעת שגיאה, או null אם הכול תקין.</returns>
    private static string? ValidateTeam(TeamDto? team)
    {
        if (team is null || string.IsNullOrWhiteSpace(team.Name) ||
            string.IsNullOrWhiteSpace(team.Country) || string.IsNullOrWhiteSpace(team.League))
        {
            return "יש להזין שם קבוצה, מדינה וליגה.";
        }

        if (team.Name.Trim().Length > 100 || team.Country.Trim().Length > 60 || team.League.Trim().Length > 60)
        {
            return "אחד מפרטי הקבוצה ארוך מהמותר.";
        }

        if (team.Budget < 0)
        {
            return "תקציב הקבוצה אינו יכול להיות שלילי.";
        }

        team.Name = team.Name.Trim();
        team.Country = team.Country.Trim();
        team.League = team.League.Trim();
        return null;
    }

    /// <summary>קיצור לתשובה „הצליח” עם הודעה.</summary>
    private static OperationResultDto Success(string message) =>
        new() { Succeeded = true, Message = message };

    /// <summary>קיצור לתשובה „נכשל” עם הודעה.</summary>
    private static OperationResultDto Failure(string message) =>
        new() { Succeeded = false, Message = message };
}

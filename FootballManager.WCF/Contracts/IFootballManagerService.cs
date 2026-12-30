// מטרה: רשימת כל הפעולות שהלקוח יכול לבקש מהשרת. כאן כתוב רק מה אפשר לבקש, בלי הקוד עצמו.
// מי משתמש: FootballManagerService כותב את הקוד של הפעולות. בלקוח ה־WPF יש קובץ עם אותו שם, והם חייבים להתאים.
// פעולות: חשבון, תוכן, משחקים, העברות, סטטיסטיקות ובינה.
// תלויות: CoreWCF ו־DTO משותפים.
// התיקייה: Contracts = רשימת הפעולות שהשרת מציע ללקוחות.
// sessionToken = האסימון שהמשתמש קיבל בהתחברות. לפיו השרת יודע מי מבקש ומה מותר לו.
// מושגים שחובה לדעת בקובץ הזה:
// - ממשק (interface) = רשימה של פעולות בלי הקוד שלהן. מחלקה שמממשת את הממשק חייבת לכתוב את כולן.
// - חוזה (Service Contract) = רשימת הפעולות שהשרת מתחייב לספק. ServiceContract מסמן את השירות, ו־OperationContract מסמן כל פעולה.
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - WCF = טכנולוגיה של Microsoft לבניית שירות, שתוכנות אחרות קוראות לפעולות שלו. כאן משתמשים ב־CoreWCF, שמתאים ל־.NET החדש.
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using CoreWCF;
using FootballManager.Contracts;

namespace FootballManager.WCF.Contracts;

/// <summary>ממשק (interface): החוזה (Service Contract) בין השרת ללקוחות: אילו פעולות יש, מה
/// שולחים ומה מקבלים. FootballManagerService מממש אותו.</summary>
[ServiceContract(Name = "IFootballManagerService", Namespace = "urn:footballmanager:services")]
public interface IFootballManagerService
{
    /// <summary>פעולה אחת לכל מסך הכדורגל האמיתי. בתוך הבקשה כתוב מה לעשות: כניסה, הרשמה, קבוצות, סקאוט ועוד.</summary>
    [OperationContract(Name = "FootballHub")]
    Task<FootballHubResponseDto> FootballHubAsync(string sessionToken, FootballHubRequestDto request);

    /// <summary>מחזירה את רשימת ההעברות. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת ההעברות, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetTransfers")]
    TransfersResponseDto GetTransfers(string sessionToken);

    /// <summary>שומרת העברה חדשה או מעדכנת קיימת. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="transfer">פרטי ההעברה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "SaveTransfer")]
    OperationResultDto SaveTransfer(string sessionToken, TransferDto transfer);

    /// <summary>מוחקת העברה. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="transferId">מספר ההעברה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "DeleteTransfer")]
    OperationResultDto DeleteTransfer(string sessionToken, int transferId);

    /// <summary>מחזירה את הסטטיסטיקות של השחקנים במשחקים. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת הסטטיסטיקות, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetPlayerStatistics")]
    PlayerStatisticsResponseDto GetPlayerStatistics(string sessionToken);

    /// <summary>שומרת סטטיסטיקה חדשה או מעדכנת קיימת. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="statistic">פרטי הסטטיסטיקה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "SavePlayerStatistic")]
    OperationResultDto SavePlayerStatistic(string sessionToken, PlayerStatisticDto statistic);

    /// <summary>מוחקת סטטיסטיקה. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="statisticId">מספר הסטטיסטיקה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "DeletePlayerStatistic")]
    OperationResultDto DeletePlayerStatistic(string sessionToken, int statisticId);

    /// <summary>מחזירה משחקים, עם סינון לפי שם קבוצה ותאריך. לשחקן ולמאמן.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="searchText">שם או חלק משם. ריק = בלי סינון.</param>
    /// <param name="matchDate">התאריך לסינון, או null לכל התאריכים.</param>
    /// <returns>רשימת המשחקים, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetMatches")]
    MatchesResponseDto GetMatches(string sessionToken, string searchText, DateTime? matchDate);

    /// <summary>שומרת משחק ותוצאה. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="match">פרטי המשחק: תאריך, שתי הקבוצות והשערים.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "SaveMatch")]
    OperationResultDto SaveMatch(string sessionToken, MatchDto match);

    /// <summary>מוחקת משחק. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="matchId">מספר המשחק.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "DeleteMatch")]
    OperationResultDto DeleteMatch(string sessionToken, int matchId);

    /// <summary>אומרת אם השרת והמסד מוכנים. פתוחה לכולם.</summary>
    /// <returns>שם השרת, האם המסד מוכן והודעה.</returns>
    [OperationContract(Name = "GetServiceStatus")]
    ServiceStatusDto GetServiceStatus();

    /// <summary>הרשמה: יוצרת חשבון חדש, תמיד בתפקיד Player. פתוחה לכולם.</summary>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "Register")]
    OperationResultDto Register(RegisterRequestDto request);

    /// <summary>התחברות (אימות): בודקת שם וסיסמה ומחזירה אסימון ותפקיד. פתוחה לכולם.</summary>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>אם הצליח: אסימון, שם ותפקיד. אם לא: הודעת שגיאה.</returns>
    [OperationContract(Name = "Login")]
    LoginResponseDto Login(LoginRequestDto request);

    /// <summary>התנתקות: מבטלת את האסימון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "Logout")]
    OperationResultDto Logout(string sessionToken);

    /// <summary>מחזירה את כל החשבונות. לאדמין בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת החשבונות, בלי סיסמאות.</returns>
    [OperationContract(Name = "GetManagedUsers")]
    ManagedUsersResponseDto GetManagedUsers(string sessionToken);

    /// <summary>האדמין יוצר חשבון עם תפקיד שהוא בוחר.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "CreateManagedUser")]
    OperationResultDto CreateManagedUser(string sessionToken, CreateManagedUserRequestDto request);

    /// <summary>האדמין מוחק חשבון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "DeleteManagedUser")]
    OperationResultDto DeleteManagedUser(string sessionToken, int userId);

    /// <summary>האדמין משנה תפקיד של חשבון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "UpdateUserRole")]
    OperationResultDto UpdateUserRole(string sessionToken, int userId, string role);

    /// <summary>האדמין חוסם חשבון או מבטל חסימה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="isBlocked">true = לחסום. false = לבטל את החסימה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "SetUserBlocked")]
    OperationResultDto SetUserBlocked(string sessionToken, int userId, bool isBlocked);

    /// <summary>מחזירה שחקנים, עם סינון לפי שם, עמדה ודירוג. פתוחה לכולם.</summary>
    /// <param name="searchText">שם או חלק משם. ריק = בלי סינון.</param>
    /// <param name="position">העמדה באנגלית. ריק = כל העמדות.</param>
    /// <param name="minimumRating">הדירוג הנמוך ביותר.</param>
    /// <param name="maximumRating">הדירוג הגבוה ביותר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetPlayers")]
    PlayersResponseDto GetPlayers(string searchText, string position, int minimumRating, int maximumRating);

    /// <summary>מחזירה ניתוח AI של שחקן אחד. לשחקן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>הניתוח, או הודעת שגיאה.</returns>
    [OperationContract(Name = "AnalyzePlayer")]
    Task<PlayerAnalysisResponseDto> AnalyzePlayerAsync(string sessionToken, int playerId);

    /// <summary>שאלה לצ׳אט ה־AI. לשחקן בלבד.</summary>
    [OperationContract(Name = "Chat")]
    Task<AiChatResponseDto> ChatAsync(AiChatRequestDto request);

    /// <summary>מחזירה את כל הקבוצות. פתוחה לכולם.</summary>
    /// <returns>רשימת הקבוצות, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetTeams")]
    TeamsResponseDto GetTeams();

    /// <summary>מחזירה את השחקנים של קבוצה אחת (סגל). פתוחה לכולם.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetTeamRoster")]
    PlayersResponseDto GetTeamRoster(int teamId);

    /// <summary>מחזירה את השחקנים המועדפים של השחקן המחובר.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    [OperationContract(Name = "GetMyFavorites")]
    PlayersResponseDto GetMyFavorites(string sessionToken);

    /// <summary>מוסיפה שחקן למועדפים של השחקן המחובר.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "AddFavorite")]
    OperationResultDto AddFavorite(string sessionToken, int playerId);

    /// <summary>מסירה שחקן מהמועדפים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "RemoveFavorite")]
    OperationResultDto RemoveFavorite(string sessionToken, int playerId);

    /// <summary>שומרת שחקן חדש או מעדכנת שחקן קיים. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="player">פרטי השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "SavePlayer")]
    OperationResultDto SavePlayer(string sessionToken, PlayerDto player);

    /// <summary>מוחקת שחקן. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "DeletePlayer")]
    OperationResultDto DeletePlayer(string sessionToken, int playerId);

    /// <summary>שומרת קבוצה חדשה או מעדכנת קבוצה קיימת. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="team">פרטי הקבוצה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "SaveTeam")]
    OperationResultDto SaveTeam(string sessionToken, TeamDto team);

    /// <summary>מוחקת קבוצה. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "DeleteTeam")]
    OperationResultDto DeleteTeam(string sessionToken, int teamId);

    /// <summary>מוסיפה שחקן לסגל של קבוצה. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "AddPlayerToTeam")]
    OperationResultDto AddPlayerToTeam(string sessionToken, int teamId, int playerId);

    /// <summary>מסירה שחקן מהסגל. השחקן עצמו נשאר במערכת. למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    [OperationContract(Name = "RemovePlayerFromTeam")]
    OperationResultDto RemovePlayerFromTeam(string sessionToken, int teamId, int playerId);
}

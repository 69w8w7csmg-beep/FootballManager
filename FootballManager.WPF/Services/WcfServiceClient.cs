// מטרה: המקום היחיד ב־WPF שמדבר עם השרת. לכל פעולה בשרת יש כאן פעולה מתאימה.
// מי משתמש: כל החלונות וה־ViewModels. הם לא פונים לשרת בעצמם.
// פעולות: Invoke, קריאות החשבון, התוכן והבינה והצגת 401 ו־403.
// תלויות: IFootballManagerService, BasicHttpBinding ו־ServiceHttpStatus.
// התיקייה: Services = הקוד שמדבר עם השרת.
// מושגים שחובה לדעת בקובץ הזה:
// - שרת ולקוח (server, client) = הלקוח מציג מסכים ושולח בקשות. השרת בודק, מחשב ושומר.
// - WCF = טכנולוגיה של Microsoft לבניית שירות, שתוכנות אחרות קוראות לפעולות שלו. כאן משתמשים ב־CoreWCF, שמתאים ל־.NET החדש.
// - נקודת קצה (Endpoint) = המקום שאליו פונים בשרת. ב־WCF היא מורכבת מכתובת (Address), דרך תקשורת (Binding) וחוזה (Contract).
// - נציג (proxy) = עצם בלקוח שנראה כמו השרת. קוראים לו כמו למחלקה רגילה, והוא שולח את הבקשה ברשת.
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - תהליכון (thread) = מסלול עבודה בתוכנה. אם תופסים את המסלול של המסך, החלון נתקע.
// - גנריות (generics) = האות T בסוגריים משולשים אומרת שאותו קוד מתאים לכל סוג של נתון.
// - Delegate = משתנה שמחזיק פעולה, וכך מעבירים פעולה כפרמטר. Func מחזיר ערך, ו־Action לא מחזיר.
// - חריגה (exception) = שגיאה בזמן ריצה. try מנסה, catch מטפל בשגיאה, finally רץ תמיד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.ServiceModel;
using FootballManager.Contracts;

namespace FootballManager.WPF.Services;

/// <summary>הלקוח של שרת ה־WCF. מסתיר משאר התוכנה איך מדברים עם השרת (הכמסה). כל פעולה כאן שולחת בקשה ומחזירה DTO.</summary>
public sealed class WcfServiceClient
{
    /// <summary>שולחת את הפעולות של מסך הכדורגל האמיתי (FootballWorkspaceWindow). action אומר לשרת מה לעשות.</summary>
    public Task<FootballHubResponseDto> FootballHubAsync(string token, FootballHubRequestDto request) =>
        InvokeRoleProtectedAsync(service => service.FootballHubAsync(token, request).GetAwaiter().GetResult(),
            message => new FootballHubResponseDto { Status = message.StartsWith("401") ? 401 : 403, Message = message });

    // הכתובת (Address) של נקודת הקצה בשרת. localhost = המחשב הזה, 5152 = מספר הפורט.
    private const string ServiceAddress = "http://localhost:5152/FootballManagerService";

    /// <summary>מביאה את רשימת ההעברות. מותר למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת ההעברות, או הודעת שגיאה.</returns>
    public Task<TransfersResponseDto> GetTransfersAsync(string sessionToken) =>
        InvokeRoleProtectedAsync(service => service.GetTransfers(sessionToken),
            message => new TransfersResponseDto { Message = message });

    /// <summary>שומרת העברה חדשה או מעדכנת העברה קיימת. מותר למאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="transfer">פרטי ההעברה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> SaveTransferAsync(string sessionToken, TransferDto transfer) =>
        InvokeRoleProtectedAsync(service => service.SaveTransfer(sessionToken, transfer),
            message => new OperationResultDto { Message = message });

    /// <summary>מוחקת העברה לפי המספר שלה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="transferId">מספר ההעברה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> DeleteTransferAsync(string sessionToken, int transferId) =>
        InvokeRoleProtectedAsync(service => service.DeleteTransfer(sessionToken, transferId),
            message => new OperationResultDto { Message = message });

    /// <summary>מביאה את הסטטיסטיקות של השחקנים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת הסטטיסטיקות, או הודעת שגיאה.</returns>
    public Task<PlayerStatisticsResponseDto> GetPlayerStatisticsAsync(string sessionToken) =>
        InvokeRoleProtectedAsync(service => service.GetPlayerStatistics(sessionToken),
            message => new PlayerStatisticsResponseDto { Message = message });

    /// <summary>שומרת או מעדכנת סטטיסטיקה של שחקן במשחק.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="statistic">פרטי הסטטיסטיקה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> SavePlayerStatisticAsync(string sessionToken, PlayerStatisticDto statistic) =>
        InvokeRoleProtectedAsync(service => service.SavePlayerStatistic(sessionToken, statistic),
            message => new OperationResultDto { Message = message });

    /// <summary>מוחקת סטטיסטיקה לפי המספר שלה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="statisticId">מספר הסטטיסטיקה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> DeletePlayerStatisticAsync(string sessionToken, int statisticId) =>
        InvokeRoleProtectedAsync(service => service.DeletePlayerStatistic(sessionToken, statisticId),
            message => new OperationResultDto { Message = message });

    /// <summary>מביאה משחקים. אפשר לסנן לפי שם קבוצה ולפי תאריך.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="searchText">שם או חלק משם. ריק = בלי סינון.</param>
    /// <param name="matchDate">התאריך לסינון, או null לכל התאריכים.</param>
    /// <returns>רשימת המשחקים, או הודעת שגיאה.</returns>
    public Task<MatchesResponseDto> GetMatchesAsync(string sessionToken, string searchText = "", DateTime? matchDate = null) =>
        InvokeRoleProtectedAsync(service => service.GetMatches(sessionToken, searchText, matchDate),
            message => new MatchesResponseDto { Message = message });

    /// <summary>שומרת משחק ותוצאה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="match">פרטי המשחק: תאריך, שתי הקבוצות והשערים.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> SaveMatchAsync(string sessionToken, MatchDto match) =>
        InvokeRoleProtectedAsync(service => service.SaveMatch(sessionToken, match),
            message => new OperationResultDto { Message = message });

    /// <summary>מוחקת משחק לפי המספר שלו.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="matchId">מספר המשחק.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> DeleteMatchAsync(string sessionToken, int matchId) =>
        InvokeRoleProtectedAsync(service => service.DeleteMatch(sessionToken, matchId),
            message => new OperationResultDto { Message = message });

    /// <summary>בודקת שהשרת פועל.</summary>
    /// <returns>שם השרת, האם המסד מוכן והודעה.</returns>
    public Task<ServiceStatusDto> GetServiceStatusAsync() =>
        Task.Run(() => Invoke(service => service.GetServiceStatus()));

    /// <summary>הרשמה: שולחת RegisterRequestDto עם פרטי המשתמש החדש. לא צריך להיות מחובר.</summary>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> RegisterAsync(RegisterRequestDto request) =>
        Task.Run(() => Invoke(service => service.Register(request)));

    /// <summary>התחברות (אימות): שולחת שם משתמש וסיסמה. אם הם נכונים, השרת מחזיר אסימון (token) ותפקיד (role).</summary>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>אם הצליח: אסימון, שם ותפקיד. אם לא: הודעת שגיאה.</returns>
    public Task<LoginResponseDto> LoginAsync(LoginRequestDto request) =>
        Task.Run(() => Invoke(service => service.Login(request)));

    /// <summary>התנתקות: מבקשת מהשרת לבטל את האסימון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> LogoutAsync(string sessionToken) =>
        Task.Run(() => Invoke(service => service.Logout(sessionToken)));

    /// <summary>מביאה את רשימת החשבונות. לאדמין בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת החשבונות, בלי סיסמאות.</returns>
    public Task<ManagedUsersResponseDto> GetManagedUsersAsync(string sessionToken) =>
        InvokeRoleProtectedAsync(service => service.GetManagedUsers(sessionToken),
            message => new ManagedUsersResponseDto { Message = message });

    /// <summary>האדמין יוצר חשבון חדש עם תפקיד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="request">הנתונים שנשלחו בבקשה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> CreateManagedUserAsync(
        string sessionToken,
        CreateManagedUserRequestDto request) =>
        InvokeRoleProtectedAsync(service => service.CreateManagedUser(sessionToken, request),
            message => new OperationResultDto { Message = message });

    /// <summary>האדמין מוחק חשבון.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> DeleteManagedUserAsync(string sessionToken, int userId) =>
        InvokeRoleProtectedAsync(service => service.DeleteManagedUser(sessionToken, userId),
            message => new OperationResultDto { Message = message });

    /// <summary>האדמין משנה תפקיד של משתמש.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> UpdateUserRoleAsync(string sessionToken, int userId, string role) =>
        InvokeRoleProtectedAsync(service => service.UpdateUserRole(sessionToken, userId, role),
            message => new OperationResultDto { Message = message });

    /// <summary>האדמין חוסם משתמש או מבטל חסימה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="isBlocked">true = לחסום. false = לבטל את החסימה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> SetUserBlockedAsync(string sessionToken, int userId, bool isBlocked) =>
        InvokeRoleProtectedAsync(service => service.SetUserBlocked(sessionToken, userId, isBlocked),
            message => new OperationResultDto { Message = message });

    /// <summary>מביאה שחקנים. אפשר לסנן לפי שם, עמדה וטווח דירוג. פתוח גם לאורח.</summary>
    /// <param name="searchText">שם או חלק משם. ריק = בלי סינון.</param>
    /// <param name="position">העמדה באנגלית. ריק = כל העמדות.</param>
    /// <param name="minimumRating">הדירוג הנמוך ביותר.</param>
    /// <param name="maximumRating">הדירוג הגבוה ביותר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public Task<PlayersResponseDto> GetPlayersAsync(
        string searchText = "",
        string position = "",
        int minimumRating = 0,
        int maximumRating = 100) =>
        Task.Run(() => Invoke(service => service.GetPlayers(searchText, position, minimumRating, maximumRating)));

    /// <summary>מבקשת מהשרת ניתוח AI של שחקן אחד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    public Task<PlayerAnalysisResponseDto> AnalyzePlayerAsync(string sessionToken, int playerId) =>
        InvokeRoleProtectedAsync(service => service.AnalyzePlayer(sessionToken, playerId),
            message => new PlayerAnalysisResponseDto { Message = message });

    /// <summary>שולחת שאלה לצ׳אט ה־AI דרך השרת.</summary>
    public Task<AiChatResponseDto> ChatAsync(AiChatRequestDto request) =>
        InvokeRoleProtectedAsync(service => service.Chat(request),
            message => new AiChatResponseDto { Message = message });

    /// <summary>מביאה את כל הקבוצות. פתוח גם לאורח.</summary>
    /// <returns>רשימת הקבוצות, או הודעת שגיאה.</returns>
    public Task<TeamsResponseDto> GetTeamsAsync() =>
        Task.Run(() => Invoke(service => service.GetTeams()));

    /// <summary>מביאה את השחקנים של קבוצה אחת (סגל).</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public Task<PlayersResponseDto> GetTeamRosterAsync(int teamId) =>
        Task.Run(() => Invoke(service => service.GetTeamRoster(teamId)));

    /// <summary>מביאה את השחקנים המועדפים של המשתמש המחובר.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public Task<PlayersResponseDto> GetMyFavoritesAsync(string sessionToken) =>
        InvokeRoleProtectedAsync(service => service.GetMyFavorites(sessionToken),
            message => new PlayersResponseDto { Message = message });

    /// <summary>מוסיפה שחקן למועדפים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> AddFavoriteAsync(string sessionToken, int playerId) =>
        InvokeRoleProtectedAsync(service => service.AddFavorite(sessionToken, playerId),
            message => new OperationResultDto { Message = message });

    /// <summary>מסירה שחקן מהמועדפים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> RemoveFavoriteAsync(string sessionToken, int playerId) =>
        InvokeRoleProtectedAsync(service => service.RemoveFavorite(sessionToken, playerId),
            message => new OperationResultDto { Message = message });

    /// <summary>המאמן שומר שחקן חדש או מעדכן שחקן קיים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="player">פרטי השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> SavePlayerAsync(string sessionToken, PlayerDto player) =>
        InvokeRoleProtectedAsync(service => service.SavePlayer(sessionToken, player),
            message => new OperationResultDto { Message = message });

    /// <summary>המאמן מוחק שחקן.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> DeletePlayerAsync(string sessionToken, int playerId) =>
        InvokeRoleProtectedAsync(service => service.DeletePlayer(sessionToken, playerId),
            message => new OperationResultDto { Message = message });

    /// <summary>המאמן שומר קבוצה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="team">פרטי הקבוצה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> SaveTeamAsync(string sessionToken, TeamDto team) =>
        InvokeRoleProtectedAsync(service => service.SaveTeam(sessionToken, team),
            message => new OperationResultDto { Message = message });

    /// <summary>המאמן מוחק קבוצה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> DeleteTeamAsync(string sessionToken, int teamId) =>
        InvokeRoleProtectedAsync(service => service.DeleteTeam(sessionToken, teamId),
            message => new OperationResultDto { Message = message });

    /// <summary>המאמן מוסיף שחקן לסגל של קבוצה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> AddPlayerToTeamAsync(string sessionToken, int teamId, int playerId) =>
        InvokeRoleProtectedAsync(service => service.AddPlayerToTeam(sessionToken, teamId, playerId),
            message => new OperationResultDto { Message = message });

    /// <summary>המאמן מוציא שחקן מהסגל.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> RemovePlayerFromTeamAsync(string sessionToken, int teamId, int playerId) =>
        InvokeRoleProtectedAsync(service => service.RemovePlayerFromTeam(sessionToken, teamId, playerId),
            message => new OperationResultDto { Message = message });

    /// <summary>פעולת עזר לכל הפעולות שדורשות הרשאה (authorization). אם השרת ענה 401 או 403, היא מחזירה הודעה ברורה במקום חריגה.
    /// T היא גנריות: אותה פעולה מתאימה לכל סוג תשובה. Func הוא Delegate: הפעולה שצריך להריץ מגיעה כפרמטר.</summary>
    private static Task<T> InvokeRoleProtectedAsync<T>(Func<IFootballManagerService, T> operation, Func<string, T> denied)
    {
        // Task.Run מעביר את העבודה לתהליכון (thread) אחר, כדי שהמסך לא ייתקע בזמן ההמתנה לשרת.
        return Task.Run(() =>
        {
            var http = new ServiceHttpStatus();
            try
            {
                return Invoke(operation, http);
            }
            // 401 Unauthorized: המשתמש לא מחובר, או שהאסימון כבר לא בתוקף.
            catch (System.ServiceModel.Security.MessageSecurityException) when (http.Status == System.Net.HttpStatusCode.Unauthorized)
            {
                return denied("401 Unauthorized · נדרשת התחברות פעילה.");
            }
            // 403 Forbidden: המשתמש מחובר, אבל התפקיד שלו לא מרשה את הפעולה.
            catch (System.ServiceModel.Security.MessageSecurityException) when (http.Status == System.Net.HttpStatusCode.Forbidden)
            {
                return denied("403 Forbidden · לַחשבון זה אין הרשאה לבצע את הפעולה.");
            }
        });
    }

    /// <summary>פותחת ערוץ (channel) לשרת, מבצעת קריאה אחת וסוגרת אותו. גנרית: מתאימה לכל סוג תשובה.</summary>
    private static T Invoke<T>(Func<IFootballManagerService, T> operation, ServiceHttpStatus? http = null)
    {
        // Binding קובע איך מדברים עם השרת. BasicHttpBinding הוא SOAP מעל HTTP. התשובה מוגבלת ל־16MB, וההמתנה לשתי דקות.
        var binding = new BasicHttpBinding(BasicHttpSecurityMode.None)
        {
            MaxReceivedMessageSize = 16 * 1024 * 1024, SendTimeout = TimeSpan.FromMinutes(2), ReceiveTimeout = TimeSpan.FromMinutes(2)
        };
        var address = new EndpointAddress(ServiceAddress);
        // ChannelFactory יוצר נציג (proxy) של השרת: עצם שמממש את הממשק, אבל כל קריאה אליו נשלחת ברשת.
        var factory = new ChannelFactory<IFootballManagerService>(binding, address);
        if (http is not null)
        {
            factory.Endpoint.EndpointBehaviors.Add(http);
        }
        var channel = factory.CreateChannel();
        var communication = (ICommunicationObject)channel;

        try
        {
            var result = operation(channel);
            communication.Close();
            factory.Close();
            return result;
        }
        catch
        {
            // הייתה חריגה: סוגרים את הערוץ בכוח (Abort) וזורקים אותה הלאה (throw), כדי שהמסך יציג הודעה.
            communication.Abort();
            factory.Abort();
            throw;
        }
    }
}

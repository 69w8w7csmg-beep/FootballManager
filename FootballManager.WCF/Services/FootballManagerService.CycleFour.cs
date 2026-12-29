// מטרה: החלק של השרת שמטפל בהעברות ובסטטיסטיקות. רק מאמן יכול להשתמש בו.
// מי משתמש: Cycle4Window ב־WPF והאתר, דרך IFootballManagerService.
// פעולות: GetTransfers, SaveTransfer ופעולות הסטטיסטיקות.
// תלויות: AccessTransferRepository, AccessPlayerStatisticRepository ואימות חשבון.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using System.Net;
using CoreWCF;
using CoreWCF.Channels;
using FootballManager.Contracts;

namespace FootballManager.WCF.Services;

/// <summary>מחלקה חלקית (partial): ההמשך של FootballManagerService: ההעברות והסטטיסטיקות.</summary>
public sealed partial class FootballManagerService
{
    /// <summary>מחזירה את רשימת ההעברות.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת ההעברות, או הודעת שגיאה.</returns>
    public TransfersResponseDto GetTransfers(string sessionToken)
    {
        // קודם כול בודקים הרשאה. אם אסור, מפסיקים כאן.
        var denial = CycleFourAccessError(sessionToken);
        if (denial is not null) return new TransfersResponseDto { Message = denial };

        try
        {
            return new TransfersResponseDto
            {
                Succeeded = true,
                Message = "רשימת ההעברות נטענה.",
                Transfers = _transfers.GetTransfers()
            };
        }
        catch (OleDbException)
        {
            return new TransfersResponseDto { Message = "לא ניתן לטעון את ההעברות ממסד Access." };
        }
    }

    /// <summary>שומרת העברה. בודקת ששתי הקבוצות שונות, שהתאריך תקין ושהמחיר אינו שלילי. הסגלים לא משתנים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="transfer">פרטי ההעברה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto SaveTransfer(string sessionToken, TransferDto transfer)
    {
        // קודם הרשאה (authorization). התפקיד נלקח מהמסד, ולכן הלקוח לא יכול לבחור לעצמו תפקיד.
        var denial = CycleFourAccessError(sessionToken);
        if (denial is not null) return Failure(denial);
        // אחר כך בדיקת תקינות (validation) של הנתונים.
        if (transfer is null || transfer.TransferId < 0 || transfer.PlayerId <= 0 ||
            transfer.FromTeamId <= 0 || transfer.ToTeamId <= 0 ||
            transfer.FromTeamId == transfer.ToTeamId)
            return Failure("יש לבחור שחקן ושתי קבוצות שונות שקיימות במסד.");
        if (transfer.TransferDate.Year < 100 || transfer.Price < 0m ||
            transfer.Price > 922337203685477.5807m ||
            decimal.Round(transfer.Price, 4) != transfer.Price)
            return Failure("יש להזין תאריך תקין ומחיר שאינו שלילי, עם עד ארבע ספרות אחרי הנקודה.");

        try
        {
            // ה־Repository מוסיף או מעדכן לפי TransferId.
            return _transfers.Save(transfer)
                ? Success(transfer.TransferId == 0 ? "ההעברה נוספה ונשמרה." : "פרטי ההעברה עודכנו ונשמרו.")
                : Failure("ההעברה לא נמצאה.");
        }
        catch (OleDbException)
        {
            return Failure("ההעברה לא נשמרה. יש לוודא שהשחקן והקבוצות קיימים.");
        }
    }

    /// <summary>מוחקת העברה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="transferId">מספר ההעברה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto DeleteTransfer(string sessionToken, int transferId)
    {
        var denial = CycleFourAccessError(sessionToken);
        if (denial is not null) return Failure(denial);
        if (transferId <= 0) return Failure("יש לבחור העברה קיימת.");

        try
        {
            return _transfers.Delete(transferId)
                ? Success("ההעברה נמחקה.")
                : Failure("ההעברה לא נמצאה.");
        }
        catch (OleDbException)
        {
            return Failure("לא ניתן למחוק את ההעברה ממסד Access.");
        }
    }

    /// <summary>מחזירה את הסטטיסטיקות.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת הסטטיסטיקות, או הודעת שגיאה.</returns>
    public PlayerStatisticsResponseDto GetPlayerStatistics(string sessionToken)
    {
        var denial = CycleFourAccessError(sessionToken);
        if (denial is not null) return new PlayerStatisticsResponseDto { Message = denial };

        try
        {
            return new PlayerStatisticsResponseDto
            {
                Succeeded = true,
                Message = "סטטיסטיקות המשחק נטענו.",
                Statistics = _statistics.GetStatistics()
            };
        }
        catch (OleDbException)
        {
            return new PlayerStatisticsResponseDto { Message = "לא ניתן לטעון את הסטטיסטיקות ממסד Access." };
        }
    }

    /// <summary>שומרת סטטיסטיקה. בודקת שהמספרים אינם שליליים ושהדירוג בין 0 ל־100.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="statistic">פרטי הסטטיסטיקה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto SavePlayerStatistic(string sessionToken, PlayerStatisticDto statistic)
    {
        // קודם הרשאה (authorization), גם אם הכפתור במסך מוסתר.
        var denial = CycleFourAccessError(sessionToken);
        if (denial is not null) return Failure(denial);
        // אחר כך בדיקת תקינות (validation): נבחרו שחקן ומשחק, והמספרים בטווח.
        if (statistic is null || statistic.StatisticId < 0 || statistic.PlayerId <= 0 || statistic.MatchId <= 0)
            return Failure("יש לבחור שחקן ומשחק קיימים.");
        if (statistic.Goals is < 0 or > short.MaxValue ||
            statistic.Assists is < 0 or > short.MaxValue ||
            statistic.MinutesPlayed is < 0 or > short.MaxValue ||
            !float.IsFinite(statistic.Rating) || statistic.Rating is < 0 or > 100)
            return Failure("יש להזין מספרים בין 0 ל־32767 ודירוג בין 0 ל־100.");

        try
        {
            return _statistics.Save(statistic)
                ? Success(statistic.StatisticId == 0 ? "הסטטיסטיקה נוספה ונשמרה." : "הסטטיסטיקה עודכנה ונשמרה.")
                : Failure("הסטטיסטיקה לא נמצאה.");
        }
        catch (OleDbException)
        {
            return Failure("הסטטיסטיקה לא נשמרה. יש לוודא שהשחקן והמשחק קיימים.");
        }
    }

    /// <summary>מוחקת סטטיסטיקה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="statisticId">מספר הסטטיסטיקה.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto DeletePlayerStatistic(string sessionToken, int statisticId)
    {
        var denial = CycleFourAccessError(sessionToken);
        if (denial is not null) return Failure(denial);
        if (statisticId <= 0) return Failure("יש לבחור סטטיסטיקה קיימת.");

        try
        {
            return _statistics.Delete(statisticId)
                ? Success("הסטטיסטיקה נמחקה.")
                : Failure("הסטטיסטיקה לא נמצאה.");
        }
        catch (OleDbException)
        {
            return Failure("לא ניתן למחוק את הסטטיסטיקה ממסד Access.");
        }
    }

    /// <summary>בדיקת הרשאה (authorization). לא מחובר = 401, מחובר שאינו מאמן = 403, מאמן = null (מותר).</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    /// <returns>הודעת שגיאה, או null אם הכול תקין.</returns>
    private string? CycleFourAccessError(string token)
    {
        HttpStatusCode status;
        string explanation;
        if (!TryGetAuthenticatedUser(token, out var user))
        {
            status = HttpStatusCode.Unauthorized;
            explanation = "נדרשת התחברות פעילה.";
        }
        else if (user.Role == "Manager")
        {
            return null;
        }
        else
        {
            status = HttpStatusCode.Forbidden;
            explanation = "רק מנהל קבוצות רשאי לנהל העברות וסטטיסטיקות.";
        }

        SetAccessDenial(status);
        return $"{(int)status} {status} · {explanation}";
    }
}

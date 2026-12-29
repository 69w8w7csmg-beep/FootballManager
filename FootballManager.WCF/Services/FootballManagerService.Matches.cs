// מטרה: החלק של השרת שמטפל במשחקים ובתוצאות.
// מי משתמש: MatchesWindow ב־WPF, האתר והאפליקציה, דרך IFootballManagerService.
// פעולות: GetMatches, SaveMatch, DeleteMatch ובדיקת הרשאה.
// תלויות: AccessMatchRepository וזיהוי Session.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// - מפתח זר (Foreign Key) = עמודה שמצביעה על רשומה בטבלה אחרת. המסד לא מרשה להצביע על רשומה שלא קיימת.
// - חריגה (exception) = שגיאה בזמן ריצה. try מנסה, catch מטפל בשגיאה, finally רץ תמיד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using System.Net;
using CoreWCF;
using CoreWCF.Channels;
using FootballManager.Contracts;

namespace FootballManager.WCF.Services;

/// <summary>מחלקה חלקית (partial): ההמשך של FootballManagerService: המשחקים והתוצאות.</summary>
public sealed partial class FootballManagerService
{
    /// <summary>מחזירה משחקים. שחקן ומאמן יכולים לצפות.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="matchDate">התאריך לסינון, או null לכל התאריכים.</param>
    public MatchesResponseDto GetMatches(string sessionToken, string searchText, DateTime? matchDate)
    {
        var denial = MatchAccessError(sessionToken, write: false);
        if (denial != null) return new MatchesResponseDto { Message = denial };
        if (matchDate?.Year < 100 || searchText?.Length > 255)
            return new MatchesResponseDto { Message = "מסנן התאריך או שם הקבוצה אינו תקין." };

        return new MatchesResponseDto { Succeeded = true, Matches = _matches.GetMatches(searchText, matchDate) };
    }

    /// <summary>שומרת משחק ותוצאה. מאמן בלבד. בודקת ששתי הקבוצות שונות והתוצאה תקינה.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="match">פרטי המשחק: תאריך, שתי הקבוצות והשערים.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto SaveMatch(string sessionToken, MatchDto match)
    {
        var denial = MatchAccessError(sessionToken, write: true);
        if (denial != null) return Failure(denial);
        if (match is null || match.MatchId < 0 || match.HomeTeamId <= 0 || match.AwayTeamId <= 0 ||
            match.HomeTeamId == match.AwayTeamId)
            return Failure("יש לבחור שתי קבוצות שונות שקיימות במערכת.");
        if (match.MatchDate.Year < 100 || match.HomeScore is < 0 or > short.MaxValue ||
            match.AwayScore is < 0 or > short.MaxValue)
            return Failure("יש להזין תאריך תקין ותוצאה בין 0 ל־32767 לכל קבוצה.");

        try
        {
            return _matches.Save(match)
                ? Success(match.MatchId == 0 ? "המשחק נוסף ונשמר." : "פרטי המשחק והתוצאה נשמרו.")
                : Failure("המשחק לא נמצא.");
        }
        catch (OleDbException)
        {
            return Failure("המשחק לא נשמר. יש לוודא ששתי הקבוצות קיימות ולנסות שוב.");
        }
    }

    /// <summary>מוחקת משחק. מאמן בלבד.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="matchId">מספר המשחק.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public OperationResultDto DeleteMatch(string sessionToken, int matchId)
    {
        var denial = MatchAccessError(sessionToken, write: true);
        if (denial != null) return Failure(denial);
        if (matchId <= 0) return Failure("יש לבחור משחק קיים.");
        try
        {
            return _matches.Delete(matchId) ? Success("המשחק נמחק.") : Failure("המשחק לא נמצא.");
        }
        // חריגה מהמסד: המפתח הזר חסם את המחיקה, כי יש סטטיסטיקה שמקושרת למשחק.
        catch (OleDbException)
        {
            return Failure("המשחק לא נמחק. לא ניתן למחוק משחק המקושר לסטטיסטיקה של שחקן.");
        }
    }

    /// <summary>בדיקת הרשאה (authorization). צפייה: שחקן או מאמן. שינוי (write): מאמן בלבד. מחזירה null אם מותר.</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    /// <returns>הודעת שגיאה, או null אם הכול תקין.</returns>
    private string? MatchAccessError(string token, bool write)
    {
        HttpStatusCode status;
        string explanation;
        if (!TryGetAuthenticatedUser(token, out var user))
        {
            status = HttpStatusCode.Unauthorized;
            explanation = "נדרשת התחברות פעילה.";
        }
        else if (user.Role == "Manager" || (!write && user.Role == "Player"))
        {
            return null;
        }
        else
        {
            status = HttpStatusCode.Forbidden;
            explanation = "לחשבון זה אין הרשאה לפעולה.";
        }

        SetAccessDenial(status);
        return $"{(int)status} {status} · {explanation}";
    }
}

// מטרה: החלק של השרת שמנתח שחקן מהמסד בעזרת AI. רק שחקן יכול להשתמש בו.
// מי משתמש: AiScoutViewModel ב־WPF.
// פעולות: AnalyzePlayerAsync ובדיקת הרשאת הסקאוט.
// תלויות: AccessFootballRepository ו־PlayerAnalysisProvider.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - פולימורפיזם (polymorphism) = קוראים לאותה פעולה, וכל מחלקה יורשת מבצעת אותה בדרך שלה.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - חריגה (exception) = שגיאה בזמן ריצה. try מנסה, catch מטפל בשגיאה, finally רץ תמיד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using System.Net;
using CoreWCF;
using CoreWCF.Channels;
using FootballManager.Contracts;

namespace FootballManager.WCF.Services;

/// <summary>מחלקה חלקית (partial): ההמשך של FootballManagerService: ניתוח שחקן בעזרת AI.</summary>
public sealed partial class FootballManagerService
{
    // הספק שמנתח. הטיפוס הוא המחלקה המופשטת, ובפועל יש כאן עצם של Gemini (פולימורפיזם).
    private readonly PlayerAnalysisProvider _playerAnalysis;

    /// <summary>בודקת הרשאה, מביאה את השחקן מהמסד, שולחת אותו ל־AI ומחזירה את הניתוח.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>הניתוח, או הודעת שגיאה.</returns>
    public async Task<PlayerAnalysisResponseDto> AnalyzePlayerAsync(string sessionToken, int playerId)
    {
        var denial = AiScoutAccessError(sessionToken);
        if (denial is not null)
        {
            return new PlayerAnalysisResponseDto { Message = denial };
        }

        if (playerId <= 0)
        {
            return new PlayerAnalysisResponseDto { Message = "יש לבחור שחקן קיים לניתוח." };
        }

        try
        {
            var player = _football.FindPlayer(playerId);
            if (player is null)
            {
                return new PlayerAnalysisResponseDto { Message = "השחקן שנבחר לא נמצא." };
            }

            // הספק מקבל רק PlayerDto. אין לו גישה למסד או לפרטי המשתמש.
            var analysis = await _playerAnalysis.AnalyzePlayerAsync(player);
            return new PlayerAnalysisResponseDto
            {
                Succeeded = true,
                Message = "ניתוח השחקן הושלם.",
                PlayerName = $"{player.FirstName} {player.LastName}",
                Analysis = analysis
            };
        }
        // כל סוג של תקלה מקבל הודעה משלו, והשרת ממשיך לעבוד.
        catch (PlayerAnalysisProviderException exception)
        {
            return new PlayerAnalysisResponseDto { Message = exception.Message };
        }
        catch (OperationCanceledException)
        {
            return new PlayerAnalysisResponseDto { Message = "הניתוח ארך זמן רב מדי. בדוק את החיבור ונסה שוב." };
        }
        catch (HttpRequestException)
        {
            return new PlayerAnalysisResponseDto { Message = "לא ניתן להתחבר לשירות הניתוח כרגע. בדוק את החיבור ונסה שוב." };
        }
        catch (OleDbException)
        {
            return new PlayerAnalysisResponseDto { Message = "לא ניתן לטעון את פרטי השחקן ממסד Access." };
        }
    }

    /// <summary>בדיקת הרשאה (authorization). לא מחובר = 401, מחובר שאינו שחקן = 403, שחקן = null (מותר).</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    /// <returns>הודעת שגיאה, או null אם מותר.</returns>
    private string? AiScoutAccessError(string token)
    {
        HttpStatusCode status;
        string explanation;
        if (!TryGetAuthenticatedUser(token, out var user))
        {
            status = HttpStatusCode.Unauthorized;
            explanation = "נדרשת התחברות כשחקן.";
        }
        else if (user.Role == "Player")
        {
            return null;
        }
        else
        {
            status = HttpStatusCode.Forbidden;
            explanation = "רק משתמש Player רשאי להשתמש בניתוח AI.";
        }

        SetAccessDenial(status);
        return $"{(int)status} {status} · {explanation}";
    }
}

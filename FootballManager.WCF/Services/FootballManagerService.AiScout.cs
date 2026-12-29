// מה הקובץ עושה: החלק של השרת שמנתח שחקן מהמסד בעזרת AI. רק שחקן יכול להשתמש בו.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מי משתמש בו: AiScoutViewModel ב־WPF.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using System.Net;
using CoreWCF;
using CoreWCF.Channels;
using FootballManager.Contracts;

namespace FootballManager.WCF.Services;

/// <summary>המשך של מחלקת השרת. partial = אותה מחלקה בכמה קבצים.</summary>
public sealed partial class FootballManagerService
{
    // הספק שמנתח. הטיפוס הוא המחלקה המופשטת, ובפועל זה Gemini.
    private readonly PlayerAnalysisProvider _playerAnalysis;

    /// <summary>בודקת הרשאה, מביאה את השחקן מהמסד, שולחת אותו ל־AI ומחזירה את הניתוח.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>תשובת ניתוח או הודעת כשל ידידותית.</returns>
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

            // הספק מקבל DTO ציבורי בלבד, ולא מקבל גישה ישירה למסד או לפרטי חשבון.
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

    /// <summary>בודקת הרשאה. לא מחובר = 401, מחובר שאינו שחקן = 403, שחקן = null (מותר).</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    /// <returns>הודעת דחייה אם המשתמש אינו מורשה, או null אם הוא Player פעיל.</returns>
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

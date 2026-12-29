// מטרה: החלק של השרת שמטפל בצ׳אט עם ה־AI. רק שחקן יכול להשתמש בו.
// מי משתמש: AiChatWindow ב־WPF.
// פעולות: ChatAsync, איפוס ובדיקת שם לפני הוספה.
// תלויות: AiChatHistoryStore, GeminiChatProvider ו־AccessFootballRepository.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - הנחיה (prompt) = הטקסט ששולחים ל־AI: מה לעשות ועם אילו נתונים.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - מנעול (SemaphoreSlim) = נותן רק לפעולה אחת להיכנס בכל רגע, כדי ששתי בקשות לא יפריעו זו לזו.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using System.Net;
using FootballManager.Contracts;

namespace FootballManager.WCF.Services;

/// <summary>מחלקה חלקית (partial): ההמשך של FootballManagerService: הצ׳אט עם ה־AI.</summary>
public sealed partial class FootballManagerService
{
    // החיבור ל־AI.
    private readonly GeminiChatProvider _geminiChat;
    // השיחות השמורות.
    private readonly AiChatHistoryStore _chatHistory;

    /// <summary>מקבלת שאלה, שולחת ל־AI ומחזירה תשובה. אם המשתמש ביקש להוסיף שחקן למועדפים, השרת מוסיף אותו.</summary>
    public async Task<AiChatResponseDto> ChatAsync(AiChatRequestDto request)
    {
        // לא מחובר: 401. מחובר שאינו שחקן: 403. שאלה קצרה או ארוכה מדי: 400.
        if (request is null || !TryGetAuthenticatedUser(request.SessionToken, out var user))
        {
            SetAccessDenial(HttpStatusCode.Unauthorized);
            return new AiChatResponseDto { Message = "401 Unauthorized · נדרשת התחברות כשחקן." };
        }
        if (user.Role != "Player")
        {
            SetAccessDenial(HttpStatusCode.Forbidden);
            return new AiChatResponseDto { Message = "403 Forbidden · הצ'אט זמין לשחקן בלבד." };
        }
        var question = request.Question?.Trim() ?? string.Empty;
        if ((!request.ResetHistory || question.Length > 0) && (question.Length < 3 || question.Length > 1000))
        {
            SetAccessDenial(HttpStatusCode.BadRequest);
            return new AiChatResponseDto { Message = "400 Bad Request · יש להזין שאלה באורך 3 עד 1000 תווים." };
        }

        // מחכים שהשאלה הקודמת של אותו משתמש תסתיים.
        var conversation = _chatHistory.ForUser(user.UserId);
        await conversation.Gate.WaitAsync();
        try
        {
            // בקשה למחוק את השיחה.
            if (request.ResetHistory && question.Length == 0)
            {
                conversation.Turns.Clear();
                return new AiChatResponseDto { Succeeded = true, Message = "היסטוריית השיחה אופסה." };
            }
            try
            {
                // נותנים ל־AI את רשימת השחקנים מהמסד, כדי שלא ימציא שמות.
                var players = _football.GetPlayers(string.Empty, string.Empty, 0, 100);
                var favorites = _football.GetFavorites(user.UserId);
                var history = request.ResetHistory ? [] : conversation.Turns.ToList();
                var result = await _geminiChat.AskAsync(question, history, players, favorites);
                var addedId = 0;
                // השרת לא סומך על ה־AI. הוא בודק בעצמו איזה שחקן הוזכר בשאלה או בתשובה הקודמת.
                var mentionedPlayers = FindMentionedPlayers(players, question);
                if (mentionedPlayers.Count == 0 && history.LastOrDefault(turn => !turn.IsUser) is { } previousReply)
                    mentionedPlayers = FindMentionedPlayers(players, previousReply.Text);
                var asksToAdd = question.Contains("מועדפ", StringComparison.OrdinalIgnoreCase) &&
                    new[] { "הוסף", "תוסיף", "להוסיף", "הוסיפ" }.Any(word => question.Contains(word, StringComparison.Ordinal));
                // מוסיפים רק אם: המשתמש ביקש, הוזכר שחקן אחד בלבד, זה אותו שחקן, והוא עוד לא במועדפים.
                if (result.FavoritePlayerId > 0 &&
                    asksToAdd &&
                    mentionedPlayers.Count == 1 && mentionedPlayers[0].PlayerId == result.FavoritePlayerId &&
                    favorites.All(p => p.PlayerId != result.FavoritePlayerId))
                {
                    _football.AddFavorite(user.UserId, result.FavoritePlayerId);
                    addedId = result.FavoritePlayerId;
                }
                if (request.ResetHistory) conversation.Turns.Clear();
                conversation.Turns.Add(new AiChatTurn(true, question));
                conversation.Turns.Add(new AiChatTurn(false, result.Answer));
                // שומרים רק את 20 ההודעות האחרונות.
                if (conversation.Turns.Count > 20) conversation.Turns.RemoveRange(0, conversation.Turns.Count - 20);
                return new AiChatResponseDto
                {
                    Succeeded = true, Message = addedId > 0
                        ? $"{mentionedPlayers[0].FirstName} {mentionedPlayers[0].LastName} נוסף למועדפים."
                        : "התשובה התקבלה. רשימת המועדפים לא השתנתה.",
                    Answer = result.Answer, AddedFavoritePlayerId = addedId
                };
            }
            catch (GeminiChatException exception)
            {
                SetAccessDenial(exception.Status);
                return new AiChatResponseDto { Message = $"{(int)exception.Status} {exception.Status} · {exception.Message}" };
            }
            catch (OleDbException)
            {
                SetAccessDenial(HttpStatusCode.ServiceUnavailable);
                return new AiChatResponseDto { Message = "503 Service Unavailable · מסד הנתונים אינו זמין כרגע." };
            }
        }
        // משחררים את המנעול גם אם הייתה שגיאה.
        finally { conversation.Gate.Release(); }
    }

    /// <summary>מוצאת אילו שחקנים מוזכרים בטקסט לפי השם המלא.</summary>
    /// <param name="players">כל השחקנים מהמסד.</param>
    private static List<PlayerDto> FindMentionedPlayers(IEnumerable<PlayerDto> players, string text) =>
        players.Where(player => text.Contains($"{player.FirstName} {player.LastName}",
            StringComparison.OrdinalIgnoreCase)).ToList();
}

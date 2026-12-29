// מטרה: הפעולות של „המועדפים שלי”: טעינה, הוספה והסרה.
// מי משתמש: MainWindow, בלשונית המועדפים.
// פעולות: LoadAsync, AddAsync ו־RemoveAsync.
// תלויות: WcfServiceClient ואסימון מהחשבון.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מושגים שחובה לדעת בקובץ הזה:
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - Delegate = משתנה שמחזיק פעולה, וכך מעבירים פעולה כפרמטר. Func מחזיר ערך, ו־Action לא מחזיר.
// - גנריות (generics) = האות T בסוגריים משולשים אומרת שאותו קוד מתאים לכל סוג של נתון.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.ServiceModel;
using FootballManager.Contracts;
using FootballManager.WPF.Services;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של המועדפים. מקבל את החיבור לשרת.</summary>
public sealed class FavoritesViewModel(WcfServiceClient service)
{
    /// <summary>מביאה את המועדפים של המשתמש המחובר.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    public Task<PlayersResponseDto> LoadAsync(string sessionToken) =>
        ThroughServiceAsync(() => service.GetMyFavoritesAsync(sessionToken),
            () => new PlayersResponseDto { Message = "לא ניתן לטעון מועדפים. בדוק שהשרת פועל." });

    /// <summary>מוסיפה שחקן למועדפים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="player">השחקן שנבחר.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> AddAsync(string sessionToken, PlayerDto player) =>
        ThroughServiceAsync(() => service.AddFavoriteAsync(sessionToken, player.PlayerId),
            () => new OperationResultDto { Message = "לא ניתן להוסיף מועדף. בדוק שהשרת פועל." });

    /// <summary>מסירה שחקן מהמועדפים.</summary>
    /// <param name="sessionToken">האסימון של המשתמש המחובר.</param>
    /// <param name="player">השחקן שנבחר.</param>
    /// <returns>האם הפעולה הצליחה, והודעה להצגה.</returns>
    public Task<OperationResultDto> RemoveAsync(string sessionToken, PlayerDto player) =>
        ThroughServiceAsync(() => service.RemoveFavoriteAsync(sessionToken, player.PlayerId),
            () => new OperationResultDto { Message = "לא ניתן להסיר מועדף. בדוק שהשרת פועל." });

    /// <summary>פעולת עזר: מנסה לפנות לשרת, ואם אין חיבור מחזירה הודעה במקום לקרוס.
    /// action ו־onFailure הם Delegates: פעולות שמגיעות כפרמטר. T היא גנריות: מתאים לכל סוג תשובה.</summary>
    /// <param name="action">Delegate: הפעולה שפונה לשרת.</param>
    /// <param name="onFailure">מה להחזיר אם השרת לא ענה.</param>
    private static async Task<T> ThroughServiceAsync<T>(Func<Task<T>> action, Func<T> onFailure)
    {
        try { return await action(); }
        catch (Exception error) when (error is CommunicationException or TimeoutException)
        {
            return onFailure();
        }
    }
}

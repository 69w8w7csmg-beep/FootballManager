// מטרה: הנתונים והפעולות של מסך הסקאוט: בחירת שחקן וקבלת ניתוח AI.
// מי משתמש: AiScoutWindow, דרך Binding.
// פעולות: LoadPlayersAsync ו־AnalyzeSelectedPlayerAsync.
// תלויות: ViewModelBase, WcfServiceClient ו־AccountSessionViewModel.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מושגים שחובה לדעת בקובץ הזה:
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - קישור נתונים (Data Binding) = חיבור בין פקד למאפיין ב־ViewModel. כשהמאפיין משתנה, המסך מתעדכן.
// - ObservableCollection = רשימה שמודיעה למסך לבד כשמוסיפים או מסירים פריט.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - חריגה (exception) = שגיאה בזמן ריצה. try מנסה, catch מטפל בשגיאה, finally רץ תמיד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Collections.ObjectModel;
using FootballManager.Contracts;
using FootballManager.WPF.Services;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של מסך הסקאוט. יורש מ־ViewModelBase. מחזיק את הנתונים והפעולות, ולא מכיר את הפקדים שבמסך.</summary>
public sealed class AiScoutViewModel : ViewModelBase
{
    // החיבור לשרת.
    private readonly WcfServiceClient _serviceClient;
    // פרטי המשתמש המחובר.
    private readonly AccountSessionViewModel _session;
    // השדות הבאים שומרים את הערכים. המסך קורא אותם דרך המאפיינים שלמטה.
    private PlayerDto? _selectedPlayer;
    // טקסט הניתוח.
    private string _analysisText = string.Empty;
    // הודעת המצב.
    private string _statusText = "טוען שחקנים…";
    // true בזמן שמחכים לשרת.
    private bool _isBusy;

    /// <summary>פעולה בונה (constructor): מקבלת את החיבור לשרת ואת פרטי המשתמש ושומרת אותם. היא לא יוצרת אותם בעצמה (הזרקת תלויות).</summary>
    /// <param name="serviceClient">החיבור לשרת.</param>
    /// <param name="session">פרטי המשתמש המחובר.</param>
    public AiScoutViewModel(WcfServiceClient serviceClient, AccountSessionViewModel session)
    {
        _serviceClient = serviceClient;
        _session = session;
    }

    /// <summary>רשימת השחקנים שהמסך מקושר אליה. ObservableCollection מודיע למסך לבד כשמוסיפים שחקן.</summary>
    public ObservableCollection<PlayerDto> Players { get; } = [];

    /// <summary>השחקן שנבחר. מקושר ל־ComboBox ב־Binding. כשבוחרים שחקן אחר, ה־set מוחק את הניתוח הקודם ומודיע למסך.</summary>
    public PlayerDto? SelectedPlayer
    {
        get => _selectedPlayer;
        set
        {
            if (ReferenceEquals(_selectedPlayer, value)) return;
            _selectedPlayer = value;
            AnalysisText = string.Empty;
            OnPropertyChanged();
        }
    }

    /// <summary>הניתוח שחזר מה־AI.</summary>
    public string AnalysisText
    {
        get => _analysisText;
        private set { _analysisText = value; OnPropertyChanged(); }
    }

    /// <summary>הודעה למשתמש: טוען, הצליח או נכשל.</summary>
    public string StatusText
    {
        get => _statusText;
        private set { _statusText = value; OnPropertyChanged(); }
    }

    /// <summary>אומר למסך שיש בקשה פעילה.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set { _isBusy = value; OnPropertyChanged(); }
    }

    /// <summary>מביאה מהשרת את רשימת השחקנים ובוחרת את הראשון. await מחכה לתשובה בלי לתקוע את החלון.</summary>
    public async Task LoadPlayersAsync()
    {
        try
        {
            var response = await _serviceClient.GetPlayersAsync();
            Players.Clear();
            if (response.Succeeded)
            {
                foreach (var player in response.Players) Players.Add(player);
                SelectedPlayer = Players.FirstOrDefault();
                StatusText = Players.Count > 0 ? "בחר שחקן לניתוח." : "לא נמצאו שחקנים במסד.";
            }
            else
            {
                StatusText = response.Message;
            }
        }
        catch (Exception)
        {
            StatusText = "לא ניתן לטעון שחקנים. בדוק ששירות WCF ומסד Access פועלים.";
        }
    }

    /// <summary>שולחת לשרת את מספר השחקן ומציגה את הניתוח שחזר. השרת הוא זה שפונה ל־Gemini, לא הלקוח.</summary>
    public async Task AnalyzeSelectedPlayerAsync()
    {
        // אם כבר יש בקשה פעילה, לא שולחים עוד אחת.
        if (IsBusy) return;
        if (SelectedPlayer is null)
        {
            StatusText = "יש לבחור שחקן לפני הניתוח.";
            return;
        }

        IsBusy = true;
        AnalysisText = string.Empty;
        StatusText = "שולח בקשת ניתוח לשרת…";
        try
        {
            // שולחים אסימון ומספר שחקן. השרת בודק את התפקיד לפני שהוא מפעיל את ה־AI.
            var response = await _serviceClient.AnalyzePlayerAsync(_session.SessionToken, SelectedPlayer.PlayerId);
            StatusText = response.Message;
            AnalysisText = response.Succeeded ? response.Analysis : string.Empty;
        }
        catch (Exception)
        {
            StatusText = "לא ניתן לקבל ניתוח כרגע. בדוק את שירות WCF, הגדרות השרת והחיבור.";
        }
        // finally רץ תמיד, גם אם הייתה חריגה, ולכן הכפתור לא נשאר נעול.
        finally
        {
            IsBusy = false;
        }
    }


}

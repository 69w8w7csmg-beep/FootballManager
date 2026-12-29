// מה הקובץ עושה: הנתונים והפעולות של מסך הסקאוט: בחירת שחקן וקבלת ניתוח AI.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מי משתמש בו: AiScoutWindow, דרך Binding.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Collections.ObjectModel;
using FootballManager.Contracts;
using FootballManager.WPF.Services;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של מסך הסקאוט. לא מכיר את העיצוב, רק את הנתונים.</summary>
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

    /// <summary>מקבל מהחלון את החיבור לשרת ואת פרטי המשתמש.</summary>
    /// <param name="serviceClient">החיבור לשרת.</param>
    /// <param name="session">פרטי המשתמש המחובר.</param>
    public AiScoutViewModel(WcfServiceClient serviceClient, AccountSessionViewModel session)
    {
        _serviceClient = serviceClient;
        _session = session;
    }

    /// <summary>רשימת השחקנים. ObservableCollection מעדכן את המסך לבד כשמוסיפים שורה.</summary>
    public ObservableCollection<PlayerDto> Players { get; } = [];

    /// <summary>השחקן שנבחר ברשימה. כשבוחרים שחקן אחר, הניתוח הקודם נמחק מהמסך.</summary>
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

    /// <summary>מביאה מהשרת את רשימת השחקנים ובוחרת את הראשון.
    /// async ו־await מאפשרים לחכות לשרת בלי שהחלון ייתקע.</summary>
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
        // finally רץ תמיד, גם אם הייתה שגיאה, ולכן הכפתור לא נשאר נעול.
        finally
        {
            IsBusy = false;
        }
    }


}

// מה הקובץ עושה: הנתונים והפעולות של חלון המשחקים: חיפוש, הוספה, עריכה ומחיקה.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מי משתמש בו: MatchesWindow, דרך Binding. זו דוגמה טובה ל־MVVM בפרויקט.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows.Input;
using System.Runtime.CompilerServices;
using FootballManager.Contracts;
using FootballManager.WPF.Services;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של חלון המשחקים. המסך מציג את מה שיש כאן, והכפתורים מפעילים את הפקודות שכאן.</summary>
public sealed class MatchesViewModel : ViewModelBase
{
    // החיבור לשרת.
    private readonly WcfServiceClient _service;
    // אסימון הכניסה. נשלח בכל בקשה.
    private readonly string _token;
    // Delegate: פעולה ששואלת „למחוק?” ומחזירה כן או לא. החלון הוא זה שנותן אותה.
    private readonly Func<string, bool> _confirmDelete;
    // השדות הפרטיים הבאים שומרים את הערכים של המסך.
    private IReadOnlyList<MatchDto> _matches = [];
    // הקבוצות לרשימות הנפתחות.
    private IReadOnlyList<TeamDto> _teams = [];
    // המשחק שנבחר בטבלה. null אומר „משחק חדש”.
    private MatchDto? _selectedMatch;
    // מספרי הקבוצות שנבחרו.
    private int _homeTeamId, _awayTeamId;
    // התאריך שנבחר.
    private DateTime? _matchDate = DateTime.Today;
    // התוצאה נשמרת כטקסט, כי כך היא מוקלדת. לפני השמירה הופכים אותה למספר.
    private string _homeScore = "0", _awayScore = "0", _status = "";
    // true בזמן שמחכים לשרת.
    private bool _busy;

    // המאמן רואה את טופס העריכה.
    public bool IsManager { get; }
    // השחקן רואה רק כפתור בדיקת הרשאה.
    public bool IsPlayer { get; }
    // השם והתפקיד שמופיעים בראש החלון.
    public string AccountLabel { get; }
    // false בזמן טעינה, ואז הפקדים במסך ננעלים.
    public bool Ready => !_busy;
    // הטקסט בשדה החיפוש.
    public string SearchText { get; set; } = "";
    // התאריך שמסננים לפיו.
    public DateTime? FilterDate { get; set; }
    // כותרת הטופס: „משחק חדש” או „עריכת משחק”.
    public string EditorTitle => SelectedMatch is null ? "משחק חדש" : $"עריכת משחק {SelectedMatch.MatchId}";
    // קבוצת הבית שנבחרה. Set שומר את הערך ומעדכן את המסך.
    public int HomeTeamId { get => _homeTeamId; set => Set(ref _homeTeamId, value); }
    // קבוצת החוץ שנבחרה.
    public int AwayTeamId { get => _awayTeamId; set => Set(ref _awayTeamId, value); }
    // תאריך המשחק.
    public DateTime? MatchDate { get => _matchDate; set => Set(ref _matchDate, value); }
    // שערי קבוצת הבית.
    public string HomeScore { get => _homeScore; set => Set(ref _homeScore, value); }
    // שערי קבוצת החוץ.
    public string AwayScore { get => _awayScore; set => Set(ref _awayScore, value); }
    // ההודעה שבתחתית החלון.
    public string Status { get => _status; private set => Set(ref _status, value); }
    // המשחקים שמוצגים בטבלה.
    public IReadOnlyList<MatchDto> Matches { get => _matches; private set => Set(ref _matches, value); }
    // הקבוצות שמוצגות ברשימות.
    public IReadOnlyList<TeamDto> Teams { get => _teams; private set => Set(ref _teams, value); }
    /// <summary>השורה שנבחרה בטבלה. כשהיא משתנה, הטופס מתמלא בפרטים שלה.</summary>
    public MatchDto? SelectedMatch
    {
        get => _selectedMatch;
        set
        {
            if (Set(ref _selectedMatch, value)) PopulateEditor();
        }
    }
    // הפקודות שהכפתורים מפעילים. Command מחבר כפתור לפעולה בלי קוד בחלון.
    // Refresh = חיפוש ורענון.
    public ICommand Refresh { get; }
    // ניקוי החיפוש.
    public ICommand ClearFilters { get; }
    // התחלת משחק חדש.
    public ICommand New { get; }
    // שמירת המשחק.
    public ICommand Save { get; }
    // מחיקת המשחק.
    public ICommand Delete { get; }
    // ניסיון שמירה של שחקן, כדי להראות שהשרת חוסם אותו.
    public ICommand TrySaveResult { get; }

    /// <summary>מקבל את החיבור, את המשתמש ואת פעולת האישור, ומחבר כל פקודה לפעולה שלה.</summary>
    public MatchesViewModel(WcfServiceClient service, AccountSessionViewModel session, Func<string, bool> confirmDelete)
    {
        _service = service;
        _token = session.SessionToken;
        _confirmDelete = confirmDelete;
        IsManager = session.Role == "Manager";
        IsPlayer = session.Role == "Player";
        AccountLabel = $"{session.Username}  ·  {(IsManager ? "מאמן" : "שחקן")}";
        Refresh = Action(async () => { await LoadMatchesAsync(SelectedMatch?.MatchId); });
        ClearFilters = Action(async () =>
        {
            SearchText = "";
            FilterDate = null;
            OnPropertyChanged(nameof(SearchText));
            OnPropertyChanged(nameof(FilterDate));
            await LoadMatchesAsync(SelectedMatch?.MatchId);
        });
        New = Action(() =>
        {
            SelectedMatch = null;
            PopulateEditor();
            Status = "בחרו קבוצות ותאריך והזינו את התוצאה.";
            return Task.CompletedTask;
        }, () => IsManager);
        // התנאי השני קובע מתי הכפתור פעיל. כאן: רק כשהמשתמש הוא מאמן.
        Save = Action(SaveAsync, () => IsManager);
        Delete = Action(DeleteAsync, () => IsManager && SelectedMatch != null);
        TrySaveResult = Action(TrySaveResultAsync, () => IsPlayer && SelectedMatch != null);
    }

    /// <summary>רצה כשהחלון נפתח. טוענת קבוצות (למאמן) ומשחקים.</summary>
    public Task InitializeAsync() => RunAsync(async () =>
    {
        if (IsManager)
        {
            var teams = await _service.GetTeamsAsync();
            if (!teams.Succeeded) { Status = teams.Message; return; }
            Teams = teams.Teams;
        }
        await LoadMatchesAsync(null);
    });

    /// <summary>יוצרת פקודה מפעולה ומתנאי „מתי מותר”.</summary>
    private ICommand Action(Func<Task> operation, Func<bool>? allowed = null) =>
        new MatchCommand(() => RunAsync(operation), () => Ready && (allowed?.Invoke() ?? true));

    /// <summary>עוטפת כל פעולה: נועלת את המסך, מפעילה, מציגה שגיאה אם יש, ופותחת את המסך חזרה.</summary>
    private async Task RunAsync(Func<Task> operation)
    {
        // מונע לחיצה כפולה.
        if (_busy) return;
        _busy = true;
        OnPropertyChanged(nameof(Ready));
        CommandManager.InvalidateRequerySuggested();
        try { await operation(); }
        catch (Exception ex) { Status = $"הפעולה לא הושלמה. {ex.GetBaseException().Message}"; }
        finally
        {
            _busy = false;
            OnPropertyChanged(nameof(Ready));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>מביאה את המשחקים מהשרת, מציגה אותם ובוחרת שורה.</summary>
    private async Task<bool> LoadMatchesAsync(int? selectId)
    {
        var result = await _service.GetMatchesAsync(_token, SearchText.Trim(), FilterDate?.Date);
        Matches = result.Succeeded ? result.Matches : [];
        SelectedMatch = Matches.FirstOrDefault(m => m.MatchId == selectId) ?? Matches.FirstOrDefault();
        if (SelectedMatch == null) PopulateEditor();
        Status = !result.Succeeded ? result.Message : Matches.Count == 0 ? "לא נמצאו משחקים." : $"נטענו {Matches.Count} משחקים.";
        return result.Succeeded;
    }

    /// <summary>ממלאת את הטופס לפי השורה שנבחרה. אם אין שורה, שמה ערכי התחלה.</summary>
    private void PopulateEditor()
    {
        HomeTeamId = SelectedMatch?.HomeTeamId ?? Teams.FirstOrDefault()?.TeamId ?? 0;
        AwayTeamId = SelectedMatch?.AwayTeamId ?? Teams.Skip(1).FirstOrDefault()?.TeamId ?? 0;
        MatchDate = SelectedMatch?.MatchDate.Date ?? DateTime.Today;
        HomeScore = SelectedMatch?.HomeScore.ToString() ?? "0";
        AwayScore = SelectedMatch?.AwayScore.ToString() ?? "0";
        OnPropertyChanged(nameof(EditorTitle));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>בודקת את הטופס, בונה MatchDto ושולחת לשרת לשמירה.</summary>
    private async Task SaveAsync()
    {
        // קבוצה לא יכולה לשחק נגד עצמה.
        if (HomeTeamId <= 0 || AwayTeamId <= 0 || HomeTeamId == AwayTeamId)
        {
            Status = "יש לבחור שתי קבוצות שונות.";
            return;
        }
        // TryParse מנסה להפוך טקסט למספר ולא קורס אם הוקלדו אותיות.
        if (MatchDate is null || !int.TryParse(HomeScore, out int home) || home < 0 ||
            !int.TryParse(AwayScore, out int away) || away < 0)
        {
            Status = "יש לבחור תאריך ולהזין לכל קבוצה מספר שערים שלם שאינו שלילי.";
            return;
        }
        var game = new MatchDto
        {
            // מספר 0 אומר לשרת „משחק חדש”. מספר אחר אומר „לעדכן”.
            MatchId = SelectedMatch?.MatchId ?? 0, HomeTeamId = HomeTeamId, AwayTeamId = AwayTeamId,
            MatchDate = MatchDate.Value.Date + (SelectedMatch?.MatchDate.TimeOfDay ?? TimeSpan.Zero),
            HomeScore = home, AwayScore = away
        };
        var result = await _service.SaveMatchAsync(_token, game);
        Status = result.Message;
        if (result.Succeeded && await LoadMatchesAsync(game.MatchId))
            Status = result.Message;
    }

    /// <summary>שואלת אם למחוק, ואם כן מוחקת את המשחק וטוענת את הרשימה מחדש.</summary>
    private async Task DeleteAsync()
    {
        if (SelectedMatch is not { } game || !_confirmDelete($"{game.HomeTeamName} מול {game.AwayTeamName} ({game.MatchDate:dd/MM/yyyy})"))
            return;
        var result = await _service.DeleteMatchAsync(_token, game.MatchId);
        Status = result.Message;
        if (result.Succeeded && await LoadMatchesAsync(null))
            Status = result.Message;
    }

    /// <summary>שולחת שמירה בתור שחקן. השרת אמור לענות 403, וכך רואים שההרשאה נבדקת בשרת.</summary>
    private async Task TrySaveResultAsync()
    {
        if (SelectedMatch is not { } game) return;
        var result = await _service.SaveMatchAsync(_token, game);
        Status = result.Message;
    }

    /// <summary>שומרת ערך חדש ומודיעה למסך, רק אם הערך באמת השתנה.</summary>
    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }
    /// <summary>מבצעת את שלב המערכת Changed באמצעות הנתונים שבפרמטרים וממשיכה את זרימת העבודה של המחלקה. נקראת בקוד מתוך Run Async, Populate Transfer Editor.</summary>
    /// <param name="name">טקסט שהפעולה משתמשת בו, כגון חיפוש, הודעה או ערך טופס.</param>

    /// <summary>מחלקה שהופכת פעולה רגילה לפקודה שכפתור יכול להפעיל (ICommand).</summary>
    private sealed class MatchCommand(Func<Task> execute, Func<bool> canExecute) : ICommand
    {
        // WPF משתמש באירוע הזה כדי לבדוק שוב אם הכפתור צריך להיות פעיל.
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
        /// <summary>עונה אם מותר ללחוץ על הכפתור עכשיו.</summary>
        public bool CanExecute(object? parameter) => canExecute();
        /// <summary>רצה כשלוחצים על הכפתור.</summary>
        public async void Execute(object? parameter) { if (CanExecute(parameter)) await execute(); }
    }
}

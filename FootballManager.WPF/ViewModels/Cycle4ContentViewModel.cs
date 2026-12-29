// מטרה: הנתונים והפעולות של חלון ההעברות והסטטיסטיקות.
// מי משתמש: Cycle4Window, דרך Binding.
// פעולות: RefreshTransfers, SaveTransfer ופקודות הסטטיסטיקות.
// תלויות: WcfServiceClient ו־AccountSessionViewModel.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מושגים שחובה לדעת בקובץ הזה:
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - ממשק (interface) = רשימה של פעולות בלי הקוד שלהן. מחלקה שמממשת את הממשק חייבת לכתוב את כולן.
// - קישור נתונים (Data Binding) = חיבור בין פקד למאפיין ב־ViewModel. כשהמאפיין משתנה, המסך מתעדכן.
// - INotifyPropertyChanged = ממשק שדרכו ה־ViewModel מודיע למסך שמאפיין השתנה.
// - ICommand = פעולה שכפתור מפעיל דרך Binding. CanExecute קובע אם הכפתור פעיל, ו־Execute מבצע.
// - Delegate = משתנה שמחזיק פעולה, וכך מעבירים פעולה כפרמטר. Func מחזיר ערך, ו־Action לא מחזיר.
// - LINQ = סינון וחיפוש ברשימות בתוך הקוד, עם פעולות כמו Where, Select ו־Any.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FootballManager.Contracts;
using FootballManager.WPF.Services;

namespace FootballManager.WPF.ViewModels;

/// <summary>ה־ViewModel של החלון. מממש בעצמו את INotifyPropertyChanged. יש בו שני חלקים דומים: העברות וסטטיסטיקות.</summary>
public sealed class Cycle4ContentViewModel : INotifyPropertyChanged
{
    // החיבור לשרת.
    private readonly WcfServiceClient _service;
    // אסימון הכניסה. נשלח בכל בקשה.
    private readonly string _token;
    // Delegate מסוג Func: פעולה ששואלת „למחוק?” ומחזירה כן או לא.
    private readonly Func<string, bool> _confirmDelete;
    // Delegate מסוג Action: פעולה שלא מחזירה ערך. שומרת ב־MainWindow את ההעברה האחרונה, בשביל בדיקת ההרשאה של שחקן.
    private readonly Action<TransferDto> _rememberTransfer;
    // השדות הפרטיים הבאים שומרים את הערכים של המסך.
    private IReadOnlyList<TransferDto> _transfers = [];
    // רשימת הסטטיסטיקות.
    private IReadOnlyList<PlayerStatisticDto> _statistics = [];
    // השחקנים לרשימות הנפתחות.
    private IReadOnlyList<PlayerDto> _players = [];
    // הקבוצות לרשימות הנפתחות.
    private IReadOnlyList<TeamDto> _teams = [];
    // המשחקים לרשימה הנפתחת.
    private IReadOnlyList<MatchOption> _matchOptions = [];
    // ההעברה שנבחרה. null אומר „חדשה”.
    private TransferDto? _selectedTransfer;
    // הסטטיסטיקה שנבחרה. null אומר „חדשה”.
    private PlayerStatisticDto? _selectedStatistic;
    // המספרים של מה שנבחר ברשימות הנפתחות.
    private int _transferPlayerId, _fromTeamId, _toTeamId, _statisticPlayerId, _statisticMatchId;
    // תאריך ההעברה.
    private DateTime? _transferDate = DateTime.Today;
    // ערכי הטופס כטקסט, כי כך הם מוקלדים. לפני השמירה הופכים אותם למספרים.
    private string _price = "0", _goals = "0", _assists = "0", _minutes = "90", _rating = "8.5", _status = "";
    // true בזמן שמחכים לשרת.
    private bool _busy;

    // האירוע שהמסך נרשם אליו דרך ה־Binding, כדי לדעת שמאפיין השתנה.
    public event PropertyChangedEventHandler? PropertyChanged;
    // שם המשתמש בראש החלון.
    public string AccountLabel { get; }
    // false בזמן טעינה. הפקדים מקושרים אליו עם IsEnabled, ולכן הם ננעלים.
    public bool Ready => !_busy;
    // השחקנים שמוצגים ברשימות.
    public IReadOnlyList<PlayerDto> Players { get => _players; private set => Set(ref _players, value); }
    // הקבוצות שמוצגות ברשימות.
    public IReadOnlyList<TeamDto> Teams { get => _teams; private set => Set(ref _teams, value); }
    // המשחקים שמוצגים ברשימה.
    public IReadOnlyList<MatchOption> MatchOptions { get => _matchOptions; private set => Set(ref _matchOptions, value); }
    // השורות בטבלת ההעברות.
    public IReadOnlyList<TransferDto> Transfers { get => _transfers; private set => Set(ref _transfers, value); }
    // השורות בטבלת הסטטיסטיקות.
    public IReadOnlyList<PlayerStatisticDto> Statistics { get => _statistics; private set => Set(ref _statistics, value); }
    // ההודעה שבתחתית החלון.
    public string Status { get => _status; private set => Set(ref _status, value); }
    // כותרת טופס ההעברה: חדשה או עריכה.
    public string TransferEditorTitle => SelectedTransfer is null ? "העברה חדשה" : $"עריכת העברה {SelectedTransfer.TransferId}";
    // כותרת טופס הסטטיסטיקה: חדשה או עריכה.
    public string StatisticEditorTitle => SelectedStatistic is null ? "סטטיסטיקה חדשה" : $"עריכת סטטיסטיקה {SelectedStatistic.StatisticId}";

    /// <summary>ההעברה שנבחרה בטבלה. בחירה ממלאת את הטופס.</summary>
    public TransferDto? SelectedTransfer
    {
        get => _selectedTransfer;
        set
        {
            if (Set(ref _selectedTransfer, value)) PopulateTransferEditor();
        }
    }
    /// <summary>הסטטיסטיקה שנבחרה בטבלה. בחירה ממלאת את הטופס.</summary>
    public PlayerStatisticDto? SelectedStatistic
    {
        get => _selectedStatistic;
        set
        {
            if (Set(ref _selectedStatistic, value)) PopulateStatisticEditor();
        }
    }
    // השחקן שעובר קבוצה.
    public int TransferPlayerId { get => _transferPlayerId; set => Set(ref _transferPlayerId, value); }
    // הקבוצה שהוא עוזב.
    public int FromTeamId { get => _fromTeamId; set => Set(ref _fromTeamId, value); }
    // הקבוצה שהוא עובר אליה.
    public int ToTeamId { get => _toTeamId; set => Set(ref _toTeamId, value); }
    // תאריך ההעברה.
    public DateTime? TransferDate { get => _transferDate; set => Set(ref _transferDate, value); }
    // מחיר ההעברה.
    public string Price { get => _price; set => Set(ref _price, value); }
    // השחקן של הסטטיסטיקה.
    public int StatisticPlayerId { get => _statisticPlayerId; set => Set(ref _statisticPlayerId, value); }
    // המשחק של הסטטיסטיקה.
    public int StatisticMatchId { get => _statisticMatchId; set => Set(ref _statisticMatchId, value); }
    // מספר השערים.
    public string Goals { get => _goals; set => Set(ref _goals, value); }
    // מספר הבישולים.
    public string Assists { get => _assists; set => Set(ref _assists, value); }
    // כמה דקות שיחק.
    public string MinutesPlayed { get => _minutes; set => Set(ref _minutes, value); }
    // הדירוג במשחק.
    public string Rating { get => _rating; set => Set(ref _rating, value); }

    // מכאן הפקודות (ICommand) של לשונית ההעברות: רענון, חדשה, שמירה ומחיקה. כל כפתור מקושר לפקודה אחת.
    public ICommand RefreshTransfers { get; }
    // העברה חדשה.
    public ICommand NewTransfer { get; }
    // שמירת העברה.
    public ICommand SaveTransfer { get; }
    // מחיקת העברה.
    public ICommand DeleteTransfer { get; }
    // הפקודות של לשונית הסטטיסטיקות. כאן: רענון.
    public ICommand RefreshStatistics { get; }
    // סטטיסטיקה חדשה.
    public ICommand NewStatistic { get; }
    // שמירת סטטיסטיקה.
    public ICommand SaveStatistic { get; }
    // מחיקת סטטיסטיקה.
    public ICommand DeleteStatistic { get; }

    /// <summary>פעולה בונה (constructor): מקבלת את החיבור לשרת, את המשתמש ושתי פעולות מהחלון (הזרקת תלויות), ומחברת כל פקודה לפעולה שלה.</summary>
    public Cycle4ContentViewModel(
        WcfServiceClient service, AccountSessionViewModel session,
        Func<string, bool> confirmDelete, Action<TransferDto> rememberTransfer)
    {
        _service = service;
        _token = session.SessionToken;
        _confirmDelete = confirmDelete;
        _rememberTransfer = rememberTransfer;
        AccountLabel = $"{session.Username}  ·  מאמן";
        RefreshTransfers = Action(async () => { await LoadTransfersAsync(SelectedTransfer?.TransferId); });
        NewTransfer = Action(() =>
        {
            SelectedTransfer = null;
            PopulateTransferEditor();
            Status = "בחר שחקן, קבוצות ותאריך והזן מחיר.";
            return Task.CompletedTask;
        });
        SaveTransfer = Action(SaveTransferAsync);
        DeleteTransfer = Action(DeleteTransferAsync, () => SelectedTransfer is not null);
        RefreshStatistics = Action(async () => { await LoadStatisticsAsync(SelectedStatistic?.StatisticId); });
        NewStatistic = Action(() =>
        {
            SelectedStatistic = null;
            PopulateStatisticEditor();
            Status = "בחר שחקן ומשחק והזן נתוני משחק.";
            return Task.CompletedTask;
        });
        SaveStatistic = Action(SaveStatisticAsync);
        DeleteStatistic = Action(DeleteStatisticAsync, () => SelectedStatistic is not null);
    }

    /// <summary>רצה כשהחלון נפתח. טוענת שחקנים, קבוצות ומשחקים, ואחר כך העברות וסטטיסטיקות.</summary>
    public Task InitializeAsync() => RunAsync(async () =>
    {
        var players = await _service.GetPlayersAsync();
        var teams = await _service.GetTeamsAsync();
        var matches = await _service.GetMatchesAsync(_token);
        if (!players.Succeeded || !teams.Succeeded || !matches.Succeeded)
        {
            Status = $"{players.Message} {teams.Message} {matches.Message}".Trim();
            return;
        }

        Players = players.Players;
        Teams = teams.Teams;
        // Select הוא LINQ: הופך כל משחק לשורה קצרה לרשימה, עם תאריך ושמות הקבוצות.
        MatchOptions = matches.Matches.Select(match => new MatchOption(
            match.MatchId,
            $"{match.MatchDate:dd.MM.yyyy} · {match.HomeTeamName} - {match.AwayTeamName}")).ToList();
        await LoadTransfersAsync(null);
        await LoadStatisticsAsync(null);
    });

    /// <summary>יוצרת פקודה מפעולה ומתנאי „מתי מותר”.</summary>
    private ICommand Action(Func<Task> operation, Func<bool>? allowed = null) =>
        new Cycle4Command(() => RunAsync(operation), () => Ready && (allowed?.Invoke() ?? true));

    /// <summary>עוטפת כל פעולה ב־try, catch ו־finally: נועלת את המסך, מפעילה, מציגה הודעה אם הייתה חריגה, ופותחת את המסך חזרה.</summary>
    private async Task RunAsync(Func<Task> operation)
    {
        if (_busy) return;
        _busy = true;
        Changed(nameof(Ready));
        CommandManager.InvalidateRequerySuggested();
        try { await operation(); }
        catch (Exception exception) { Status = $"הפעולה לא הושלמה. {exception.GetBaseException().Message}"; }
        finally
        {
            _busy = false;
            Changed(nameof(Ready));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>מביאה את ההעברות מהשרת ומציגה אותן בטבלה.</summary>
    private async Task LoadTransfersAsync(int? selectedId)
    {
        var result = await _service.GetTransfersAsync(_token);
        Transfers = result.Succeeded ? result.Transfers : [];
        SelectedTransfer = Transfers.FirstOrDefault(item => item.TransferId == selectedId) ?? Transfers.FirstOrDefault();
        if (SelectedTransfer is null) PopulateTransferEditor();
        Status = result.Succeeded ? $"נטענו {Transfers.Count} העברות." : result.Message;
    }

    /// <summary>מביאה את הסטטיסטיקות מהשרת ומציגה אותן בטבלה.</summary>
    private async Task LoadStatisticsAsync(int? selectedId)
    {
        var result = await _service.GetPlayerStatisticsAsync(_token);
        Statistics = result.Succeeded ? result.Statistics : [];
        SelectedStatistic = Statistics.FirstOrDefault(item => item.StatisticId == selectedId) ?? Statistics.FirstOrDefault();
        if (SelectedStatistic is null) PopulateStatisticEditor();
        Status = result.Succeeded ? $"נטענו {Statistics.Count} רשומות סטטיסטיקה." : result.Message;
    }

    /// <summary>ממלאת את טופס ההעברה לפי השורה שנבחרה.</summary>
    private void PopulateTransferEditor()
    {
        TransferPlayerId = SelectedTransfer?.PlayerId ?? Players.FirstOrDefault()?.PlayerId ?? 0;
        FromTeamId = SelectedTransfer?.FromTeamId ?? Teams.FirstOrDefault()?.TeamId ?? 0;
        ToTeamId = SelectedTransfer?.ToTeamId ?? Teams.Skip(1).FirstOrDefault()?.TeamId ?? 0;
        TransferDate = SelectedTransfer?.TransferDate.Date ?? DateTime.Today;
        Price = SelectedTransfer?.Price.ToString(CultureInfo.CurrentCulture) ?? "0";
        Changed(nameof(TransferEditorTitle));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>ממלאת את טופס הסטטיסטיקה לפי השורה שנבחרה.</summary>
    private void PopulateStatisticEditor()
    {
        StatisticPlayerId = SelectedStatistic?.PlayerId ?? Players.FirstOrDefault()?.PlayerId ?? 0;
        StatisticMatchId = SelectedStatistic?.MatchId ?? MatchOptions.FirstOrDefault()?.MatchId ?? 0;
        Goals = SelectedStatistic?.Goals.ToString() ?? "0";
        Assists = SelectedStatistic?.Assists.ToString() ?? "0";
        MinutesPlayed = SelectedStatistic?.MinutesPlayed.ToString() ?? "90";
        Rating = SelectedStatistic?.Rating.ToString(CultureInfo.CurrentCulture) ?? "8.5";
        Changed(nameof(StatisticEditorTitle));
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>1. בדיקת תקינות (validation). 2. בניית TransferDto ושליחה לשרת. 3. טעינת הטבלה מחדש.
    /// חשוב: השמירה מתעדת את ההעברה ולא משנה את הסגל של הקבוצות.</summary>
    private async Task SaveTransferAsync()
    {
        // הבדיקה כאן היא לנוחות. השרת בודק שוב.
        if (TransferPlayerId <= 0 || FromTeamId <= 0 || ToTeamId <= 0 || FromTeamId == ToTeamId)
        {
            Status = "יש לבחור שחקן ושתי קבוצות שונות.";
            return;
        }
        if (TransferDate is null || !decimal.TryParse(Price, NumberStyles.Number, CultureInfo.CurrentCulture, out var price) ||
            price < 0)
        {
            Status = "יש לבחור תאריך ולהזין מחיר שאינו שלילי.";
            return;
        }

        var transfer = new TransferDto
        {
            // מספר 0 אומר לשרת „העברה חדשה”.
            TransferId = SelectedTransfer?.TransferId ?? 0,
            PlayerId = TransferPlayerId,
            FromTeamId = FromTeamId,
            ToTeamId = ToTeamId,
            TransferDate = TransferDate.Value.Date,
            Price = price
        };
        // שולחים לשרת DTO ואסימון. רק השרת ניגש למסד.
        var result = await _service.SaveTransferAsync(_token, transfer);
        Status = result.Message;
        if (result.Succeeded)
        {
            // שומרים עותק ב־MainWindow בשביל בדיקת ההרשאה של שחקן.
            _rememberTransfer(transfer);
            await LoadTransfersAsync(transfer.TransferId);
            Status = result.Message;
        }
    }

    /// <summary>שואלת אם למחוק, מוחקת את ההעברה וטוענת מחדש.</summary>
    private async Task DeleteTransferAsync()
    {
        if (SelectedTransfer is not { } transfer ||
            !_confirmDelete($"העברת {transfer.PlayerName} מ־{transfer.FromTeamName} ל־{transfer.ToTeamName}"))
            return;

        var result = await _service.DeleteTransferAsync(_token, transfer.TransferId);
        Status = result.Message;
        if (result.Succeeded)
        {
            await LoadTransfersAsync(null);
            Status = result.Message;
        }
    }

    /// <summary>1. בדיקת תקינות: המספרים בטווח המותר. 2. בניית PlayerStatisticDto ושליחה לשרת. 3. טעינת הטבלה מחדש.</summary>
    private async Task SaveStatisticAsync()
    {
        if (StatisticPlayerId <= 0 || StatisticMatchId <= 0 ||
            !int.TryParse(Goals, out var goals) || goals is < 0 or > 32767 ||
            !int.TryParse(Assists, out var assists) || assists is < 0 or > 32767 ||
            !int.TryParse(MinutesPlayed, out var minutes) || minutes is < 0 or > 32767 ||
            !float.TryParse(Rating, NumberStyles.Float, CultureInfo.CurrentCulture, out var rating) ||
            !float.IsFinite(rating) || rating is < 0 or > 100)
        {
            Status = "יש לבחור שחקן ומשחק ולהזין שערים, בישולים ודקות בין 0 ל־32767 ודירוג בין 0 ל־100.";
            return;
        }

        var statistic = new PlayerStatisticDto
        {
            StatisticId = SelectedStatistic?.StatisticId ?? 0,
            PlayerId = StatisticPlayerId,
            MatchId = StatisticMatchId,
            Goals = goals,
            Assists = assists,
            MinutesPlayed = minutes,
            Rating = rating
        };
        // שולחים לשרת DTO ואסימון. ב־ViewModel אין SQL.
        var result = await _service.SavePlayerStatisticAsync(_token, statistic);
        Status = result.Message;
        if (result.Succeeded)
        {
            await LoadStatisticsAsync(statistic.StatisticId);
            Status = result.Message;
        }
    }

    /// <summary>שואלת אם למחוק, מוחקת את הסטטיסטיקה וטוענת מחדש.</summary>
    private async Task DeleteStatisticAsync()
    {
        if (SelectedStatistic is not { } statistic ||
            !_confirmDelete($"סטטיסטיקה {statistic.StatisticId} של {statistic.PlayerName}"))
            return;

        var result = await _service.DeletePlayerStatisticAsync(_token, statistic.StatisticId);
        Status = result.Message;
        if (result.Succeeded)
        {
            await LoadStatisticsAsync(null);
            Status = result.Message;
        }
    }

    /// <summary>שומרת ערך חדש ומודיעה למסך (PropertyChanged), רק אם הערך באמת השתנה. גנרית: מתאימה לכל טיפוס.</summary>
    private bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Changed(name);
        return true;
    }
    /// <summary>מודיעה למסך איזה נתון השתנה.</summary>
    private void Changed(string name) => PropertyChanged?.Invoke(this, new(name));

    /// <summary>מממשת את הממשק ICommand, וכך הופכת פעולה רגילה לפקודה שכפתור יכול להפעיל. זהה ל־MatchCommand שב־MatchesViewModel.</summary>
    private sealed class Cycle4Command(Func<Task> execute, Func<bool> canExecute) : ICommand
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

/// <summary>רשומה (record): משחק אחד לרשימה הנפתחת: המספר שלו והטקסט שמוצג.</summary>
public sealed record MatchOption(int MatchId, string Label);

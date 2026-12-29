// מה הקובץ עושה: הקוד של החלון הראשי: מה קורה כשלוחצים על כל כפתור.
// התיקייה: Views = המסכים שהמשתמש רואה. לכל מסך יש קובץ xaml לעיצוב וקובץ xaml.cs לקוד.
// זוג קבצים: MainWindow.xaml הוא העיצוב (מה רואים), MainWindow.xaml.cs הוא הקוד (מה קורה).
// סוגי הניווט כאן: החלפת אזור באותו חלון (Visibility), לשוניות (TabControl) ופתיחת חלון חדש (ShowDialog).
// הדרך של כל פעולה: כפתור במסך, הפעולה כאן, WcfServiceClient, השרת, Access, ובחזרה למסך.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FootballManager.Contracts;
using FootballManager.WPF.Models;
using FootballManager.WPF.Services;
using FootballManager.WPF.ViewModels;

namespace FootballManager.WPF.Views;

/// <summary>החלון הראשי. יש בו ארבעה אזורים, ובכל רגע מוצג אחד: בית האורח, כניסה והרשמה, תוכן, ודשבורד.</summary>
public partial class MainWindow : Window
{
    // החיבור לשרת.
    private readonly WcfServiceClient _serviceClient = new();
    // מי מחובר עכשיו.
    private readonly AccountSessionViewModel _session = new();
    // הבדיקות של טופס הכניסה וההרשמה.
    private readonly AuthenticationViewModel _authentication = new();
    // משחקי הדוגמה של האורח.
    private readonly GuestMatchesViewModel _guestMatches = new();
    // הפעולות של המועדפים.
    private readonly FavoritesViewModel _favorites;
    // ההעברה האחרונה שמאמן שמר. משמשת לבדיקת ההרשאה של שחקן.
    private TransferDto? _lastSavedTransfer;
    // רשימת החשבונות שהאדמין טען.
    private IReadOnlyList<ManagedUserDto> _cachedManagedUsers = [];
    // שלושת השדות הבאים מונעים לולאה: שינוי בתיבה המוסתרת משנה את התיבה הגלויה, ולהפך.
    private bool _syncingLoginPassword;
    // כנ״ל, לסיסמת ההרשמה.
    private bool _syncingRegisterPassword;
    // כנ״ל, לאישור הסיסמה.
    private bool _syncingRegisterConfirmation;
    // קיצור לאסימון של המשתמש המחובר.
    private string _sessionToken => _session.SessionToken;
    // קיצור לתפקיד של המשתמש המחובר.
    private string _currentRole => _session.Role;
    // קיצור לשם המשתמש המחובר.
    private string _currentUsername => _session.Username;

    /// <summary>פותח את החלון: טוען את העיצוב, מציג את משחקי האורח ובודק את הטפסים בפעם הראשונה.</summary>
    public MainWindow()
    {
        _favorites = new FavoritesViewModel(_serviceClient);
        // טוען את MainWindow.xaml ויוצר את כל הפקדים שבו.
        InitializeComponent();
        ApplyMatchFilter("All");
        UpdateLoginValidation();
        UpdateRegistrationValidation();
    }

    // קורא את הסיסמה מהתיבה שמוצגת עכשיו: הגלויה או המוסתרת.
    private string LoginPassword =>
        LoginPasswordTextBox.Visibility == Visibility.Visible
            ? LoginPasswordTextBox.Text
            : LoginPasswordBox.Password;

    // אותו דבר, לסיסמה בהרשמה.
    private string RegistrationPassword =>
        RegisterPasswordTextBox.Visibility == Visibility.Visible
            ? RegisterPasswordTextBox.Text
            : RegisterPasswordBox.Password;

    // אותו דבר, לאישור הסיסמה.
    private string RegistrationConfirmation =>
        RegisterConfirmPasswordTextBox.Visibility == Visibility.Visible
            ? RegisterConfirmPasswordTextBox.Text
            : RegisterConfirmPasswordBox.Password;

    /// <summary>לחיצה על „התחברות” או „כניסת מאמן”. עוברת לאזור הכניסה, לשונית 0.</summary>
    private void OpenLogin_Click(object sender, RoutedEventArgs e) => OpenAuthentication(0);

    /// <summary>לחיצה על „משחקים ותוצאות” בדשבורד. פותחת את החלון MatchesWindow.
    /// ShowDialog אומר שאי אפשר לחזור לחלון הראשי עד שסוגרים את החלון שנפתח.</summary>
    private void OpenMatches_Click(object sender, RoutedEventArgs e) =>
        new MatchesWindow(_serviceClient, _session) { Owner = this }.ShowDialog();

    /// <summary>לחיצה על „העברות וסטטיסטיקות”. פותחת את Cycle4Window, רק אם המשתמש הוא מאמן. השרת בודק את ההרשאה שוב בכל בקשה.</summary>
    private void OpenCycle4_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != "Manager") return;
        new Cycle4Window(_serviceClient, _session, RememberSavedTransfer) { Owner = this }.ShowDialog();
    }

    /// <summary>לחיצה על „סקאוט AI”. פותחת את FootballWorkspaceWindow במסך הסקאוט, רק אם המשתמש מחובר.</summary>
    private void OpenAiScout_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_sessionToken)) return;
        new FootballWorkspaceWindow(_sessionToken, "scout") { Owner = this }.ShowDialog();
    }

    /// <summary>לחיצה על „צ׳אט בינה”. פותחת את AiChatWindow, רק אם המשתמש מחובר.</summary>
    private void OpenAiChat_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_sessionToken)) return;
        new AiChatWindow(_serviceClient, _session) { Owner = this }.ShowDialog();
    }

    /// <summary>שומרת עותק של ההעברה האחרונה, בשביל בדיקת ההרשאה של שחקן.</summary>
    /// <param name="transfer">פרטי ההעברה.</param>
    private void RememberSavedTransfer(TransferDto transfer)
    {
        // שומרים העתק של הבקשה האחרונה כדי להראות שחסימת השחקן חלה על אותה פעולה.
        _lastSavedTransfer = new TransferDto
        {
            TransferId = transfer.TransferId,
            PlayerId = transfer.PlayerId,
            FromTeamId = transfer.FromTeamId,
            ToTeamId = transfer.ToTeamId,
            TransferDate = transfer.TransferDate,
            Price = transfer.Price
        };
    }

    /// <summary>לחיצה על „בדיקת הרשאה להעברה”. שחקן מנסה לשמור העברה, והשרת אמור לחסום אותו בקוד 403.</summary>
    private async void PlayerTransferAttempt_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != "Player" || _lastSavedTransfer is null) return;
        PlayerTransferAttemptButton.IsEnabled = false;
        try
        {
            // שולחים את אותה בקשת שמירה כדי להדגים שאכיפת ההרשאה נמצאת בשרת.
            var result = await _serviceClient.SaveTransferAsync(_sessionToken, _lastSavedTransfer);
            PlayerTransferStatus.Text = result.Message;
        }
        catch (Exception exception)
        {
            PlayerTransferStatus.Text = $"לא הצלחתי לפנות לשירות. {exception.GetBaseException().Message}";
        }
        finally
        {
            PlayerTransferStatus.Visibility = Visibility.Visible;
            PlayerTransferAttemptButton.IsEnabled = true;
        }
    }

    /// <summary>לחיצה על „הרשמה כשחקן”. עוברת לטופס ההרשמה.</summary>
    private void OpenPlayerRegistration_Click(object sender, RoutedEventArgs e) => OpenRegistration();

    /// <summary>פותחת את לשונית ההרשמה (לשונית 1) ובודקת את הטופס.</summary>
    private void OpenRegistration()
    {
        OpenAuthentication(1);
        UpdateRegistrationValidation();
    }

    /// <summary>מציגה את אזור הכניסה וההרשמה ומסתירה את השאר.
    /// tabIndex: 0 = התחברות, 1 = הרשמה.</summary>
    private void OpenAuthentication(int tabIndex)
    {
        // ניווט בתוך אותו חלון: מסתירים את כל האזורים ומציגים אחד. Collapsed = מוסתר, Visible = מוצג.
        GuestHomePanel.Visibility = Visibility.Collapsed;
        ContentBrowsePanel.Visibility = Visibility.Collapsed;
        DashboardPanel.Visibility = Visibility.Collapsed;
        AuthPanel.Visibility = Visibility.Visible;
        AuthTabs.SelectedIndex = tabIndex;
    }

    /// <summary>לחיצה על „למסך הראשי”. מי שמחובר חוזר לדשבורד, ומי שלא חוזר לבית האורח.</summary>
    private void ShowGuest_Click(object sender, RoutedEventArgs e)
    {
        AuthPanel.Visibility = Visibility.Collapsed;
        ContentBrowsePanel.Visibility = Visibility.Collapsed;
        var isLoggedIn = !string.IsNullOrEmpty(_sessionToken);
        DashboardPanel.Visibility = isLoggedIn ? Visibility.Visible : Visibility.Collapsed;
        GuestHomePanel.Visibility = isLoggedIn ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>לחיצה על „שחקנים” בתפריט. פותחת את לשונית השחקנים וטוענת אותם מהשרת.</summary>
    private async void ShowPlayers_Click(object sender, RoutedEventArgs e)
    {
        OpenContentBrowser(0);
        await RefreshPublicPlayersAsync();
    }

    /// <summary>לחיצה על „קבוצות” בתפריט. פותחת את לשונית הקבוצות וטוענת אותן מהשרת.</summary>
    private async void ShowTeams_Click(object sender, RoutedEventArgs e)
    {
        OpenContentBrowser(1);
        await RefreshPublicTeamsAsync();
    }

    /// <summary>מציגה את אזור התוכן ופותחת את הלשונית המבוקשת.</summary>
    private void OpenContentBrowser(int selectedTab)
    {
        AuthPanel.Visibility = Visibility.Collapsed;
        GuestHomePanel.Visibility = Visibility.Collapsed;
        DashboardPanel.Visibility = Visibility.Collapsed;
        ContentBrowsePanel.Visibility = Visibility.Visible;
        // מועדפים מוצגים רק לשחקן, וניהול מוצג רק למאמן. זו נוחות בלבד, ההגנה האמיתית בשרת.
        FavoritesTab.Visibility = _currentRole == "Player" ? Visibility.Visible : Visibility.Collapsed;
        ManagerToolsTab.Visibility = _currentRole == "Manager" ? Visibility.Visible : Visibility.Collapsed;
        AddFavoriteButton.Visibility = _currentRole == "Player" ? Visibility.Visible : Visibility.Collapsed;
        ContentTabs.SelectedIndex = selectedTab;
    }

    /// <summary>לחיצה על „חפש”. טוענת שחקנים לפי השם והעמדה שנבחרו.</summary>
    private async void SearchPlayers_Click(object sender, RoutedEventArgs e) => await RefreshPublicPlayersAsync();

    /// <summary>קוראת את השם והעמדה מהמסך, שולחת לשרת ומציגה את השחקנים שחזרו.</summary>
    private async Task RefreshPublicPlayersAsync()
    {
        try
        {
            // Tag הוא הערך באנגלית שנשלח לשרת, למשל Goalkeeper. המשתמש רואה את המילה בעברית.
            var position = (PlayerPositionFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? string.Empty;
            // await מאפשר לחלון להמשיך להגיב בזמן שהשרת מחפש. לאחר התשובה הרשימה מתעדכנת ב־WPF.
            var result = await _serviceClient.GetPlayersAsync(PlayerSearchTextBox.Text, position);
            PublicPlayersList.ItemsSource = result.Succeeded ? result.Players : null;
            ContentMessageText.Text = result.Message;
        }
        catch (Exception exception)
        {
            ContentMessageText.Text = $"לא הצלחתי לטעון שחקנים. ודא ש־WCF פועל. {exception.Message}";
        }
    }

    /// <summary>מביאה את הקבוצות מהשרת ומציגה אותן ברשימה.</summary>
    private async Task RefreshPublicTeamsAsync()
    {
        try
        {
            var result = await _serviceClient.GetTeamsAsync();
            PublicTeamsList.ItemsSource = result.Succeeded ? result.Teams : null;
            PublicRosterList.ItemsSource = null;
            ContentMessageText.Text = result.Message;
        }
        catch (Exception exception)
        {
            ContentMessageText.Text = $"לא הצלחתי לטעון קבוצות. ודא ש־WCF פועל. {exception.Message}";
        }
    }

    /// <summary>בחירת קבוצה ברשימה. מביאה מהשרת את השחקנים של הקבוצה ומציגה אותם לצידה.</summary>
    private async void PublicTeamsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PublicTeamsList.SelectedItem is not TeamDto team)
        {
            PublicRosterList.ItemsSource = null;
            return;
        }

        try
        {
            var result = await _serviceClient.GetTeamRosterAsync(team.TeamId);
            PublicRosterList.ItemsSource = result.Succeeded ? result.Players : null;
            ContentMessageText.Text = result.Message;
        }
        catch (Exception exception)
        {
            ContentMessageText.Text = $"לא הצלחתי לטעון את הסגל. {exception.Message}";
        }
    }

    /// <summary>בחירת שחקן ברשימה. מפעילה את הכפתור „הוסף למועדפים”, רק לשחקן מחובר.</summary>
    private void PublicPlayersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        AddFavoriteButton.IsEnabled = _currentRole == "Player" && PublicPlayersList.SelectedItem is PlayerDto;
    }

    /// <summary>לחיצה על „הוסף למועדפים”. שולחת לשרת את השחקן שנבחר.</summary>
    private async void AddFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != "Player" || PublicPlayersList.SelectedItem is not PlayerDto player)
        {
            return;
        }

        var token = _sessionToken;
        var result = await _favorites.AddAsync(token, player);
        // מציגים את ההודעה רק אם אותו משתמש עדיין מחובר.
        if (token == _sessionToken) ContentMessageText.Text = result.Message;
    }

    /// <summary>לחיצה על „הסר מהמועדפים”. מוחקת את השחקן מהמועדפים וטוענת את הרשימה מחדש.</summary>
    private async void RemoveFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != "Player" || FavoritesList.SelectedItem is not PlayerDto player)
        {
            ContentMessageText.Text = "בחר שחקן מהמועדפים להסרה.";
            return;
        }

        var token = _sessionToken;
        var result = await _favorites.RemoveAsync(token, player);
        if (token != _sessionToken) return;
        ContentMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            await RefreshFavoritesAsync();
        }
    }

    /// <summary>לחיצה על „רענן מועדפים”.</summary>
    private async void RefreshFavorites_Click(object sender, RoutedEventArgs e) => await RefreshFavoritesAsync();

    /// <summary>מביאה מהשרת את המועדפים של המשתמש ומציגה אותם.</summary>
    private async Task RefreshFavoritesAsync()
    {
        var token = _sessionToken;
        var result = await _favorites.LoadAsync(token);
        if (token != _sessionToken || !ReferenceEquals(ContentTabs.SelectedItem, FavoritesTab)) return;
        FavoritesList.ItemsSource = result.Succeeded ? result.Players : null;
        ContentMessageText.Text = result.Message;
    }

    /// <summary>מעבר בין הלשוניות. כשנכנסים למועדפים או לניהול מאמן, הנתונים נטענים מחדש.</summary>
    private async void ContentTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // גם בחירה ברשימה שבתוך הלשונית מפעילה את האירוע הזה, ולכן בודקים שהלשונית עצמה התחלפה.
        if (!IsLoaded || !ReferenceEquals(e.Source, ContentTabs))
        {
            return;
        }

        if (ReferenceEquals(ContentTabs.SelectedItem, FavoritesTab) && _currentRole == "Player")
        {
            await RefreshFavoritesAsync();
        }
        else if (ReferenceEquals(ContentTabs.SelectedItem, ManagerToolsTab) && _currentRole == "Manager")
        {
            await RefreshManagerContentAsync();
        }
    }

    /// <summary>טוענת למאמן את השחקנים והקבוצות לכל רשימות הניהול.</summary>
    private async Task RefreshManagerContentAsync()
    {
        try
        {
            var players = await _serviceClient.GetPlayersAsync();
            var teams = await _serviceClient.GetTeamsAsync();
            ManagerPlayersList.ItemsSource = players.Succeeded ? players.Players : null;
            RosterPlayerPicker.ItemsSource = players.Succeeded ? players.Players : null;
            ManagerTeamsList.ItemsSource = teams.Succeeded ? teams.Teams : null;
            ContentMessageText.Text = players.Succeeded && teams.Succeeded
                ? "נתוני השחקנים והקבוצות נטענו."
                : $"{players.Message} {teams.Message}";
        }
        catch (Exception exception)
        {
            ContentMessageText.Text = $"לא הצלחתי לטעון את נתוני הניהול. {exception.Message}";
        }
    }

    /// <summary>המאמן בחר שחקן. הטופס מתמלא בפרטים שלו לעריכה.</summary>
    private void ManagerPlayersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ManagerPlayersList.SelectedItem is not PlayerDto player)
        {
            return;
        }

        ManagerPlayerFirstName.Text = player.FirstName;
        ManagerPlayerLastName.Text = player.LastName;
        ManagerPlayerAge.Text = player.Age.ToString();
        ManagerPlayerPosition.Text = player.Position;
        ManagerPlayerRating.Text = player.Rating.ToString();
        ManagerPlayerSpeed.Text = player.Speed.ToString();
        ManagerPlayerShooting.Text = player.Shooting.ToString();
        ManagerPlayerPassing.Text = player.Passing.ToString();
        ManagerPlayerDefense.Text = player.Defense.ToString();
    }

    /// <summary>לחיצה על „נקה טופס”. מרוקנת את השדות כדי להוסיף שחקן חדש.</summary>
    private void ClearPlayerForm_Click(object sender, RoutedEventArgs e)
    {
        ManagerPlayersList.SelectedItem = null;
        ManagerPlayerFirstName.Clear();
        ManagerPlayerLastName.Clear();
        ManagerPlayerAge.Clear();
        ManagerPlayerPosition.Clear();
        ManagerPlayerRating.Clear();
        ManagerPlayerSpeed.Clear();
        ManagerPlayerShooting.Clear();
        ManagerPlayerPassing.Clear();
        ManagerPlayerDefense.Clear();
    }

    /// <summary>לחיצה על „שמור שחקן”. בודקת שהוקלדו מספרים, שולחת לשרת וטוענת את הרשימה מחדש.</summary>
    private async void SavePlayer_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(ManagerPlayerAge.Text, out var age) ||
            !int.TryParse(ManagerPlayerRating.Text, out var rating) ||
            !int.TryParse(ManagerPlayerSpeed.Text, out var speed) ||
            !int.TryParse(ManagerPlayerShooting.Text, out var shooting) ||
            !int.TryParse(ManagerPlayerPassing.Text, out var passing) ||
            !int.TryParse(ManagerPlayerDefense.Text, out var defense))
        {
            ContentMessageText.Text = "יש להזין מספרים תקינים לגיל ולדירוגים.";
            return;
        }

        // אם נבחר שחקן מעדכנים אותו. אם לא נבחר, נשלח מספר 0 והשרת מוסיף שחקן חדש.
        var selected = ManagerPlayersList.SelectedItem as PlayerDto;
        var result = await _serviceClient.SavePlayerAsync(_sessionToken, new PlayerDto
        {
            PlayerId = selected?.PlayerId ?? 0,
            FirstName = ManagerPlayerFirstName.Text,
            LastName = ManagerPlayerLastName.Text,
            Age = age,
            Position = ManagerPlayerPosition.Text,
            Rating = rating,
            Speed = speed,
            Shooting = shooting,
            Passing = passing,
            Defense = defense
        });
        ContentMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            ClearPlayerForm_Click(sender, e);
            await RefreshManagerContentAsync();
        }
    }

    /// <summary>לחיצה על „מחק שחקן”. שואלת אם למחוק, ורק אחרי „כן” שולחת לשרת.</summary>
    private async void DeletePlayer_Click(object sender, RoutedEventArgs e)
    {
        if (ManagerPlayersList.SelectedItem is not PlayerDto player)
        {
            ContentMessageText.Text = "בחר שחקן למחיקה.";
            return;
        }

        if (MessageBox.Show($"למחוק את {player.FirstName} {player.LastName}?", "מחיקת שחקן", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No, MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) != MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _serviceClient.DeletePlayerAsync(_sessionToken, player.PlayerId);
        ContentMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            ClearPlayerForm_Click(sender, e);
            await RefreshManagerContentAsync();
        }
    }

    /// <summary>המאמן בחר קבוצה. הטופס מתמלא והסגל שלה נטען.</summary>
    private void ManagerTeamsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ManagerTeamsList.SelectedItem is not TeamDto team)
        {
            ManagerRosterList.ItemsSource = null;
            return;
        }

        ManagerTeamName.Text = team.Name;
        ManagerTeamCountry.Text = team.Country;
        ManagerTeamLeague.Text = team.League;
        ManagerTeamBudget.Text = team.Budget.ToString("0.##");
        _ = RefreshManagerRosterAsync(team.TeamId);
    }

    /// <summary>מביאה את הסגל של קבוצה אחת ומציגה אותו למאמן.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    private async Task RefreshManagerRosterAsync(int teamId)
    {
        try
        {
            var result = await _serviceClient.GetTeamRosterAsync(teamId);
            ManagerRosterList.ItemsSource = result.Succeeded ? result.Players : null;
        }
        catch (Exception exception)
        {
            ContentMessageText.Text = $"לא הצלחתי לטעון את הסגל. {exception.Message}";
        }
    }

    /// <summary>לחיצה על „נקה טופס” של הקבוצה.</summary>
    private void ClearTeamForm_Click(object sender, RoutedEventArgs e)
    {
        ManagerTeamsList.SelectedItem = null;
        ManagerTeamName.Clear();
        ManagerTeamCountry.Clear();
        ManagerTeamLeague.Clear();
        ManagerTeamBudget.Clear();
        ManagerRosterList.ItemsSource = null;
    }

    /// <summary>לחיצה על „שמור קבוצה”. בודקת שהתקציב הוא מספר ושולחת לשרת.</summary>
    private async void SaveTeam_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(ManagerTeamBudget.Text, out var budget))
        {
            ContentMessageText.Text = "יש להזין תקציב מספרי תקין.";
            return;
        }

        var selected = ManagerTeamsList.SelectedItem as TeamDto;
        var result = await _serviceClient.SaveTeamAsync(_sessionToken, new TeamDto
        {
            TeamId = selected?.TeamId ?? 0,
            Name = ManagerTeamName.Text,
            Country = ManagerTeamCountry.Text,
            League = ManagerTeamLeague.Text,
            Budget = budget
        });
        ContentMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            ClearTeamForm_Click(sender, e);
            await RefreshManagerContentAsync();
        }
    }

    /// <summary>לחיצה על „מחק קבוצה”. שואלת אם למחוק ואז שולחת לשרת.</summary>
    private async void DeleteTeam_Click(object sender, RoutedEventArgs e)
    {
        if (ManagerTeamsList.SelectedItem is not TeamDto team)
        {
            ContentMessageText.Text = "בחר קבוצה למחיקה.";
            return;
        }

        if (MessageBox.Show($"למחוק את {team.Name}?", "מחיקת קבוצה", MessageBoxButton.YesNo,
                MessageBoxImage.Warning, MessageBoxResult.No, MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) != MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _serviceClient.DeleteTeamAsync(_sessionToken, team.TeamId);
        ContentMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            ClearTeamForm_Click(sender, e);
            await RefreshManagerContentAsync();
        }
    }

    /// <summary>לחיצה על „הוסף לסגל”. מחברת בין השחקן לקבוצה בטבלת הקשר TeamPlayers.</summary>
    private async void AddRosterPlayer_Click(object sender, RoutedEventArgs e)
    {
        if (ManagerTeamsList.SelectedItem is not TeamDto team || RosterPlayerPicker.SelectedItem is not PlayerDto player)
        {
            ContentMessageText.Text = "בחר קבוצה ושחקן לשיוך.";
            return;
        }

        var result = await _serviceClient.AddPlayerToTeamAsync(_sessionToken, team.TeamId, player.PlayerId);
        ContentMessageText.Text = result.Message;
        await RefreshManagerRosterAsync(team.TeamId);
    }

    /// <summary>לחיצה על „הסר מהסגל”. מוחקת את הקשר בין השחקן לקבוצה. השחקן עצמו נשאר במסד.</summary>
    private async void RemoveRosterPlayer_Click(object sender, RoutedEventArgs e)
    {
        if (ManagerTeamsList.SelectedItem is not TeamDto team || ManagerRosterList.SelectedItem is not PlayerDto player)
        {
            ContentMessageText.Text = "בחר שחקן מהסגל להסרה.";
            return;
        }

        var result = await _serviceClient.RemovePlayerFromTeamAsync(_sessionToken, team.TeamId, player.PlayerId);
        ContentMessageText.Text = result.Message;
        await RefreshManagerRosterAsync(team.TeamId);
    }

    /// <summary>לחיצה על „משחקים” בתפריט. משתמש מחובר מגיע לחלון המשחקים, ואורח רואה את משחקי הדוגמה.</summary>
    private void ShowMatches_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole is "Player" or "Manager")
            OpenMatches_Click(sender, e);
        else
            ApplyMatchFilter("All");
    }

    /// <summary>לחיצה על „הרכבים”. בוחרת משחק ומעבירה את המסך לאזור ההרכב.</summary>
    private void ShowLineups_Click(object sender, RoutedEventArgs e)
    {
        if (MatchesListBox.SelectedItem is null && MatchesListBox.Items.Count > 0)
        {
            MatchesListBox.SelectedIndex = 0;
        }

        LineupSection.BringIntoView();
        SelectedHomeTeam.Focus();
    }

    /// <summary>לחיצה על „הכול”, „הסתיימו” או „בקרוב”. שלושת הכפתורים מפעילים אותה, וה־Tag אומר איזה נלחץ.</summary>
    private void MatchFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string filter })
        {
            ApplyMatchFilter(filter);
        }
    }

    /// <summary>מסננת את משחקי האורח וצובעת את הכפתור שנבחר.</summary>
    private void ApplyMatchFilter(string filter)
    {
        SetMatchFilterAppearance(AllMatchesFilter, filter == "All");
        SetMatchFilterAppearance(FinishedMatchesFilter, filter == "Finished");
        SetMatchFilterAppearance(UpcomingMatchesFilter, filter == "Upcoming");

        var filtered = _guestMatches.Filter(filter);

        MatchesListBox.ItemsSource = filtered;
        MatchesListBox.SelectedIndex = filtered.Count == 0 ? -1 : 0;
        NoMatchesText.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>צובעת כפתור סינון: צהוב אם נבחר, כחול כהה אם לא.</summary>
    private static void SetMatchFilterAppearance(Button button, bool selected)
    {
        button.Background = selected
            ? new SolidColorBrush(Color.FromRgb(231, 189, 32))
            : new SolidColorBrush(Color.FromRgb(27, 44, 65));
        button.Foreground = selected
            ? new SolidColorBrush(Color.FromRgb(21, 32, 48))
            : new SolidColorBrush(Color.FromRgb(238, 243, 248));
    }

    /// <summary>בחירת משחק ברשימת האורח. מעדכנת את הכותרת של אזור ההרכב.</summary>
    private void MatchesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MatchesListBox.SelectedItem is not GuestMatch selected)
        {
            return;
        }

        SelectedHomeTeam.Text = selected.HomeTeam;
        SelectedMatchTitle.Text = $"{selected.HomeTeam} נגד {selected.AwayTeam} · הרכב להמחשה";
    }

    /// <summary>כל הקלדה בשם המשתמש. בודקת שוב את טופס הכניסה.</summary>
    private void LoginInput_Changed(object sender, TextChangedEventArgs e)
    {
        _authentication.LoginUsernameTouched = true;
        UpdateLoginValidation();
    }

    /// <summary>הקלדה בתיבת הסיסמה המוסתרת. מעתיקה את הסיסמה לתיבה הגלויה ובודקת את הטופס.</summary>
    private void LoginPassword_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncingLoginPassword)
        {
            return;
        }

        _authentication.LoginPasswordTouched = true;
        _syncingLoginPassword = true;
        LoginPasswordTextBox.Text = LoginPasswordBox.Password;
        _syncingLoginPassword = false;
        UpdateLoginValidation();
    }

    /// <summary>הקלדה בתיבה הגלויה. מעתיקה את הסיסמה לתיבה המוסתרת.</summary>
    private void LoginPasswordText_Changed(object sender, TextChangedEventArgs e)
    {
        if (_syncingLoginPassword)
        {
            return;
        }

        _authentication.LoginPasswordTouched = true;
        _syncingLoginPassword = true;
        LoginPasswordBox.Password = LoginPasswordTextBox.Text;
        _syncingLoginPassword = false;
        UpdateLoginValidation();
    }

    /// <summary>לחיצה על כפתור העין. מחליפה בין סיסמה מוסתרת לסיסמה גלויה.</summary>
    private void LoginShowPassword_Click(object sender, RoutedEventArgs e)
    {
        var show = LoginShowPasswordButton.IsChecked == true;
        LoginPasswordBox.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        LoginPasswordTextBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show)
        {
            LoginPasswordTextBox.Focus();
            LoginPasswordTextBox.CaretIndex = LoginPasswordTextBox.Text.Length;
        }
        else
        {
            LoginPasswordBox.Focus();
        }
    }

    /// <summary>כל הקלדה בשם המשתמש בהרשמה. בודקת שוב את הטופס.</summary>
    private void RegistrationInput_Changed(object sender, TextChangedEventArgs e)
    {
        _authentication.RegisterUsernameTouched = true;
        UpdateRegistrationValidation();
    }

    /// <summary>הקלדה בסיסמה המוסתרת בהרשמה. מעתיקה לתיבה הגלויה.</summary>
    private void RegisterPassword_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncingRegisterPassword)
        {
            return;
        }

        _authentication.RegisterPasswordTouched = true;
        _syncingRegisterPassword = true;
        RegisterPasswordTextBox.Text = RegisterPasswordBox.Password;
        _syncingRegisterPassword = false;
        UpdateRegistrationValidation();
    }

    /// <summary>הקלדה בסיסמה הגלויה בהרשמה. מעתיקה לתיבה המוסתרת.</summary>
    private void RegisterPasswordText_Changed(object sender, TextChangedEventArgs e)
    {
        if (_syncingRegisterPassword)
        {
            return;
        }

        _authentication.RegisterPasswordTouched = true;
        _syncingRegisterPassword = true;
        RegisterPasswordBox.Password = RegisterPasswordTextBox.Text;
        _syncingRegisterPassword = false;
        UpdateRegistrationValidation();
    }

    /// <summary>הקלדה באישור הסיסמה המוסתר. מעתיקה לתיבה הגלויה.</summary>
    private void RegisterConfirmPassword_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncingRegisterConfirmation)
        {
            return;
        }

        _authentication.RegisterConfirmationTouched = true;
        _syncingRegisterConfirmation = true;
        RegisterConfirmPasswordTextBox.Text = RegisterConfirmPasswordBox.Password;
        _syncingRegisterConfirmation = false;
        UpdateRegistrationValidation();
    }

    /// <summary>הקלדה באישור הסיסמה הגלוי. מעתיקה לתיבה המוסתרת.</summary>
    private void RegisterConfirmPasswordText_Changed(object sender, TextChangedEventArgs e)
    {
        if (_syncingRegisterConfirmation)
        {
            return;
        }

        _authentication.RegisterConfirmationTouched = true;
        _syncingRegisterConfirmation = true;
        RegisterConfirmPasswordBox.Password = RegisterConfirmPasswordTextBox.Text;
        _syncingRegisterConfirmation = false;
        UpdateRegistrationValidation();
    }

    /// <summary>כפתור העין של הסיסמה בהרשמה.</summary>
    private void RegisterShowPassword_Click(object sender, RoutedEventArgs e)
    {
        var show = RegisterShowPasswordButton.IsChecked == true;
        RegisterPasswordBox.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        RegisterPasswordTextBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show)
        {
            RegisterPasswordTextBox.Focus();
            RegisterPasswordTextBox.CaretIndex = RegisterPasswordTextBox.Text.Length;
        }
        else
        {
            RegisterPasswordBox.Focus();
        }
    }

    /// <summary>כפתור העין של אישור הסיסמה.</summary>
    private void RegisterShowConfirm_Click(object sender, RoutedEventArgs e)
    {
        var show = RegisterShowConfirmButton.IsChecked == true;
        RegisterConfirmPasswordBox.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        RegisterConfirmPasswordTextBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show)
        {
            RegisterConfirmPasswordTextBox.Focus();
            RegisterConfirmPasswordTextBox.CaretIndex = RegisterConfirmPasswordTextBox.Text.Length;
        }
        else
        {
            RegisterConfirmPasswordBox.Focus();
        }
    }

    /// <summary>בודקת את טופס הכניסה. הכפתור „התחבר” נדלק רק כשהכול תקין.</summary>
    private void UpdateLoginValidation()
    {
        var validation = _authentication.EvaluateLogin(LoginUsernameTextBox.Text, LoginPassword);
        LoginValidationText.Text = validation.Message;
        LoginButton.IsEnabled = validation.CanSubmit;
    }

    /// <summary>בודקת את טופס ההרשמה, מציגה הערה ליד כל שדה ומדליקה את הכפתור רק כשהכול תקין.</summary>
    private void UpdateRegistrationValidation()
    {
        var validation = _authentication.EvaluateRegistration(
            RegisterUsernameTextBox.Text, RegistrationPassword, RegistrationConfirmation);
        SetRegistrationHint(RegisterUsernameHint, validation.UsernameHint);
        SetRegistrationHint(RegisterPasswordHint, validation.PasswordHint);
        SetRegistrationHint(RegisterConfirmPasswordHint, validation.ConfirmationHint);
        RegisterValidationText.Text = validation.Message;
        RegisterValidationText.Foreground = validation.CanSubmit ? Brushes.LightGreen : Brushes.LightGray;
        RegisterButton.IsEnabled = validation.CanSubmit;
    }

    /// <summary>מציגה הערה ליד שדה, או מסתירה אותה אם אין שגיאה.</summary>
    private static void SetRegistrationHint(TextBlock hint, string? message)
    {
        hint.Text = message ?? string.Empty;
        hint.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>לחיצה על „יצירת חשבון”.
    /// 1. שולחת שם וסיסמה לשרת. 2. השרת בודק, הופך את הסיסמה ל־Hash (קוד שאי אפשר להחזיר ממנו את הסיסמה) ושומר בטבלת Users. 3.
    /// אם הצליח, עוברים ללשונית הכניסה.</summary>
    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        RegisterButton.IsEnabled = false;
        RegisterMessageText.Text = "שולח הרשמה לשירות...";
        try
        {
            // השמירה והגיבוב מבוצעים בשרת; הלקוח שולח בקשת DTO בלבד.
            var result = await _serviceClient.RegisterAsync(new RegisterRequestDto
            {
                Username = RegisterUsernameTextBox.Text.Trim(),
                Password = RegistrationPassword
            });
            RegisterMessageText.Text = result.Message;
            if (result.Succeeded)
            {
                LoginUsernameTextBox.Text = RegisterUsernameTextBox.Text.Trim();
                AuthTabs.SelectedIndex = 0;
                LoginMessageText.Text = "החשבון נוצר. אפשר להתחבר.";
            }
        }
        catch (Exception exception)
        {
            RegisterMessageText.Text = $"לא הצלחתי להתחבר לשירות. ודא ש־WCF פועל. פרטים: {exception.Message}";
        }
        finally
        {
            UpdateRegistrationValidation();
        }
    }

    /// <summary>לחיצה על „התחבר”.
    /// 1. שולחת שם וסיסמה לשרת. 2. השרת בודק ומחזיר אסימון ותפקיד. 3. החלון שומר אותם ומציג דשבורד לפי התפקיד.</summary>
    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        LoginButton.IsEnabled = false;
        LoginMessageText.Text = "מתחבר לשירות...";
        try
        {
            // אימות הסיסמה נעשה בשירות מול הגיבוב שנשמר ב־Users.
            var result = await _serviceClient.LoginAsync(new LoginRequestDto
            {
                Username = LoginUsernameTextBox.Text.Trim(),
                Password = LoginPassword
            });

            if (!result.Succeeded)
            {
                LoginMessageText.Text = result.Message;
                return;
            }

            // רכיב Session אחד מעביר את האסימון והמשתמש לקריאות השירות הבאות.
            _session.Start(result);
            WelcomeText.Text = $"{_currentUsername} | תפקיד: {RoleInHebrew(_currentRole)}";
            RoleHomeText.Text = _currentRole switch
            {
                "Admin" => "התחברת כמנהל מערכת. מכאן אפשר לנהל תפקידים וחסימות משתמשים.",
                "Manager" => "התחברת כמאמן. השתמש בניווט כדי לנהל שחקנים, קבוצות וסגלים.",
                _ => "התחברת כשחקן. אפשר לעיין בשחקנים, בקבוצות ולשמור מועדפים."
            };
            // מכאן קובעים אילו כפתורים כל תפקיד רואה. מי שינסה לעקוף את זה ייחסם בשרת.
            AdminPanel.Visibility = _currentRole == "Admin" ? Visibility.Visible : Visibility.Collapsed;
            AdminCardsPanel.Visibility = _currentRole == "Admin" ? Visibility.Visible : Visibility.Collapsed;
            OpenMatchesButton.Visibility = _currentRole is "Player" or "Manager" ? Visibility.Visible : Visibility.Collapsed;
            // זו התאמת תצוגה לנוחות המשתמש; WCF עדיין אוכף את התפקיד בכל מתודת C4.
            OpenCycle4Button.Visibility = _currentRole == "Manager" ? Visibility.Visible : Visibility.Collapsed;
            // כפתור הסקאוט גלוי למשתמשים מחוברים כדי להדגים שגם תפקיד לא מורשה נחסם ב־WCF.
            AiScoutButton.Visibility = Visibility.Visible;
            AiChatButton.Visibility = Visibility.Visible;
            PlayerTransferAttemptButton.Visibility = _currentRole == "Player" && _lastSavedTransfer is not null
                ? Visibility.Visible : Visibility.Collapsed;
            PlayerTransferStatus.Text = string.Empty;
            PlayerTransferStatus.Visibility = Visibility.Collapsed;
            AuthPanel.Visibility = Visibility.Collapsed;
            ContentBrowsePanel.Visibility = Visibility.Collapsed;
            GuestHomePanel.Visibility = Visibility.Collapsed;
            DashboardPanel.Visibility = Visibility.Visible;
            FavoritesTab.Visibility = _currentRole == "Player" ? Visibility.Visible : Visibility.Collapsed;
            ManagerToolsTab.Visibility = _currentRole == "Manager" ? Visibility.Visible : Visibility.Collapsed;
            AddFavoriteButton.Visibility = _currentRole == "Player" ? Visibility.Visible : Visibility.Collapsed;

            // לאדמין טוענים מיד את רשימת החשבונות.
            if (_currentRole == "Admin")
            {
                await RefreshManagedUsersAsync();
            }
        }
        catch (Exception exception)
        {
            LoginMessageText.Text = $"לא הצלחתי להתחבר לשירות. ודא ש־WCF פועל. פרטים: {exception.Message}";
        }
        finally
        {
            UpdateLoginValidation();
        }
    }

    /// <summary>לחיצה על „התנתק”. מבטלת את האסימון בשרת, מוחקת את הפרטים מהזיכרון וחוזרת לבית האורח.</summary>
    private async void Logout_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!string.IsNullOrEmpty(_sessionToken))
            {
                await _serviceClient.LogoutAsync(_sessionToken);
            }
        }
        catch
        {
            // אם WCF הופעל מחדש, גם ה־Session שבשרת כבר אינו קיים.
        }

        // מנקים הכול, כדי שהמשתמש הבא לא יראה נתונים של הקודם.
        _session.Clear();
        OpenMatchesButton.Visibility = Visibility.Collapsed;
        OpenCycle4Button.Visibility = Visibility.Collapsed;
        AiScoutButton.Visibility = Visibility.Collapsed;
        AiChatButton.Visibility = Visibility.Collapsed;
        PlayerTransferAttemptButton.Visibility = Visibility.Collapsed;
        PlayerTransferStatus.Visibility = Visibility.Collapsed;
        _cachedManagedUsers = [];
        AdminUsersList.ItemsSource = null;
        AdminPanel.Visibility = Visibility.Collapsed;
        AdminCardsPanel.Visibility = Visibility.Collapsed;
        DashboardPanel.Visibility = Visibility.Collapsed;
        AuthPanel.Visibility = Visibility.Collapsed;
        ContentBrowsePanel.Visibility = Visibility.Collapsed;
        GuestHomePanel.Visibility = Visibility.Visible;
        FavoritesTab.Visibility = Visibility.Collapsed;
        ManagerToolsTab.Visibility = Visibility.Collapsed;
        AddFavoriteButton.Visibility = Visibility.Collapsed;
        LoginMessageText.Text = string.Empty;
        LoginPasswordBox.Clear();
        LoginPasswordTextBox.Clear();
        LoginShowPasswordButton.IsChecked = false;
        LoginPasswordBox.Visibility = Visibility.Visible;
        LoginPasswordTextBox.Visibility = Visibility.Collapsed;
        _authentication.LoginPasswordTouched = false;
        UpdateLoginValidation();
    }

    /// <summary>האדמין לחץ „רענן רשימה”.</summary>
    private async void RefreshUsers_Click(object sender, RoutedEventArgs e) => await RefreshManagedUsersAsync();

    /// <summary>כרטיס „ניהול משתמשים”. טוענת את כל החשבונות.</summary>
    private async void AdminCardUsers_Click(object sender, RoutedEventArgs e)
    {
        AdminPanel.Header = "ניהול משתמשים";
        await RefreshManagedUsersAsync();
        AdminMessageText.Text = "ניהול חשבונות פעיל: יצירה, שינוי תפקיד, חסימה ומחיקה.";
    }

    /// <summary>כרטיס „בקרה”. מציגה רק חשבונות חסומים.</summary>
    private async void AdminCardControl_Click(object sender, RoutedEventArgs e)
    {
        AdminPanel.Header = "בקרה על חשבונות";
        await RefreshManagedUsersAsync();
        AdminUsersList.ItemsSource = _cachedManagedUsers.Where(user => user.IsBlocked).ToList();
        AdminMessageText.Text = $"חשבונות חסומים: {_cachedManagedUsers.Count(user => user.IsBlocked)}. בחר חשבון כדי לבטל חסימה.";
    }

    /// <summary>כרטיס „סטטיסטיקות”. סופרת כמה חשבונות יש מכל תפקיד.</summary>
    private async void AdminCardStats_Click(object sender, RoutedEventArgs e)
    {
        AdminPanel.Header = "סטטיסטיקת חשבונות";
        await RefreshManagedUsersAsync();
        AdminUsersList.ItemsSource = _cachedManagedUsers;
        var active = _cachedManagedUsers.Count(user => !user.IsBlocked);
        var players = _cachedManagedUsers.Count(user => user.Role == "Player");
        var managers = _cachedManagedUsers.Count(user => user.Role == "Manager");
        var admins = _cachedManagedUsers.Count(user => user.Role == "Admin");
        AdminMessageText.Text = $"סה״כ {_cachedManagedUsers.Count} חשבונות · פעילים {active} · שחקנים {players} · מאמנים {managers} · מנהלי מערכת {admins}.";
    }

    /// <summary>כרטיס „תקשורת”. מציג רק את רשימת המשתמשים. אין במערכת שליחת הודעות.</summary>
    private async void AdminCardCommunication_Click(object sender, RoutedEventArgs e)
    {
        AdminPanel.Header = "ספר משתמשים · תקשורת";
        await RefreshManagedUsersAsync();
        AdminUsersList.ItemsSource = _cachedManagedUsers;
        AdminMessageText.Text = "רשימת החשבונות נטענת מטבלת Users. במסד אין כתובות דוא״ל או הודעות, לכן לא מוצגת שליחת הודעות מדומה.";
    }

    /// <summary>מביאה מהשרת את כל החשבונות ומעדכנת את המספרים בכרטיסים.</summary>
    private async Task RefreshManagedUsersAsync()
    {
        try
        {
            var result = await _serviceClient.GetManagedUsersAsync(_sessionToken);
            AdminMessageText.Text = result.Message;
            _cachedManagedUsers = result.Succeeded ? result.Users : [];
            AdminUsersList.ItemsSource = result.Succeeded ? _cachedManagedUsers : null;
            AdminUsersCardValue.Text = $"{_cachedManagedUsers.Count} חשבונות";
            AdminControlCardValue.Text = $"{_cachedManagedUsers.Count(user => user.IsBlocked)} חסומים";
            AdminStatsCardValue.Text = $"{_cachedManagedUsers.Count(user => !user.IsBlocked)} פעילים";
            AdminCommunicationCardValue.Text = $"ספר משתמשים · {_cachedManagedUsers.Count}";
        }
        catch (Exception exception)
        {
            AdminMessageText.Text = $"לא הצלחתי לטעון משתמשים: {exception.Message}";
        }
    }

    /// <summary>האדמין בחר חשבון. מציגה את התפקיד שלו ומפעילה את כפתורי הפעולה.</summary>
    private void AdminUsersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AdminUsersList.SelectedItem is not ManagedUserDto selected)
        {
            ChangeRoleButton.IsEnabled = false;
            BlockUserButton.IsEnabled = false;
            DeleteManagedUserButton.IsEnabled = false;
            return;
        }

        AdminRoleComboBox.SelectedItem = AdminRoleComboBox.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Tag?.ToString(), selected.Role, StringComparison.Ordinal));
        BlockUserButton.Content = selected.IsBlocked ? "בטל חסימה" : "חסום משתמש";
        ChangeRoleButton.IsEnabled = true;
        BlockUserButton.IsEnabled = true;
        DeleteManagedUserButton.IsEnabled = true;
    }

    /// <summary>האדמין בחר תפקיד אחר ברשימה. מפעילה את הכפתור „עדכן תפקיד”.</summary>
    private void AdminRoleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ChangeRoleButton is null || AdminUsersList is null || sender is not ComboBox roleComboBox)
        {
            return;
        }

        ChangeRoleButton.IsEnabled =
            AdminUsersList.SelectedItem is ManagedUserDto &&
            roleComboBox.SelectedItem is ComboBoxItem;
    }

    /// <summary>לחיצה על „עדכן תפקיד”. שולחת לשרת את התפקיד החדש.</summary>
    private async void ChangeRole_Click(object sender, RoutedEventArgs e)
    {
        if (AdminUsersList.SelectedItem is not ManagedUserDto selected ||
            AdminRoleComboBox.SelectedItem is not ComboBoxItem roleItem)
        {
            return;
        }

        var result = await _serviceClient.UpdateUserRoleAsync(
            _sessionToken,
            selected.UserId,
            roleItem.Tag?.ToString() ?? string.Empty);
        AdminMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            await RefreshManagedUsersAsync();
        }
    }

    /// <summary>לחיצה על „חסום משתמש” או „בטל חסימה”. שולחת לשרת את המצב ההפוך מהנוכחי.</summary>
    private async void BlockUser_Click(object sender, RoutedEventArgs e)
    {
        if (AdminUsersList.SelectedItem is not ManagedUserDto selected)
        {
            return;
        }

        var result = await _serviceClient.SetUserBlockedAsync(
            _sessionToken,
            selected.UserId,
            !selected.IsBlocked);
        AdminMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            await RefreshManagedUsersAsync();
        }
    }

    /// <summary>כל הקלדה בטופס החשבון החדש. בודקת אותו שוב.</summary>
    private void AdminCreateInput_Changed(object sender, RoutedEventArgs e) => UpdateAdminCreateValidation();

    /// <summary>בחירת תפקיד לחשבון החדש. בודקת את הטופס שוב.</summary>
    private void AdminCreateRole_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateAdminCreateValidation();

    /// <summary>הכפתור „צור חשבון” נדלק רק כשהשם, הסיסמה והתפקיד תקינים.</summary>
    private void UpdateAdminCreateValidation()
    {
        if (CreateManagedUserButton is null || AdminNewRoleComboBox is null)
        {
            return;
        }

        var roleSelected = AdminNewRoleComboBox.SelectedItem is ComboBoxItem item &&
            item.Tag?.ToString() is "Player" or "Manager" or "Admin";
        CreateManagedUserButton.IsEnabled =
            AuthenticationViewModel.ValidateUsername(AdminNewUsernameTextBox.Text) is null &&
            AuthenticationViewModel.ValidatePassword(AdminNewPasswordBox.Password) is null &&
            roleSelected;
    }

    /// <summary>לחיצה על „צור חשבון”. שולחת לשרת חשבון חדש עם התפקיד שנבחר.</summary>
    private async void CreateManagedUser_Click(object sender, RoutedEventArgs e)
    {
        UpdateAdminCreateValidation();
        if (!CreateManagedUserButton.IsEnabled || AdminNewRoleComboBox.SelectedItem is not ComboBoxItem roleItem)
        {
            AdminMessageText.Text = "בדוק את שם המשתמש והסיסמה.";
            return;
        }

        CreateManagedUserButton.IsEnabled = false;
        var result = await _serviceClient.CreateManagedUserAsync(_sessionToken, new CreateManagedUserRequestDto
        {
            Username = AdminNewUsernameTextBox.Text.Trim(),
            Password = AdminNewPasswordBox.Password,
            Role = roleItem.Tag?.ToString() ?? string.Empty
        });
        AdminMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            AdminNewPasswordBox.Clear();
            await RefreshManagedUsersAsync();
        }

        UpdateAdminCreateValidation();
    }

    /// <summary>לחיצה על „מחק חשבון”. שואלת אם למחוק ואז שולחת לשרת.</summary>
    private async void DeleteManagedUser_Click(object sender, RoutedEventArgs e)
    {
        if (AdminUsersList.SelectedItem is not ManagedUserDto selected)
        {
            return;
        }

        var answer = MessageBox.Show(
            $"למחוק את החשבון של {selected.Username}?",
            "אישור מחיקת חשבון",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No,
            MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _serviceClient.DeleteManagedUserAsync(_sessionToken, selected.UserId);
        AdminMessageText.Text = result.Message;
        if (result.Succeeded)
        {
            await RefreshManagedUsersAsync();
        }
    }

    /// <summary>מתרגמת את שם התפקיד לעברית.</summary>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    private static string RoleInHebrew(string role) => role switch
    {
        "Admin" => "מנהל מערכת",
        "Manager" => "מאמן",
        _ => "שחקן"
    };
}

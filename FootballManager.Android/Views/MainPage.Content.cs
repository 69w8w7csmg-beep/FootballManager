// מטרה: מסך הניהול באפליקציה, חלק שני: שחקנים, קבוצות, סגלים, משחקים ומשתמשים.
// מי משתמש: הכפתורים בתפריט של MainPage.cs.
// פעולות: הצגת שחקנים, קבוצות, סגלים, משחקים, מועדפים וניהול משתמשים.
// תלויות: DTO מהספרייה המשותפת ופעולות WCF דרך WcfClient.
// התיקייה: Views = המסכים של האפליקציה.
// הכפתורים מוצגים לפי התפקיד, והשרת בודק את ההרשאה שוב.
// מושגים שחובה לדעת בקובץ הזה:
// - מחלקה חלקית (partial) = מחלקה אחת שמחולקת לכמה קבצים. בזמן הבנייה הם מתחברים למחלקה אחת.
// - פקדים ב־MAUI = Button כפתור, Entry תיבת הקלדה, Picker רשימת בחירה, Label טקסט, DatePicker תאריך.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - DTO (Data Transfer Object) = מחלקה שרק מעבירה נתונים בין הלקוח לשרת, בלי לוגיקה.
// - LINQ = סינון וחיפוש ברשימות בתוך הקוד, עם פעולות כמו Where, Select ו־Any.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.Contracts;

namespace FootballManager.AndroidClient.Views;

/// <summary>מחלקה חלקית (partial): ההמשך של MainPage: שחקנים, קבוצות, סגלים, משחקים ומשתמשים.</summary>
public sealed partial class MainPage
{
    /// <summary>מסך השחקנים או המועדפים. שחקן רואה כפתור מועדפים, ומאמן רואה עריכה ומחיקה.</summary>
    /// <param name="favorites">true = להציג רק מועדפים. false = להציג את כל השחקנים.</param>
    private async Task ShowPlayersAsync(bool favorites)
    {
        StartScreen(favorites ? "המועדפים שלי" : "שחקנים");
        var result = favorites
            ? await _service.CallAsync<PlayersResponseDto>("GetMyFavorites", ("sessionToken", _token))
            : await GetPlayersAsync();
        if (!result.Succeeded) { SetNotice(result.Message, true); return; }
        if (_role == "Manager" && !favorites)
            _screen.Children.Add(Button("שחקן חדש", () => EditPlayer(new()), primary: true));
        if (result.Players.Count == 0) SetNotice("אין שחקנים להצגה.");
        foreach (var player in result.Players)
        {
            var card = Card($"{player.FirstName} {player.LastName}", $"{player.Position} · דירוג {player.Rating}");
            if (_role == "Player")
                card.Children.Add(AsyncButton(favorites ? "הסר מהמועדפים" : "הוסף למועדפים", async () =>
                {
                    await ChangeAsync(favorites ? "RemoveFavorite" : "AddFavorite", () => ShowPlayersAsync(favorites),
                        ("playerId", player.PlayerId));
                }));
            if (_role == "Manager" && !favorites)
            {
                card.Children.Add(Button("ערוך שחקן", () => EditPlayer(player)));
                card.Children.Add(AsyncButton("מחק שחקן", () => DeleteAsync("DeletePlayer", "playerId", player.PlayerId,
                    () => ShowPlayersAsync(false))));
            }
        }
    }

    /// <summary>טופס להוספת שחקן או לעריכה. „שמור שחקן” שולח לשרת.</summary>
    /// <param name="player">השחקן שנבחר.</param>
    private void EditPlayer(PlayerDto player)
    {
        StartScreen(player.PlayerId == 0 ? "שחקן חדש" : "עריכת שחקן");
        var first = Field("שם פרטי", player.FirstName);
        var last = Field("שם משפחה", player.LastName);
        // העמדה נבחרת מרשימה. המשתמש רואה עברית, ולשרת נשלח הערך באנגלית שבאותו מקום במערך.
        string[] positions = ["Goalkeeper", "Defender", "Midfielder", "Forward"];
        var position = Choice("עמדה", new[] { "שוער", "הגנה", "קישור", "התקפה" }, Array.IndexOf(positions, player.Position));
        var values = new[] { ("גיל", player.Age), ("דירוג", player.Rating), ("מהירות", player.Speed),
            ("בעיטה", player.Shooting), ("מסירה", player.Passing), ("הגנה", player.Defense) };
        var entries = values.Select(field => Field(field.Item1, field.Item2.ToString(), number: true)).ToArray();
        _screen.Children.Add(AsyncButton("שמור שחקן", async () =>
        {
            // בודקים שכל השדות המספריים הם באמת מספרים.
            var data = new int[entries.Length];
            for (var i = 0; i < entries.Length; i++)
            {
                if (!int.TryParse(entries[i].Text, out data[i]))
                {
                    SetNotice("יש למלא גיל ודירוגים במספרים שלמים.", true);
                    return;
                }
            }
            if (position.SelectedIndex < 0)
            {
                SetNotice("יש לבחור עמדה.", true);
                return;
            }
            var updated = new PlayerDto { PlayerId = player.PlayerId, FirstName = first.Text ?? "", LastName = last.Text ?? "",
                Position = positions[position.SelectedIndex], Age = data[0], Rating = data[1], Speed = data[2], Shooting = data[3],
                Passing = data[4], Defense = data[5] };
            await ChangeAsync("SavePlayer", () => ShowPlayersAsync(false), ("player", updated));
        }, primary: true));
    }

    /// <summary>מסך הקבוצות. „פתח סגל” לכולם, עריכה ומחיקה למאמן.</summary>
    private async Task ShowTeamsAsync()
    {
        StartScreen("קבוצות וסגלים");
        var result = await _service.CallAsync<TeamsResponseDto>("GetTeams");
        if (!result.Succeeded) { SetNotice(result.Message, true); return; }
        if (_role == "Manager") _screen.Children.Add(Button("קבוצה חדשה", () => EditTeam(new()), primary: true));
        if (result.Teams.Count == 0) SetNotice("לא נמצאו קבוצות.");
        foreach (var team in result.Teams)
        {
            var card = Card(team.Name, $"{team.Country} · {team.League}");
            card.Children.Add(AsyncButton("פתח סגל", () => ShowRosterAsync(team)));
            if (_role != "Manager") continue;
            card.Children.Add(Button("ערוך קבוצה", () => EditTeam(team)));
            card.Children.Add(AsyncButton("מחק קבוצה", () => DeleteAsync("DeleteTeam", "teamId", team.TeamId, ShowTeamsAsync)));
        }
    }

    /// <summary>טופס להוספת קבוצה או לעריכה.</summary>
    /// <param name="team">הקבוצה שנבחרה.</param>
    private void EditTeam(TeamDto team)
    {
        StartScreen(team.TeamId == 0 ? "קבוצה חדשה" : "עריכת קבוצה");
        var name = Field("שם קבוצה", team.Name);
        var country = Field("מדינה", team.Country);
        var league = Field("ליגה", team.League);
        var budget = Field("תקציב", team.Budget.ToString(), number: true);
        _screen.Children.Add(AsyncButton("שמור קבוצה", async () =>
        {
            if (!decimal.TryParse(budget.Text, out var amount)) { SetNotice("תקציב צריך להיות מספר.", true); return; }
            await ChangeAsync("SaveTeam", ShowTeamsAsync, ("team", new TeamDto
                { TeamId = team.TeamId, Name = name.Text ?? "", Country = country.Text ?? "", League = league.Text ?? "", Budget = amount }));
        }, primary: true));
    }

    /// <summary>הסגל של קבוצה. מאמן יכול להוסיף ולהסיר שחקנים.</summary>
    /// <param name="team">הקבוצה שנבחרה.</param>
    private async Task ShowRosterAsync(TeamDto team)
    {
        StartScreen("סגל " + team.Name);
        var result = await _service.CallAsync<PlayersResponseDto>("GetTeamRoster", ("teamId", team.TeamId));
        if (!result.Succeeded) { SetNotice(result.Message, true); return; }
        if (_role == "Manager")
        {
            var all = await GetPlayersAsync();
            // Where הוא LINQ: משאיר לבחירה רק שחקנים שעוד לא בסגל.
            var assigned = result.Players.Select(p => p.PlayerId).ToHashSet();
            var available = all.Players.Where(p => !assigned.Contains(p.PlayerId)).ToList();
            if (available.Count > 0)
            {
                var pick = Choice("בחר שחקן לשיוך", available);
                _screen.Children.Add(AsyncButton("הוסף לסגל", async () =>
                {
                    if (pick.SelectedItem is PlayerDto player)
                        await ChangeAsync("AddPlayerToTeam", () => ShowRosterAsync(team),
                            ("teamId", team.TeamId), ("playerId", player.PlayerId));
                    else SetNotice("בחר שחקן לפני השיוך.", true);
                }, primary: true));
            }
        }
        foreach (var player in result.Players)
        {
            var card = Card($"{player.FirstName} {player.LastName}", player.Position);
            if (_role == "Manager")
                card.Children.Add(AsyncButton("הסר מהסגל", () => ChangeAsync("RemovePlayerFromTeam", () => ShowRosterAsync(team),
                    ("teamId", team.TeamId), ("playerId", player.PlayerId))));
        }
        if (result.Players.Count == 0) _screen.Children.Add(Text("אין שחקנים בסגל.", 15));
    }

    /// <summary>מסך המשחקים. מאמן יכול להוסיף, לעדכן ולמחוק.</summary>
    private async Task ShowMatchesAsync()
    {
        StartScreen("משחקים ותוצאות");
        var result = await _service.CallAsync<MatchesResponseDto>("GetMatches",
            ("sessionToken", _token), ("searchText", ""), ("matchDate", null));
        if (!result.Succeeded) { SetNotice(result.Message, true); return; }
        if (_role == "Manager") _screen.Children.Add(AsyncButton("משחק חדש", () => EditMatchAsync(new()), primary: true));
        if (result.Matches.Count == 0) SetNotice("לא נמצאו משחקים.");
        foreach (var match in result.Matches)
        {
            var card = Card($"{match.HomeTeamName} מול {match.AwayTeamName}",
                $"{match.MatchDate:dd/MM/yyyy} · {match.HomeScore} : {match.AwayScore}");
            if (_role != "Manager") continue;
            card.Children.Add(AsyncButton("עדכן משחק", () => EditMatchAsync(match)));
            card.Children.Add(AsyncButton("מחק משחק", () => DeleteAsync("DeleteMatch", "matchId", match.MatchId, ShowMatchesAsync)));
        }
    }

    /// <summary>טופס משחק: שתי קבוצות, תאריך (DatePicker) ותוצאה.</summary>
    /// <param name="match">פרטי המשחק: תאריך, שתי הקבוצות והשערים.</param>
    private async Task EditMatchAsync(MatchDto match)
    {
        StartScreen(match.MatchId == 0 ? "משחק חדש" : "עריכת משחק");
        var response = await _service.CallAsync<TeamsResponseDto>("GetTeams");
        if (!response.Succeeded) { SetNotice(response.Message, true); return; }
        var teams = response.Teams;
        var home = Choice("קבוצת בית", teams, teams.FindIndex(t => t.TeamId == match.HomeTeamId));
        var away = Choice("קבוצת חוץ", teams, teams.FindIndex(t => t.TeamId == match.AwayTeamId));
        _screen.Children.Add(Text("תאריך המשחק", 14));
        var date = new DatePicker { Date = match.MatchId == 0 ? DateTime.Today : match.MatchDate,
            TextColor = Light, BackgroundColor = Panel };
        _screen.Children.Add(date);
        var homeScore = Field("שערי בית", match.HomeScore.ToString(), number: true);
        var awayScore = Field("שערי חוץ", match.AwayScore.ToString(), number: true);
        _screen.Children.Add(AsyncButton("שמור משחק", async () =>
        {
            if (home.SelectedItem is not TeamDto h || away.SelectedItem is not TeamDto a || h.TeamId == a.TeamId ||
                !int.TryParse(homeScore.Text, out var x) || x < 0 || !int.TryParse(awayScore.Text, out var y) || y < 0)
            {
                SetNotice("בחר שתי קבוצות שונות והזן תוצאה תקינה.", true);
                return;
            }
            await ChangeAsync("SaveMatch", ShowMatchesAsync, ("match", new MatchDto { MatchId = match.MatchId,
                HomeTeamId = h.TeamId, AwayTeamId = a.TeamId, MatchDate = date.Date, HomeScore = x, AwayScore = y }));
        }, primary: true));
    }

    /// <summary>מסך האדמין: שינוי תפקיד, חסימה ומחיקה של חשבונות.</summary>
    private async Task ShowUsersAsync()
    {
        StartScreen("ניהול משתמשים");
        var result = await _service.CallAsync<ManagedUsersResponseDto>("GetManagedUsers", ("sessionToken", _token));
        if (!result.Succeeded) { SetNotice(result.Message, true); return; }
        _screen.Children.Add(Button("יצירת משתמש", () => EditUser(null), primary: true));
        foreach (var user in result.Users)
        {
            var card = Card(user.Username, $"{RoleLabel(user.Role)} · {(user.IsBlocked ? "חסום" : "פעיל")}");
            card.Children.Add(Button("שנה תפקיד", () => EditUser(user)));
            card.Children.Add(AsyncButton(user.IsBlocked ? "בטל חסימה" : "חסום", () => ChangeAsync("SetUserBlocked",
                ShowUsersAsync, ("userId", user.UserId), ("isBlocked", !user.IsBlocked))));
            card.Children.Add(AsyncButton("מחק חשבון", () => DeleteAsync("DeleteManagedUser", "userId", user.UserId, ShowUsersAsync)));
        }
    }

    /// <summary>טופס ליצירת חשבון או לשינוי תפקיד. user ריק אומר חשבון חדש.</summary>
    /// <param name="user">החשבון שנבחר, או null כשיוצרים חשבון חדש.</param>
    private void EditUser(ManagedUserDto? user)
    {
        StartScreen(user is null ? "יצירת משתמש" : $"תפקיד של {user.Username}");
        var name = user is null ? Field("שם משתמש") : null;
        var password = user is null ? Field("סיסמה", secret: true) : null;
        var roles = new[] { "Player", "Manager", "Admin" };
        var role = Choice("תפקיד", roles, user is null ? 0 : Array.IndexOf(roles, user.Role));
        _screen.Children.Add(AsyncButton("שמור", async () =>
        {
            if (role.SelectedItem is not string selected) { SetNotice("יש לבחור תפקיד.", true); return; }
            if (user is not null)
            {
                await ChangeAsync("UpdateUserRole", ShowUsersAsync, ("userId", user.UserId), ("role", selected));
                return;
            }
            var username = name?.Text?.Trim() ?? "";
            var pass = password?.Text ?? "";
            if (!ValidUsername(username) || pass.Length is < 8 or > 128)
            { SetNotice("יש להזין שם משתמש תקין וסיסמה בת 8 עד 128 תווים.", true); return; }
            await ChangeAsync("CreateManagedUser", ShowUsersAsync, ("request", new CreateManagedUserRequestDto
                { Username = username, Password = pass, Role = selected }));
        }, primary: true));
    }

    /// <summary>שואלת „למחוק את הרשומה?” ורק אז שולחת מחיקה לשרת.</summary>
    /// <param name="operation">שם הפעולה, כמו שהוא כתוב בחוזה (Service Contract).</param>
    /// <param name="key">שם הפרמטר של המפתח, למשל playerId.</param>
    /// <param name="id">המספר של הרשומה שמוחקים.</param>
    /// <param name="reload">Delegate: הפעולה שטוענת את הרשימה מחדש אחרי שינוי.</param>
    private async Task DeleteAsync(string operation, string key, int id, Func<Task> reload)
    {
        if (await DisplayAlert("מחיקת רשומה", "למחוק את הרשומה מהמערכת?", "מחק", "ביטול"))
            await ChangeAsync(operation, reload, (key, id));
    }

    /// <summary>שולחת כל שינוי לשרת עם האסימון, מרעננת את המסך ומציגה את ההודעה. reload הוא Delegate: הפעולה שמרעננת את המסך.</summary>
    /// <param name="operation">שם הפעולה, כמו שהוא כתוב בחוזה (Service Contract).</param>
    /// <param name="reload">Delegate: הפעולה שטוענת את הרשימה מחדש אחרי שינוי.</param>
    /// <param name="fields">שאר הפרמטרים שנשלחים עם האסימון.</param>
    private async Task ChangeAsync(string operation, Func<Task> reload, params (string Name, object? Value)[] fields)
    {
        var arguments = new (string Name, object? Value)[] { ("sessionToken", _token) }.Concat(fields).ToArray();
        var result = await _service.CallAsync<OperationResultDto>(operation, arguments);
        if (result.Succeeded) await reload();
        SetNotice(result.Message, !result.Succeeded);
    }

    /// <summary>מביאה את כל השחקנים, בלי סינון.</summary>
    /// <returns>רשימת השחקנים, או הודעת שגיאה.</returns>
    private Task<PlayersResponseDto> GetPlayersAsync() => _service.CallAsync<PlayersResponseDto>("GetPlayers",
        ("searchText", ""), ("position", ""), ("minimumRating", 0), ("maximumRating", 100));

    /// <summary>בונה כרטיס עם כותרת ופרטים. הכפתורים נוספים אליו אחר כך.</summary>
    /// <param name="title">הטקסט שמוצג.</param>
    /// <param name="details">שורת הפרטים שמתחת לכותרת.</param>
    private VerticalStackLayout Card(string title, string details)
    {
        var headline = Text(title, 18, Amber);
        headline.FontAttributes = FontAttributes.Bold;
        var content = new VerticalStackLayout { Spacing = 8, Children = { headline, Text(details, 15) } };
        _screen.Children.Add(new Border { BackgroundColor = Panel, StrokeThickness = 0,
            Padding = new Thickness(13, 10), Content = content });
        return content;
    }
}

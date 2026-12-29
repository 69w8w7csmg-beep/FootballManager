// מטרה: כל הפעולות על שחקנים, קבוצות, סגלים ומועדפים במסד הנתונים.
// מי משתמש: FootballManagerService.
// פעולות: GetPlayers, GetTeams, GetFavorites ופעולות השמירה.
// תלויות: AccessDatabase ו־OleDb.
// התיקייה: Data = הקוד שמדבר עם מסד הנתונים Access.
// מושגים שחובה לדעת בקובץ הזה:
// - Repository = מחלקה שכל תפקידה לדבר עם טבלאות במסד. שאר הקוד לא כותב SQL.
// - SQL ו־CRUD = SQL היא השפה של מסד הנתונים: INSERT מוסיף, SELECT קורא, UPDATE מעדכן, DELETE מוחק. ארבע הפעולות יחד נקראות CRUD.
// - פרמטר ו־SQL Injection = סימן השאלה בשאילתה הוא פרמטר. הערך נשלח בנפרד, ולכן משתמש לא יכול להכניס פקודת SQL דרך שדה קלט.
// - JOIN = מחבר בשאילתה כמה טבלאות לפי המפתח, למשל כדי להציג שם של קבוצה ולא מספר.
// - קשרים בין טבלאות = יחיד לרבים: קבוצה אחת מופיעה בהרבה משחקים. רבים לרבים: שחקנים וקבוצות, דרך טבלה מקשרת.
// - using = סוגר לבד משאב בסוף השימוש, למשל חיבור למסד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using FootballManager.Contracts;

namespace FootballManager.WCF.Data;

/// <summary>Repository: כותבת SQL על הטבלאות Players, Teams, TeamPlayers ו־Favorites.</summary>
public sealed class AccessFootballRepository
{
    // ממנו פותחים חיבור למסד.
    private readonly AccessDatabase _database;

    /// <summary>פעולה בונה (constructor): מקבלת את החיבור למסד ושומרת אותו (הזרקת תלויות).</summary>
    public AccessFootballRepository(AccessDatabase database)
    {
        _database = database;
    }

    /// <summary>שאילתת SELECT עם תנאים (WHERE) לפי הסינון שהמשתמש בחר: שם, עמדה וטווח דירוג.</summary>
    /// <param name="searchText">שם או חלק משם. ריק = בלי סינון.</param>
    /// <param name="position">העמדה באנגלית. ריק = כל העמדות.</param>
    /// <param name="minimumRating">הדירוג הנמוך ביותר.</param>
    /// <param name="maximumRating">הדירוג הגבוה ביותר.</param>
    /// <returns>רשימה של PlayerDto. אם לא נמצא אף שחקן, הרשימה ריקה.</returns>
    public IReadOnlyList<PlayerDto> GetPlayers(string searchText, string position, int minimumRating, int maximumRating)
    {
        // בונים את התנאים של WHERE. הדירוג תמיד קיים, ושאר התנאים נוספים רק אם המשתמש מילא אותם.
        var conditions = new List<string> { "[Rating] BETWEEN ? AND ?" };
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand();
        command.Connection = connection;
        // OleDb ממלא את סימני השאלה (הפרמטרים) לפי הסדר, ולא לפי השם.
        command.Parameters.AddWithValue("@MinimumRating", minimumRating);
        command.Parameters.AddWithValue("@MaximumRating", maximumRating);

        // LIKE עם אחוז משני הצדדים מוצא את הטקסט בכל מקום בשם.
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            // הסוגריים חשובים: בלעדיהם, חיפוש לפי שם משפחה היה מתעלם מהסינון לפי דירוג.
            conditions.Add("([FirstName] LIKE ? OR [LastName] LIKE ?)");
            var searchPattern = $"%{searchText.Trim()}%";
            command.Parameters.AddWithValue("@FirstNameSearch", searchPattern);
            command.Parameters.AddWithValue("@LastNameSearch", searchPattern);
        }

        // סינון לפי עמדה. השם חייב להיות זהה לערך שבמסד, למשל Goalkeeper.
        if (!string.IsNullOrWhiteSpace(position))
        {
            conditions.Add("[Position] = ?");
            command.Parameters.AddWithValue("@Position", position.Trim());
        }

        command.CommandText =
            "SELECT [PlayerId], [FirstName], [LastName], [Age], [Position], [Rating], " +
            "[Speed], [Shooting], [Passing], [Defense] FROM [Players] WHERE " +
            string.Join(" AND ", conditions) + " ORDER BY [LastName], [FirstName]";

        using var reader = command.ExecuteReader();
        var players = new List<PlayerDto>();
        // reader עובר על התוצאות רשומה אחרי רשומה. כל רשומה הופכת לעצם מסוג PlayerDto.
        while (reader.Read())
        {
            players.Add(ReadPlayer(reader));
        }

        return players;
    }

    /// <summary>מחפשת שחקן אחד לפי המספר שלו. מחזירה null אם אין כזה.</summary>
    /// <param name="playerId">מספר השחקן.</param>
    /// <returns>השחקן, או null אם הוא לא קיים.</returns>
    public PlayerDto? FindPlayer(int playerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT [PlayerId], [FirstName], [LastName], [Age], [Position], [Rating], " +
            "[Speed], [Shooting], [Passing], [Defense] FROM [Players] WHERE [PlayerId] = ?", connection);
        command.Parameters.Add("@PlayerId", OleDbType.Integer).Value = playerId;
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadPlayer(reader) : null;
    }

    /// <summary>מכניסה נתוני דוגמה: 3 קבוצות, 12 שחקנים וסגלים. מה שכבר קיים לא נוסף שוב.</summary>
    public void SeedDemoContent()
    {
        var teams = new[]
        {
            new TeamDto { Name = "מכבי נתניה", Country = "ישראל", League = "ליגת העל", Budget = 1250000m },
            new TeamDto { Name = "הפועל חיפה", Country = "ישראל", League = "ליגת העל", Budget = 980000m },
            new TeamDto { Name = "בני סכנין", Country = "ישראל", League = "ליגת העל", Budget = 760000m }
        };
        // גרסה ישנה שמרה את השמות באנגלית. כאן הם מתחלפים לשמות בעברית.
        var previousNames = new[] { "Maccabi Netanya", "Hapoel Haifa", "Bnei Sakhnin" };
        for (var index = 0; index < teams.Length; index++)
        {
            var team = teams[index];
            var existingTeams = GetTeams();
            if (existingTeams.Any(existing => existing.Name == team.Name))
            {
                continue;
            }

            // משנים רק את השם. המפתח הראשי נשאר אותו דבר, ולכן הקשרים לסגל ולמשחקים לא נפגעים.
            var previous = existingTeams.FirstOrDefault(existing => existing.Name == previousNames[index]);
            if (previous is not null)
            {
                previous.Name = team.Name;
                previous.Country = team.Country;
                previous.League = team.League;
                SaveTeam(previous);
                continue;
            }

            SaveTeam(team);
        }

        var players = new[]
        {
            new PlayerDto { FirstName = "Noam", LastName = "Levi", Age = 24, Position = "Goalkeeper", Rating = 78, Speed = 62, Shooting = 30, Passing = 66, Defense = 80 },
            new PlayerDto { FirstName = "Omer", LastName = "Cohen", Age = 22, Position = "Defender", Rating = 76, Speed = 75, Shooting = 42, Passing = 70, Defense = 79 },
            new PlayerDto { FirstName = "Daniel", LastName = "Mizrahi", Age = 27, Position = "Defender", Rating = 81, Speed = 72, Shooting = 48, Passing = 76, Defense = 84 },
            new PlayerDto { FirstName = "Eitan", LastName = "Barak", Age = 21, Position = "Midfielder", Rating = 74, Speed = 77, Shooting = 65, Passing = 78, Defense = 66 },
            new PlayerDto { FirstName = "Ariel", LastName = "Peretz", Age = 25, Position = "Midfielder", Rating = 83, Speed = 82, Shooting = 79, Passing = 85, Defense = 70 },
            new PlayerDto { FirstName = "Yarden", LastName = "Shahar", Age = 23, Position = "Forward", Rating = 80, Speed = 87, Shooting = 82, Passing = 72, Defense = 40 },
            new PlayerDto { FirstName = "Itay", LastName = "Dahan", Age = 26, Position = "Forward", Rating = 77, Speed = 84, Shooting = 79, Passing = 68, Defense = 43 },
            new PlayerDto { FirstName = "Lior", LastName = "Avraham", Age = 20, Position = "Defender", Rating = 72, Speed = 74, Shooting = 39, Passing = 67, Defense = 75 },
            new PlayerDto { FirstName = "Matan", LastName = "Azulay", Age = 28, Position = "Goalkeeper", Rating = 79, Speed = 60, Shooting = 28, Passing = 69, Defense = 82 },
            new PlayerDto { FirstName = "Yuval", LastName = "Nissim", Age = 24, Position = "Midfielder", Rating = 75, Speed = 76, Shooting = 67, Passing = 77, Defense = 69 },
            new PlayerDto { FirstName = "Roi", LastName = "Sasson", Age = 22, Position = "Forward", Rating = 73, Speed = 85, Shooting = 76, Passing = 65, Defense = 39 },
            new PlayerDto { FirstName = "Gal", LastName = "Malka", Age = 27, Position = "Defender", Rating = 78, Speed = 70, Shooting = 44, Passing = 73, Defense = 81 }
        };
        var existingPlayers = GetPlayers(string.Empty, string.Empty, 0, 100).ToList();
        foreach (var player in players)
        {
            if (!existingPlayers.Any(existing => existing.FirstName == player.FirstName && existing.LastName == player.LastName))
            {
                SavePlayer(player);
                existingPlayers.Add(player);
            }
        }

        var allTeams = GetTeams();
        var allPlayers = GetPlayers(string.Empty, string.Empty, 0, 100);
        // מי משחק באיזו קבוצה.
        var assignments = new[]
        {
            (Team: "מכבי נתניה", Players: new[] { "Noam Levi", "Omer Cohen", "Daniel Mizrahi", "Eitan Barak" }),
            (Team: "הפועל חיפה", Players: new[] { "Ariel Peretz", "Yarden Shahar", "Itay Dahan", "Lior Avraham" }),
            (Team: "בני סכנין", Players: new[] { "Matan Azulay", "Yuval Nissim", "Roi Sasson", "Gal Malka" })
        };
        foreach (var assignment in assignments)
        {
            var team = allTeams.Single(existing => existing.Name == assignment.Team);
            var rosterIds = GetTeamRoster(team.TeamId).Select(player => player.PlayerId).ToHashSet();
            foreach (var fullName in assignment.Players)
            {
                var player = allPlayers.Single(existing => $"{existing.FirstName} {existing.LastName}" == fullName);
                if (!rosterIds.Contains(player.PlayerId))
                {
                    AddPlayerToTeam(team.TeamId, player.PlayerId);
                }
            }
        }
    }

    /// <summary>שאילתת SELECT על כל הקבוצות. ORDER BY ממיין לפי סדר האלף־בית.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public IReadOnlyList<TeamDto> GetTeams()
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT [TeamId], [Name], [Country], [League], [Budget] FROM [Teams] ORDER BY [Name]",
            connection);
        using var reader = command.ExecuteReader();
        var teams = new List<TeamDto>();
        while (reader.Read())
        {
            teams.Add(ReadTeam(reader));
        }

        return teams;
    }

    /// <summary>מחזירה את השחקנים של קבוצה אחת (סגל). INNER JOIN מחבר בין Players לטבלה המקשרת TeamPlayers.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <returns>הרשימה שנמצאה.</returns>
    public IReadOnlyList<PlayerDto> GetTeamRoster(int teamId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT P.[PlayerId], P.[FirstName], P.[LastName], P.[Age], P.[Position], P.[Rating], " +
            "P.[Speed], P.[Shooting], P.[Passing], P.[Defense] " +
            "FROM [Players] AS P INNER JOIN [TeamPlayers] AS TP ON P.[PlayerId] = TP.[PlayerId] " +
            "WHERE TP.[TeamId] = ? AND TP.[EndDate] IS NULL ORDER BY P.[Position], P.[LastName]",
            connection);
        command.Parameters.AddWithValue("@TeamId", teamId);
        using var reader = command.ExecuteReader();
        var players = new List<PlayerDto>();
        while (reader.Read())
        {
            players.Add(ReadPlayer(reader));
        }

        return players;
    }

    /// <summary>מחזירה את המועדפים של משתמש אחד. INNER JOIN מחבר בין Players לטבלה המקשרת Favorites.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    /// <returns>הרשימה שנמצאה.</returns>
    public IReadOnlyList<PlayerDto> GetFavorites(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT P.[PlayerId], P.[FirstName], P.[LastName], P.[Age], P.[Position], P.[Rating], " +
            "P.[Speed], P.[Shooting], P.[Passing], P.[Defense] " +
            "FROM [Players] AS P INNER JOIN [Favorites] AS F ON P.[PlayerId] = F.[PlayerId] " +
            "WHERE F.[UserId] = ? ORDER BY P.[LastName], P.[FirstName]",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        using var reader = command.ExecuteReader();
        var players = new List<PlayerDto>();
        while (reader.Read())
        {
            players.Add(ReadPlayer(reader));
        }

        return players;
    }

    /// <summary>שומרת שחקן. אם המספר שלו 0 הוא חדש (INSERT), אחרת מעדכנים אותו (UPDATE).</summary>
    /// <param name="player">פרטי השחקן.</param>
    public bool SavePlayer(PlayerDto player)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand { Connection = connection };
        if (player.PlayerId == 0)
        {
            command.CommandText =
                "INSERT INTO [Players] ([FirstName], [LastName], [Age], [Position], [Rating], [Speed], [Shooting], [Passing], [Defense]) " +
                "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)";
        }
        else
        {
            command.CommandText =
                "UPDATE [Players] SET [FirstName] = ?, [LastName] = ?, [Age] = ?, [Position] = ?, [Rating] = ?, " +
                "[Speed] = ?, [Shooting] = ?, [Passing] = ?, [Defense] = ? WHERE [PlayerId] = ?";
        }

        AddPlayerValues(command, player);
        if (player.PlayerId != 0)
        {
            command.Parameters.AddWithValue("@PlayerId", player.PlayerId);
        }

        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת DELETE: מוחקת שחקן. המפתח הזר חוסם מחיקה של שחקן שיש לו סטטיסטיקה או העברה.</summary>
    /// <param name="playerId">מספר השחקן.</param>
    public bool DeletePlayer(int playerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand("DELETE FROM [Players] WHERE [PlayerId] = ?", connection);
        command.Parameters.AddWithValue("@PlayerId", playerId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>שומרת קבוצה. אם המספר שלה 0 היא חדשה (INSERT), אחרת מעדכנים אותה (UPDATE).</summary>
    /// <param name="team">פרטי הקבוצה.</param>
    public bool SaveTeam(TeamDto team)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand { Connection = connection };
        if (team.TeamId == 0)
        {
            command.CommandText =
                "INSERT INTO [Teams] ([Name], [Country], [League], [Budget]) VALUES (?, ?, ?, ?)";
        }
        else
        {
            command.CommandText =
                "UPDATE [Teams] SET [Name] = ?, [Country] = ?, [League] = ?, [Budget] = ? WHERE [TeamId] = ?";
        }

        command.Parameters.AddWithValue("@Name", team.Name);
        command.Parameters.AddWithValue("@Country", team.Country);
        command.Parameters.AddWithValue("@League", team.League);
        command.Parameters.AddWithValue("@Budget", team.Budget);
        if (team.TeamId != 0)
        {
            command.Parameters.AddWithValue("@TeamId", team.TeamId);
        }

        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת DELETE: מוחקת קבוצה. המפתח הזר חוסם מחיקה של קבוצה שמופיעה במשחק או בהעברה.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    public bool DeleteTeam(int teamId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand("DELETE FROM [Teams] WHERE [TeamId] = ?", connection);
        command.Parameters.AddWithValue("@TeamId", teamId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת INSERT: מוסיפה רשומה לטבלה המקשרת Favorites, עם המשתמש והשחקן.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="playerId">מספר השחקן.</param>
    public void AddFavorite(int userId, int playerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "INSERT INTO [Favorites] ([UserId], [PlayerId]) VALUES (?, ?)",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        command.Parameters.AddWithValue("@PlayerId", playerId);
        command.ExecuteNonQuery();
    }

    /// <summary>מוחקת את השורה מהמועדפים. השחקן עצמו נשאר.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="playerId">מספר השחקן.</param>
    public bool RemoveFavorite(int userId, int playerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "DELETE FROM [Favorites] WHERE [UserId] = ? AND [PlayerId] = ?",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        command.Parameters.AddWithValue("@PlayerId", playerId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת INSERT: מוסיפה רשומה לטבלה המקשרת TeamPlayers, עם תאריך ההתחלה של היום.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    public void AddPlayerToTeam(int teamId, int playerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "INSERT INTO [TeamPlayers] ([TeamId], [PlayerId], [StartDate], [EndDate]) VALUES (?, ?, ?, NULL)",
            connection);
        command.Parameters.AddWithValue("@TeamId", teamId);
        command.Parameters.AddWithValue("@PlayerId", playerId);
        command.Parameters.AddWithValue("@StartDate", DateTime.Today);
        command.ExecuteNonQuery();
    }

    /// <summary>מוחקת את השיוך של השחקן לקבוצה. השחקן עצמו נשאר.</summary>
    /// <param name="teamId">מספר הקבוצה.</param>
    /// <param name="playerId">מספר השחקן.</param>
    public bool RemovePlayerFromTeam(int teamId, int playerId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "DELETE FROM [TeamPlayers] WHERE [TeamId] = ? AND [PlayerId] = ?",
            connection);
        command.Parameters.AddWithValue("@TeamId", teamId);
        command.Parameters.AddWithValue("@PlayerId", playerId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>ממלאת את הפרמטרים של שחקן. הסדר חייב להיות כמו הסדר של סימני השאלה ב־SQL.</summary>
    /// <param name="player">פרטי השחקן.</param>
    private static void AddPlayerValues(OleDbCommand command, PlayerDto player)
    {
        command.Parameters.AddWithValue("@FirstName", player.FirstName);
        command.Parameters.AddWithValue("@LastName", player.LastName);
        command.Parameters.AddWithValue("@Age", player.Age);
        command.Parameters.AddWithValue("@Position", player.Position);
        command.Parameters.AddWithValue("@Rating", player.Rating);
        command.Parameters.AddWithValue("@Speed", player.Speed);
        command.Parameters.AddWithValue("@Shooting", player.Shooting);
        command.Parameters.AddWithValue("@Passing", player.Passing);
        command.Parameters.AddWithValue("@Defense", player.Defense);
    }

    /// <summary>הופכת רשומה שחזרה מהמסד לעצם מסוג PlayerDto.</summary>
    private static PlayerDto ReadPlayer(OleDbDataReader reader) => new()
    {
        PlayerId = Convert.ToInt32(reader["PlayerId"]),
        FirstName = Convert.ToString(reader["FirstName"]) ?? string.Empty,
        LastName = Convert.ToString(reader["LastName"]) ?? string.Empty,
        Age = Convert.ToInt32(reader["Age"]),
        Position = Convert.ToString(reader["Position"]) ?? string.Empty,
        Rating = Convert.ToInt32(reader["Rating"]),
        Speed = Convert.ToInt32(reader["Speed"]),
        Shooting = Convert.ToInt32(reader["Shooting"]),
        Passing = Convert.ToInt32(reader["Passing"]),
        Defense = Convert.ToInt32(reader["Defense"])
    };

    /// <summary>הופכת רשומה שחזרה מהמסד לעצם מסוג TeamDto.</summary>
    private static TeamDto ReadTeam(OleDbDataReader reader) => new()
    {
        TeamId = Convert.ToInt32(reader["TeamId"]),
        Name = Convert.ToString(reader["Name"]) ?? string.Empty,
        Country = Convert.ToString(reader["Country"]) ?? string.Empty,
        League = Convert.ToString(reader["League"]) ?? string.Empty,
        Budget = Convert.ToDecimal(reader["Budget"])
    };
}

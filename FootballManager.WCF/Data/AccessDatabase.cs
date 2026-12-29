// מטרה: יוצר את קובץ מסד הנתונים Access ואת הטבלאות, ופותח חיבור אליו.
// מי משתמש: Program.cs בהפעלה, וכל מחלקות ה־Repository בתיקייה הזאת.
// פעולות: Initialize, EnsureTable ו־OpenConnection.
// תלויות: OleDb, ACE 16 וקובץ FootballManager.accdb.
// התיקייה: Data = הקוד שמדבר עם מסד הנתונים Access.
// הטבלאות: Users, Teams, Players, TeamPlayers, Matches, PlayerStatistics, Transfers, Favorites.
// מושגים שחובה לדעת בקובץ הזה:
// - טבלה, רשומה ושדה (table, record, field) = טבלה היא נושא אחד, רשומה היא שורה, ושדה הוא עמודה.
// - מפתח ראשי (Primary Key) = עמודה שמזהה כל רשומה. COUNTER הוא מספר שגדל לבד.
// - מפתח זר (Foreign Key) = עמודה שמצביעה על רשומה בטבלה אחרת. המסד לא מרשה להצביע על רשומה שלא קיימת.
// - קשרים בין טבלאות = יחיד לרבים: קבוצה אחת מופיעה בהרבה משחקים. רבים לרבים: שחקנים וקבוצות, דרך טבלה מקשרת.
// - מחרוזת חיבור (connection string) = הטקסט שאומר לאיזה מסד להתחבר. OleDb הוא הרכיב שמתחבר ל־Access.
// - SQL ו־CRUD = SQL היא השפה של מסד הנתונים: INSERT מוסיף, SELECT קורא, UPDATE מעדכן, DELETE מוחק. ארבע הפעולות יחד נקראות CRUD.
// - using = סוגר לבד משאב בסוף השימוש, למשל חיבור למסד.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data;
using System.Data.OleDb;
using System.Reflection;
using System.Runtime.InteropServices;

namespace FootballManager.WCF.Data;

/// <summary>החיבור למסד הנתונים. רק כאן כתוב איפה הקובץ נמצא ואיך מתחברים אליו.</summary>
public sealed class AccessDatabase
{
    // המקום של קובץ המסד במחשב.
    private readonly string _databasePath;
    // מחרוזת החיבור (connection string): אומרת ל־OleDb לאיזה קובץ Access להתחבר.
    private readonly string _connectionString;

    /// <summary>פעולה בונה (constructor): קוראת מההגדרות איפה קובץ המסד. אם לא כתוב, משתמשת ב־Data/FootballManager.accdb.</summary>
    public AccessDatabase(IConfiguration configuration, IHostEnvironment environment)
    {
        var relativePath = configuration["AccessDatabase:Path"] ?? "Data/FootballManager.accdb";
        _databasePath = Path.GetFullPath(Path.Combine(environment.ContentRootPath, relativePath));
        _connectionString =
            $"Provider=Microsoft.ACE.OLEDB.16.0;Data Source={_databasePath};Persist Security Info=False;";
    }

    // true אחרי שכל הטבלאות נבדקו.
    public bool IsReady { get; private set; }

    // מאפשר למחלקות אחרות לדעת איפה המסד.
    public string DatabasePath => _databasePath;

    /// <summary>רצה בכל הפעלה של השרת. אם קובץ המסד חסר היא יוצרת אותו, ואם טבלה חסרה היא יוצרת אותה. נתונים קיימים לא נמחקים.</summary>
    public void Initialize()
    {
        // Access עובד רק ב־Windows.
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Access requires Windows and the Microsoft ACE OLE DB provider.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);

        // אין קובץ? יוצרים קובץ חדש וריק.
        if (!File.Exists(_databasePath))
        {
            CreateAccessFile(_databasePath);
        }

        using var connection = new OleDbConnection(_connectionString);
        connection.Open();

        // טבלת המשתמשים. UserId הוא מפתח ראשי (Primary Key). נשמר PasswordHash ולא הסיסמה.
        // CHECK הוא אילוץ: מרשה רק Player, Manager או Admin.
        EnsureTable(connection, "Users",
            "CREATE TABLE [Users] (" +
            "[UserId] COUNTER CONSTRAINT [PK_Users] PRIMARY KEY, " +
            "[Username] TEXT(30) NOT NULL, " +
            "[PasswordHash] TEXT(255) NOT NULL, " +
            "[Role] TEXT(10) NOT NULL, " +
            "[IsBlocked] YESNO NOT NULL, " +
            "CONSTRAINT [CK_Users_Role] CHECK ([Role] IN ('Player', 'Manager', 'Admin')))");
        // מתאימים מסד ישן לגדלים החדשים, ומוודאים שאין שני משתמשים עם אותו שם.
        EnsureUserColumnSizes(connection);
        EnsureUsernameIndex(connection);

        // טבלת הקבוצות: שם, מדינה, ליגה ותקציב.
        EnsureTable(connection, "Teams",
            "CREATE TABLE [Teams] (" +
            "[TeamId] COUNTER CONSTRAINT [PK_Teams] PRIMARY KEY, " +
            "[Name] TEXT(100) NOT NULL, " +
            "[Country] TEXT(60) NOT NULL, " +
            "[League] TEXT(60) NOT NULL, " +
            "[Budget] CURRENCY NOT NULL)");

        // טבלת השחקנים. PlayerId הוא מפתח ראשי. CHECK הוא אילוץ שבודק שכל ציון נמצא בין 0 ל־100.
        EnsureTable(connection, "Players",
            "CREATE TABLE [Players] (" +
            "[PlayerId] COUNTER CONSTRAINT [PK_Players] PRIMARY KEY, " +
            "[FirstName] TEXT(50) NOT NULL, " +
            "[LastName] TEXT(50) NOT NULL, " +
            "[Age] INTEGER NOT NULL, " +
            "[Position] TEXT(30) NOT NULL, " +
            "[Rating] BYTE NOT NULL, " +
            "[Speed] BYTE NOT NULL, " +
            "[Shooting] BYTE NOT NULL, " +
            "[Passing] BYTE NOT NULL, " +
            "[Defense] BYTE NOT NULL, " +
            "CONSTRAINT [CK_Players_Skills] CHECK (" +
            "[Rating] BETWEEN 0 AND 100 AND [Speed] BETWEEN 0 AND 100 AND " +
            "[Shooting] BETWEEN 0 AND 100 AND [Passing] BETWEEN 0 AND 100 AND " +
            "[Defense] BETWEEN 0 AND 100))");

        // טבלה מקשרת בין Teams ל־Players: קשר רבים לרבים. שחקן אחד וקבוצה אחת בכל רשומה.
        // המפתח הראשי מורכב משתי העמודות ביחד. ON DELETE CASCADE = אם מוחקים שחקן או קבוצה, השיוך נמחק לבד.
        EnsureTable(connection, "TeamPlayers",
            "CREATE TABLE [TeamPlayers] (" +
            "[TeamId] LONG NOT NULL, " +
            "[PlayerId] LONG NOT NULL, " +
            "[StartDate] DATETIME NOT NULL, " +
            "[EndDate] DATETIME, " +
            "CONSTRAINT [PK_TeamPlayers] PRIMARY KEY ([TeamId], [PlayerId]), " +
            "CONSTRAINT [FK_TeamPlayers_Teams] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE, " +
            "CONSTRAINT [FK_TeamPlayers_Players] FOREIGN KEY ([PlayerId]) REFERENCES [Players] ([PlayerId]) ON DELETE CASCADE)");

        // טבלת המשחקים. HomeTeamId ו־AwayTeamId הם שני מפתחות זרים (Foreign Key) לאותה טבלה, Teams.
        EnsureTable(connection, "Matches",
            "CREATE TABLE [Matches] (" +
            "[MatchId] COUNTER CONSTRAINT [PK_Matches] PRIMARY KEY, " +
            "[HomeTeamId] LONG NOT NULL, " +
            "[AwayTeamId] LONG NOT NULL, " +
            "[MatchDate] DATETIME NOT NULL, " +
            "[HomeScore] INTEGER NOT NULL, " +
            "[AwayScore] INTEGER NOT NULL, " +
            "CONSTRAINT [FK_Matches_HomeTeam] FOREIGN KEY ([HomeTeamId]) REFERENCES [Teams] ([TeamId]), " +
            "CONSTRAINT [FK_Matches_AwayTeam] FOREIGN KEY ([AwayTeamId]) REFERENCES [Teams] ([TeamId]))");

        // טבלת הסטטיסטיקות: מה שחקן אחד עשה במשחק אחד. שני מפתחות זרים: ל־Players ול־Matches.
        EnsureTable(connection, "PlayerStatistics",
            "CREATE TABLE [PlayerStatistics] (" +
            "[StatisticId] COUNTER CONSTRAINT [PK_PlayerStatistics] PRIMARY KEY, " +
            "[PlayerId] LONG NOT NULL, " +
            "[MatchId] LONG NOT NULL, " +
            "[Goals] INTEGER NOT NULL, " +
            "[Assists] INTEGER NOT NULL, " +
            "[MinutesPlayed] INTEGER NOT NULL, " +
            "[Rating] SINGLE NOT NULL, " +
            "CONSTRAINT [FK_PlayerStatistics_Players] FOREIGN KEY ([PlayerId]) REFERENCES [Players] ([PlayerId]), " +
            "CONSTRAINT [FK_PlayerStatistics_Matches] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([MatchId]))");

        // טבלת ההעברות: מי עבר, מאיפה, לאן, מתי ובכמה. שלושה מפתחות זרים: שחקן, קבוצה קודמת וקבוצה חדשה.
        EnsureTable(connection, "Transfers",
            "CREATE TABLE [Transfers] (" +
            "[TransferId] COUNTER CONSTRAINT [PK_Transfers] PRIMARY KEY, " +
            "[PlayerId] LONG NOT NULL, " +
            "[FromTeamId] LONG NOT NULL, " +
            "[ToTeamId] LONG NOT NULL, " +
            "[TransferDate] DATETIME NOT NULL, " +
            "[Price] CURRENCY NOT NULL, " +
            "CONSTRAINT [FK_Transfers_Players] FOREIGN KEY ([PlayerId]) REFERENCES [Players] ([PlayerId]), " +
            "CONSTRAINT [FK_Transfers_FromTeam] FOREIGN KEY ([FromTeamId]) REFERENCES [Teams] ([TeamId]), " +
            "CONSTRAINT [FK_Transfers_ToTeam] FOREIGN KEY ([ToTeamId]) REFERENCES [Teams] ([TeamId]))");

        // טבלת המועדפים: טבלה מקשרת בין Users ל־Players (קשר רבים לרבים).
        EnsureTable(connection, "Favorites",
            "CREATE TABLE [Favorites] (" +
            "[UserId] LONG NOT NULL, " +
            "[PlayerId] LONG NOT NULL, " +
            "CONSTRAINT [PK_Favorites] PRIMARY KEY ([UserId], [PlayerId]), " +
            "CONSTRAINT [FK_Favorites_Users] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE, " +
            "CONSTRAINT [FK_Favorites_Players] FOREIGN KEY ([PlayerId]) REFERENCES [Players] ([PlayerId]) ON DELETE CASCADE)");

        // הכול מוכן.
        IsReady = true;
    }

    /// <summary>פותחת חיבור חדש למסד. כל פעולה פותחת חיבור, משתמשת בו וסוגרת אותו (using).</summary>
    public OleDbConnection OpenConnection()
    {
        var connection = new OleDbConnection(_connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>בודקת אם הטבלה קיימת. אם לא, יוצרת אותה בפקודת CREATE TABLE.</summary>
    private static void EnsureTable(OleDbConnection connection, string tableName, string createSql)
    {
        var schema = connection.GetSchema("Tables");
        var exists = schema.Rows
            .Cast<DataRow>()
            .Any(row => string.Equals(
                row["TABLE_NAME"]?.ToString(),
                tableName,
                StringComparison.OrdinalIgnoreCase));

        if (!exists)
        {
            using var command = new OleDbCommand(createSql, connection);
            command.ExecuteNonQuery();
        }
    }

    /// <summary>בודקת את הגודל של שתי עמודות בטבלת Users.</summary>
    private static void EnsureUserColumnSizes(OleDbConnection connection)
    {
        EnsureTextColumnSize(connection, "Username", 30);
        EnsureTextColumnSize(connection, "Role", 10);
    }

    /// <summary>אם העמודה גדולה מהמותר, מקטינה אותה בפקודת ALTER TABLE.</summary>
    private static void EnsureTextColumnSize(OleDbConnection connection, string columnName, int maximumLength)
    {
        var columns = connection.GetSchema("Columns");
        var column = columns.Rows
            .Cast<DataRow>()
            .FirstOrDefault(row =>
                string.Equals(row["TABLE_NAME"]?.ToString(), "Users", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(row["COLUMN_NAME"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase));

        if (column is null || column.IsNull("CHARACTER_MAXIMUM_LENGTH"))
        {
            throw new InvalidOperationException($"לא נמצאה עמודת Users.{columnName} במסד.");
        }

        var currentLength = Convert.ToInt32(column["CHARACTER_MAXIMUM_LENGTH"]);
        if (currentLength > maximumLength)
        {
            using var command = new OleDbCommand(
                $"ALTER TABLE [Users] ALTER COLUMN [{columnName}] TEXT({maximumLength})",
                connection);
            command.ExecuteNonQuery();
        }
    }

    /// <summary>יוצרת אינדקס ייחודי (UNIQUE INDEX): המסד עצמו לא מרשה שני משתמשים עם אותו שם.</summary>
    private static void EnsureUsernameIndex(OleDbConnection connection)
    {
        var indexes = connection.GetSchema("Indexes");
        var indexExists = indexes.Rows
            .Cast<DataRow>()
            .Any(row =>
                string.Equals(row["TABLE_NAME"]?.ToString(), "Users", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(row["INDEX_NAME"]?.ToString(), "UX_Users_Username", StringComparison.OrdinalIgnoreCase));

        if (!indexExists)
        {
            using var command = new OleDbCommand(
                "CREATE UNIQUE INDEX [UX_Users_Username] ON [Users] ([Username])",
                connection);
            command.ExecuteNonQuery();
        }
    }

    /// <summary>יוצרת קובץ accdb ריק בעזרת ADOX, רכיב של Microsoft שמותקן עם Access.</summary>
    private static void CreateAccessFile(string path)
    {
        var catalogType = Type.GetTypeFromProgID("ADOX.Catalog");
        if (catalogType is null)
        {
            throw new InvalidOperationException(
                "ADOX is not installed. Install or repair the Microsoft Access Database Engine.");
        }

        var catalog = Activator.CreateInstance(catalogType)
            ?? throw new InvalidOperationException("Could not create the ADOX catalog object.");

        try
        {
            catalogType.InvokeMember(
                "Create",
                BindingFlags.InvokeMethod,
                binder: null,
                target: catalog,
                args: new object[]
                {
                    $"Provider=Microsoft.ACE.OLEDB.16.0;Data Source={path};"
                });
        }
        // משחררים את הרכיב גם אם הייתה שגיאה.
        finally
        {
            if (Marshal.IsComObject(catalog))
            {
                Marshal.FinalReleaseComObject(catalog);
            }
        }
    }
}

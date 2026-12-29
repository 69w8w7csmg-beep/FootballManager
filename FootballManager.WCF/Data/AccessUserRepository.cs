// מטרה: כל הפעולות על טבלת המשתמשים (Users): חיפוש, יצירה, עדכון ומחיקה.
// מי משתמש: FootballManagerService בהרשמה, בהתחברות ובניהול החשבונות, ו־Program.cs בפקודות התחזוקה.
// פעולות: חיפוש חשבון, יצירה, שינוי תפקיד וחסימה.
// תלויות: AccessDatabase, OleDb וטבלת Users.
// התיקייה: Data = הקוד שמדבר עם מסד הנתונים Access.
// מושגים שחובה לדעת בקובץ הזה:
// - Repository = מחלקה שכל תפקידה לדבר עם טבלאות במסד. שאר הקוד לא כותב SQL.
// - SQL ו־CRUD = SQL היא השפה של מסד הנתונים: INSERT מוסיף, SELECT קורא, UPDATE מעדכן, DELETE מוחק. ארבע הפעולות יחד נקראות CRUD.
// - פרמטר ו־SQL Injection = סימן השאלה בשאילתה הוא פרמטר. הערך נשלח בנפרד, ולכן משתמש לא יכול להכניס פקודת SQL דרך שדה קלט.
// - טרנזקציה (transaction) = כמה פקודות שנחשבות לאחת: או שכולן נשמרות (Commit), או שאף אחת לא (Rollback).
// - using = סוגר לבד משאב בסוף השימוש, למשל חיבור למסד.
// - Hash ו־Salt = Hash הוא חישוב לכיוון אחד: אי אפשר להחזיר ממנו את הסיסמה. Salt הוא
//     תוספת אקראית, ולכן גם שתי סיסמאות זהות נשמרות אחרת.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using FootballManager.Contracts;

namespace FootballManager.WCF.Data;

/// <summary>שורה אחת מטבלת Users. קיימת רק בשרת, כי יש בה PasswordHash שאסור לשלוח ללקוח.</summary>
public sealed class UserRecord
{
    // המספר של המשתמש.
    public int UserId { get; set; }
    // שם המשתמש.
    public string Username { get; set; } = string.Empty;
    // ה־Hash של הסיסמה. הסיסמה עצמה לא נשמרת.
    public string PasswordHash { get; set; } = string.Empty;
    // התפקיד: Player, Manager או Admin.
    public string Role { get; set; } = string.Empty;
    // true אם האדמין חסם את החשבון.
    public bool IsBlocked { get; set; }
}

/// <summary>Repository: המחלקה היחידה שכותבת SQL על טבלת Users.</summary>
public sealed class AccessUserRepository
{
    // ממנו פותחים חיבור למסד.
    private readonly AccessDatabase _database;

    /// <summary>פעולה בונה (constructor): מקבלת את החיבור למסד ושומרת אותו (הזרקת תלויות).</summary>
    public AccessUserRepository(AccessDatabase database)
    {
        _database = database;
    }

    /// <summary>שאילתת SELECT עם WHERE לפי שם המשתמש. מחזירה null אם אין כזה. משמשת בהתחברות.</summary>
    /// <param name="username">שם המשתמש.</param>
    public UserRecord? FindByUsername(string username)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT [UserId], [Username], [PasswordHash], [Role], [IsBlocked] FROM [Users] WHERE [Username] = ?",
            connection);
        command.Parameters.AddWithValue("@Username", username);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    /// <summary>שאילתת SELECT עם WHERE לפי המפתח הראשי. משמשת בכל בקשה של משתמש מחובר.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    public UserRecord? FindById(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT [UserId], [Username], [PasswordHash], [Role], [IsBlocked] FROM [Users] WHERE [UserId] = ?",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadUser(reader) : null;
    }

    /// <summary>יוצרת חשבון שחקן. כרגע אף אחד לא משתמש בה: ההרשמה משתמשת ב־TryCreateManagedAccount.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="passwordHash">ה־Hash של הסיסמה.</param>
    public bool TryCreatePublicAccount(string username, string passwordHash)
    {
        return TryInsertAccount(username, "Player", passwordHash);
    }

    /// <summary>יוצרת חשבון עם תפקיד. משמשת בהרשמה וביצירת חשבון על ידי האדמין. מחזירה false אם השם תפוס או שהתפקיד לא קיים.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    /// <param name="passwordHash">ה־Hash של הסיסמה.</param>
    public bool TryCreateManagedAccount(string username, string role, string passwordHash)
    {
        if (role is not ("Player" or "Manager" or "Admin"))
        {
            return false;
        }

        return TryInsertAccount(username, role, passwordHash);
    }

    /// <summary>יוצרת שני חשבונות להדגמה. אם אחד מהם כבר קיים, לא משנה כלום.</summary>
    /// <param name="playerPasswordHash">ה־Hash של הסיסמה.</param>
    /// <param name="managerPasswordHash">ה־Hash של הסיסמה.</param>
    public void CreateDemoAccounts(string playerPasswordHash, string managerPasswordHash)
    {
        using var connection = _database.OpenConnection();
        // טרנזקציה: או ששתי הפקודות נשמרות (Commit), או ששום דבר לא נשמר (Rollback).
        using var transaction = connection.BeginTransaction();

        using (var check = new OleDbCommand(
            "SELECT COUNT(*) FROM [Users] WHERE [Username] IN (?, ?)",
            connection,
            transaction))
        {
            check.Parameters.AddWithValue("@PlayerUsername", "DemoPlayer");
            check.Parameters.AddWithValue("@ManagerUsername", "DemoManager");
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
            {
                transaction.Rollback();
                throw new InvalidOperationException(
                    "חשבונות ההדגמה כבר קיימים. לא שיניתי סיסמאות או חשבונות קיימים.");
            }
        }

        InsertAccount(connection, transaction, "DemoPlayer", "Player", playerPasswordHash);
        InsertAccount(connection, transaction, "DemoManager", "Manager", managerPasswordHash);
        transaction.Commit();
    }

    /// <summary>מכינה את חשבונות ההדגמה: מעדכנת חשבון קיים או יוצרת חדש.</summary>
    public void PrepareDemoAccounts(IReadOnlyList<(string Username, string Role, string PasswordHash)> accounts)
    {
        using var connection = _database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var account in accounts)
        {
            using var check = new OleDbCommand(
                "SELECT COUNT(*) FROM [Users] WHERE [Username] = ?",
                connection,
                transaction);
            check.Parameters.AddWithValue("@Username", account.Username);
            var exists = Convert.ToInt32(check.ExecuteScalar()) > 0;
            using var command = new OleDbCommand(exists
                ? "UPDATE [Users] SET [PasswordHash] = ?, [Role] = ?, [IsBlocked] = False WHERE [Username] = ?"
                : "INSERT INTO [Users] ([PasswordHash], [Role], [IsBlocked], [Username]) VALUES (?, ?, False, ?)",
                connection,
                transaction);
            command.Parameters.AddWithValue("@PasswordHash", account.PasswordHash);
            command.Parameters.AddWithValue("@Role", account.Role);
            command.Parameters.AddWithValue("@Username", account.Username);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>בודקת שהשם פנוי, ורק אז מוסיפה את החשבון. הכול בתוך טרנזקציה (transaction) אחת.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    /// <param name="passwordHash">ה־Hash של הסיסמה.</param>
    private bool TryInsertAccount(string username, string role, string passwordHash)
    {
        using var connection = _database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using (var check = new OleDbCommand(
            "SELECT COUNT(*) FROM [Users] WHERE [Username] = ?",
            connection,
            transaction))
        {
            check.Parameters.AddWithValue("@Username", username);
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
            {
                transaction.Rollback();
                return false;
            }
        }

        InsertAccount(connection, transaction, username, role, passwordHash);

        transaction.Commit();
        return true;
    }

    /// <summary>פקודת INSERT: מוסיפה רשומה לטבלת Users. חשבון חדש אינו חסום.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    /// <param name="passwordHash">ה־Hash של הסיסמה.</param>
    private static void InsertAccount(
        OleDbConnection connection,
        OleDbTransaction transaction,
        string username,
        string role,
        string passwordHash)
    {
        using var insert = new OleDbCommand(
            "INSERT INTO [Users] ([Username], [PasswordHash], [Role], [IsBlocked]) VALUES (?, ?, ?, False)",
            connection,
            transaction);
        insert.Parameters.AddWithValue("@Username", username);
        insert.Parameters.AddWithValue("@PasswordHash", passwordHash);
        insert.Parameters.AddWithValue("@Role", role);
        insert.ExecuteNonQuery();
    }

    /// <summary>שאילתת SELECT על כל החשבונות, למסך האדמין. ה־Hash של הסיסמה לא נשלח.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public IReadOnlyList<ManagedUserDto> GetAll()
    {
        var users = new List<ManagedUserDto>();
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT [UserId], [Username], [Role], [IsBlocked] FROM [Users] ORDER BY [Username]",
            connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(new ManagedUserDto
            {
                UserId = Convert.ToInt32(reader["UserId"]),
                Username = Convert.ToString(reader["Username"]) ?? string.Empty,
                Role = Convert.ToString(reader["Role"]) ?? string.Empty,
                IsBlocked = Convert.ToBoolean(reader["IsBlocked"])
            });
        }

        return users;
    }

    /// <summary>סופרת אדמינים פעילים, כדי שלא יחסמו או ימחקו את האדמין האחרון.</summary>
    public int CountActiveAdmins()
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT COUNT(*) FROM [Users] WHERE [Role] = 'Admin' AND [IsBlocked] = False",
            connection);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    /// <summary>פקודת UPDATE: משנה את התפקיד של משתמש.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="role">התפקיד: Player, Manager או Admin.</param>
    public bool UpdateRole(int userId, string role)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "UPDATE [Users] SET [Role] = ? WHERE [UserId] = ?",
            connection);
        command.Parameters.AddWithValue("@Role", role);
        command.Parameters.AddWithValue("@UserId", userId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת UPDATE: חוסמת משתמש או מבטלת חסימה.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    /// <param name="isBlocked">true = לחסום. false = לבטל את החסימה.</param>
    public bool SetBlocked(int userId, bool isBlocked)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "UPDATE [Users] SET [IsBlocked] = ? WHERE [UserId] = ?",
            connection);
        command.Parameters.AddWithValue("@IsBlocked", isBlocked);
        command.Parameters.AddWithValue("@UserId", userId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת DELETE: מוחקת משתמש. המועדפים שלו נמחקים לבד (CASCADE).</summary>
    /// <param name="userId">מספר המשתמש.</param>
    public bool DeleteUser(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "DELETE FROM [Users] WHERE [UserId] = ?",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>בודקת אם יש כבר אדמין במערכת.</summary>
    public bool AnyAdminExists()
    {
        using var connection = _database.OpenConnection();
        using var command = new OleDbCommand(
            "SELECT COUNT(*) FROM [Users] WHERE [Role] = 'Admin'",
            connection);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    /// <summary>יוצרת את האדמין הראשון. אם כבר יש אדמין, זורקת שגיאה.</summary>
    /// <param name="username">שם המשתמש.</param>
    /// <param name="passwordHash">ה־Hash של הסיסמה.</param>
    public void CreateInitialAdmin(string username, string passwordHash)
    {
        using var connection = _database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        using (var check = new OleDbCommand(
            "SELECT COUNT(*) FROM [Users] WHERE [Role] = 'Admin'",
            connection,
            transaction))
        {
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
            {
                transaction.Rollback();
                throw new InvalidOperationException(
                    "Admin כבר קיים. לא ניתן ליצור Admin ראשוני נוסף דרך כלי הפיתוח.");
            }
        }

        using (var insert = new OleDbCommand(
            "INSERT INTO [Users] ([Username], [PasswordHash], [Role], [IsBlocked]) VALUES (?, ?, 'Admin', False)",
            connection,
            transaction))
        {
            insert.Parameters.AddWithValue("@Username", username);
            insert.Parameters.AddWithValue("@PasswordHash", passwordHash);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    /// <summary>הופכת רשומה שחזרה מהמסד לעצם מסוג UserRecord.</summary>
    private static UserRecord ReadUser(OleDbDataReader reader)
    {
        return new UserRecord
        {
            UserId = Convert.ToInt32(reader["UserId"]),
            Username = Convert.ToString(reader["Username"]) ?? string.Empty,
            PasswordHash = Convert.ToString(reader["PasswordHash"]) ?? string.Empty,
            Role = Convert.ToString(reader["Role"]) ?? string.Empty,
            IsBlocked = Convert.ToBoolean(reader["IsBlocked"])
        };
    }
}

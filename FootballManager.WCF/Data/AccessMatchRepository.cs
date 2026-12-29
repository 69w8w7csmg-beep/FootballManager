// מטרה: כל הפעולות על טבלת המשחקים (Matches).
// מי משתמש: FootballManagerService.Matches.cs.
// פעולות: GetMatches קוראת, Save מוסיפה או מעדכנת, Delete מוחקת.
// תלויות: AccessDatabase, OleDb ו־MatchDto.
// התיקייה: Data = הקוד שמדבר עם מסד הנתונים Access.
// מושגים שחובה לדעת בקובץ הזה:
// - Repository = מחלקה שכל תפקידה לדבר עם טבלאות במסד. שאר הקוד לא כותב SQL.
// - SQL ו־CRUD = SQL היא השפה של מסד הנתונים: INSERT מוסיף, SELECT קורא, UPDATE מעדכן, DELETE מוחק. ארבע הפעולות יחד נקראות CRUD.
// - פרמטר ו־SQL Injection = סימן השאלה בשאילתה הוא פרמטר. הערך נשלח בנפרד, ולכן משתמש לא יכול להכניס פקודת SQL דרך שדה קלט.
// - JOIN = מחבר בשאילתה כמה טבלאות לפי המפתח, למשל כדי להציג שם של קבוצה ולא מספר.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using FootballManager.Contracts;

namespace FootballManager.WCF.Data;

/// <summary>Repository: המחלקה שכותבת SQL על טבלת Matches.</summary>
public sealed class AccessMatchRepository(AccessDatabase database)
{
    /// <summary>מחזירה משחקים מהחדש לישן. אפשר לסנן לפי שם קבוצה ולפי תאריך.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public List<MatchDto> GetMatches(string? searchText, DateTime? matchDate)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        var conditions = new List<string>();
        // InStr מחפש את הטקסט בשם קבוצת הבית או בשם קבוצת החוץ.
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            conditions.Add("(InStr(1, H.[Name], ?, 1) > 0 OR InStr(1, A.[Name], ?, 1) > 0)");
            string teamName = searchText.Trim();
            command.Parameters.AddWithValue("@HomeSearch", teamName);
            command.Parameters.AddWithValue("@AwaySearch", teamName);
        }

        // אם נבחר תאריך, מחזירים רק את המשחקים של אותו יום.
        if (matchDate.HasValue)
        {
            conditions.Add("DateValue(M.[MatchDate]) = ?");
            command.Parameters.Add("@MatchDate", OleDbType.Date).Value = matchDate.Value.Date;
        }

        // JOIN מחבר את Teams פעמיים: פעם אחת לשם קבוצת הבית (H) ופעם אחת לשם קבוצת החוץ (A).
        command.CommandText = "SELECT M.[MatchId], M.[HomeTeamId], M.[AwayTeamId], M.[MatchDate], " +
            "M.[HomeScore], M.[AwayScore], H.[Name], A.[Name] FROM " +
            "([Matches] AS M INNER JOIN [Teams] AS H ON M.[HomeTeamId] = H.[TeamId]) " +
            "INNER JOIN [Teams] AS A ON M.[AwayTeamId] = A.[TeamId]" +
            (conditions.Count == 0 ? "" : " WHERE " + string.Join(" AND ", conditions)) +
            " ORDER BY M.[MatchDate] DESC, M.[MatchId] DESC";

        using var reader = command.ExecuteReader();
        var matches = new List<MatchDto>();
        // reader עובר על התוצאות רשומה אחרי רשומה. כל רשומה הופכת לעצם מסוג MatchDto.
        while (reader.Read())
        {
            matches.Add(new MatchDto
            {
                MatchId = reader.GetInt32(0), HomeTeamId = reader.GetInt32(1), AwayTeamId = reader.GetInt32(2),
                MatchDate = reader.GetDateTime(3), HomeScore = Convert.ToInt32(reader[4]),
                AwayScore = Convert.ToInt32(reader[5]), HomeTeamName = reader.GetString(6), AwayTeamName = reader.GetString(7)
            });
        }
        return matches;
    }

    /// <summary>שומרת משחק. אם המספר שלו 0 הוא חדש (INSERT), אחרת מעדכנים אותו (UPDATE).</summary>
    /// <param name="match">פרטי המשחק.</param>
    public bool Save(MatchDto match)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = match.MatchId == 0
            ? "INSERT INTO [Matches] ([HomeTeamId], [AwayTeamId], [MatchDate], [HomeScore], [AwayScore]) VALUES (?, ?, ?, ?, ?)"
            : "UPDATE [Matches] SET [HomeTeamId] = ?, [AwayTeamId] = ?, [MatchDate] = ?, [HomeScore] = ?, [AwayScore] = ? WHERE [MatchId] = ?";
        command.Parameters.AddWithValue("@HomeTeamId", match.HomeTeamId);
        command.Parameters.AddWithValue("@AwayTeamId", match.AwayTeamId);
        command.Parameters.Add("@MatchDate", OleDbType.Date).Value = match.MatchDate;
        command.Parameters.AddWithValue("@HomeScore", match.HomeScore);
        command.Parameters.AddWithValue("@AwayScore", match.AwayScore);
        if (match.MatchId != 0)
        {
            command.Parameters.AddWithValue("@MatchId", match.MatchId);
        }
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת DELETE: מוחקת משחק. המפתח הזר חוסם מחיקה של משחק שיש לו סטטיסטיקה.</summary>
    /// <param name="matchId">מספר המשחק.</param>
    public bool Delete(int matchId)
    {
        using var connection = database.OpenConnection();
        using var command = new OleDbCommand("DELETE FROM [Matches] WHERE [MatchId] = ?", connection);
        command.Parameters.AddWithValue("@MatchId", matchId);
        return command.ExecuteNonQuery() == 1;
    }
}

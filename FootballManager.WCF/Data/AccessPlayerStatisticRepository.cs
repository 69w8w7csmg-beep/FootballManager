// מטרה: כל הפעולות על טבלת הסטטיסטיקות (PlayerStatistics).
// מי משתמש: FootballManagerService.CycleFour.cs.
// פעולות: GetStatistics ופעולות שמירה ומחיקה.
// תלויות: AccessDatabase, OleDb ו־PlayerStatisticDto.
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

/// <summary>Repository: המחלקה שכותבת SQL על טבלת PlayerStatistics.</summary>
public sealed class AccessPlayerStatisticRepository(AccessDatabase database)
{
    /// <summary>מחזירה את כל הסטטיסטיקות מהמשחק החדש לישן.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public List<PlayerStatisticDto> GetStatistics()
    {
        // using סוגר את החיבור למסד בסוף הפעולה.
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        // ה־JOIN מביא גם את שם השחקן, תאריך המשחק ושמות הקבוצות.
        command.CommandText =
            "SELECT S.[StatisticId], S.[PlayerId], S.[MatchId], S.[Goals], S.[Assists], " +
            "S.[MinutesPlayed], S.[Rating], P.[FirstName], P.[LastName], M.[MatchDate], H.[Name], A.[Name] " +
            "FROM ((([PlayerStatistics] AS S INNER JOIN [Players] AS P ON S.[PlayerId] = P.[PlayerId]) " +
            "INNER JOIN [Matches] AS M ON S.[MatchId] = M.[MatchId]) " +
            "INNER JOIN [Teams] AS H ON M.[HomeTeamId] = H.[TeamId]) " +
            "INNER JOIN [Teams] AS A ON M.[AwayTeamId] = A.[TeamId] " +
            "ORDER BY M.[MatchDate] DESC, S.[StatisticId] DESC";

        using var reader = command.ExecuteReader();
        var statistics = new List<PlayerStatisticDto>();
        // reader עובר על התוצאות רשומה אחרי רשומה. כל רשומה הופכת לעצם מסוג PlayerStatisticDto.
        // MatchLabel הוא טקסט מוכן להצגה: „קבוצה מול קבוצה · תאריך”.
        while (reader.Read())
        {
            statistics.Add(new PlayerStatisticDto
            {
                StatisticId = reader.GetInt32(0),
                PlayerId = reader.GetInt32(1),
                MatchId = reader.GetInt32(2),
                Goals = Convert.ToInt32(reader[3]),
                Assists = Convert.ToInt32(reader[4]),
                MinutesPlayed = Convert.ToInt32(reader[5]),
                Rating = Convert.ToSingle(reader[6]),
                PlayerName = $"{reader.GetString(7)} {reader.GetString(8)}",
                MatchLabel = $"{reader.GetString(10)} מול {reader.GetString(11)} · {reader.GetDateTime(9):dd.MM.yyyy}"
            });
        }

        return statistics;
    }

    /// <summary>שומרת סטטיסטיקה חדשה (INSERT) או מעדכנת קיימת (UPDATE).</summary>
    /// <param name="statistic">פרטי הסטטיסטיקה.</param>
    public bool Save(PlayerStatisticDto statistic)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        // מספר 0 = רשומה חדשה (INSERT). מספר אחר = עדכון (UPDATE).
        command.CommandText = statistic.StatisticId == 0
            ? "INSERT INTO [PlayerStatistics] " +
              "([PlayerId], [MatchId], [Goals], [Assists], [MinutesPlayed], [Rating]) " +
              "VALUES (?, ?, ?, ?, ?, ?)"
            : "UPDATE [PlayerStatistics] SET [PlayerId] = ?, [MatchId] = ?, [Goals] = ?, " +
              "[Assists] = ?, [MinutesPlayed] = ?, [Rating] = ? WHERE [StatisticId] = ?";
        command.Parameters.Add("@PlayerId", OleDbType.Integer).Value = statistic.PlayerId;
        command.Parameters.Add("@MatchId", OleDbType.Integer).Value = statistic.MatchId;
        command.Parameters.Add("@Goals", OleDbType.SmallInt).Value = statistic.Goals;
        command.Parameters.Add("@Assists", OleDbType.SmallInt).Value = statistic.Assists;
        command.Parameters.Add("@MinutesPlayed", OleDbType.SmallInt).Value = statistic.MinutesPlayed;
        command.Parameters.Add("@Rating", OleDbType.Single).Value = statistic.Rating;
        if (statistic.StatisticId != 0)
        {
            command.Parameters.Add("@StatisticId", OleDbType.Integer).Value = statistic.StatisticId;
        }

        // ExecuteNonQuery מחזיר כמה שורות השתנו. אם השתנתה שורה אחת, השמירה הצליחה.
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת DELETE: מוחקת סטטיסטיקה לפי המפתח הראשי שלה.</summary>
    /// <param name="statisticId">מספר הסטטיסטיקה.</param>
    public bool Delete(int statisticId)
    {
        using var connection = database.OpenConnection();
        using var command = new OleDbCommand(
            "DELETE FROM [PlayerStatistics] WHERE [StatisticId] = ?", connection);
        command.Parameters.Add("@StatisticId", OleDbType.Integer).Value = statisticId;
        return command.ExecuteNonQuery() == 1;
    }
}

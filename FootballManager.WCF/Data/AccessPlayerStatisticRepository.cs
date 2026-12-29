// מה הקובץ עושה: כל הפעולות על טבלת הסטטיסטיקות (PlayerStatistics).
// התיקייה: Data = הקוד שמדבר עם מסד הנתונים Access.
// מי משתמש בו: FootballManagerService.CycleFour.cs.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Data.OleDb;
using FootballManager.Contracts;

namespace FootballManager.WCF.Data;

/// <summary>המחלקה שמדברת עם טבלת PlayerStatistics.</summary>
public sealed class AccessPlayerStatisticRepository(AccessDatabase database)
{
    /// <summary>מחזירה את כל הסטטיסטיקות מהמשחק החדש לישן.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public List<PlayerStatisticDto> GetStatistics()
    {
        // כל שליפה מתבצעת בצד השרת דרך החיבור שמספק AccessDatabase.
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
        // הופכים כל שורה לאובייקט PlayerStatisticDto. MatchLabel הוא טקסט מוכן להצגה: „קבוצה מול קבוצה · תאריך”.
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
        // ההחלטה בין INSERT ל־UPDATE נשענת על מזהה הרשומה שנבחרה במסך.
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

        // התשובה מציינת אם Access שינה שורה אחת.
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>מוחקת סטטיסטיקה לפי המספר שלה.</summary>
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

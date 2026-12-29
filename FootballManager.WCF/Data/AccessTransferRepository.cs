// מטרה: כל הפעולות על טבלת ההעברות (Transfers).
// מי משתמש: FootballManagerService.CycleFour.cs.
// פעולות: GetTransfers ופעולות שמירה ומחיקה.
// תלויות: AccessDatabase, OleDb ו־TransferDto.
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

/// <summary>Repository: המחלקה שכותבת SQL על טבלת Transfers.</summary>
public sealed class AccessTransferRepository(AccessDatabase database)
{
    /// <summary>מחזירה את ההעברות מהחדשה לישנה.</summary>
    /// <returns>הרשימה שנמצאה.</returns>
    public List<TransferDto> GetTransfers()
    {
        // using סוגר את החיבור למסד בסוף הפעולה.
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        // בטבלה שמורים רק מפתחות זרים (מספרים). ה־JOIN מביא גם את שם השחקן ואת שמות שתי הקבוצות.
        command.CommandText =
            "SELECT T.[TransferId], T.[PlayerId], T.[FromTeamId], T.[ToTeamId], " +
            "T.[TransferDate], T.[Price], P.[FirstName], P.[LastName], F.[Name], D.[Name] " +
            "FROM (([Transfers] AS T INNER JOIN [Players] AS P ON T.[PlayerId] = P.[PlayerId]) " +
            "INNER JOIN [Teams] AS F ON T.[FromTeamId] = F.[TeamId]) " +
            "INNER JOIN [Teams] AS D ON T.[ToTeamId] = D.[TeamId] " +
            "ORDER BY T.[TransferDate] DESC, T.[TransferId] DESC";

        using var reader = command.ExecuteReader();
        var transfers = new List<TransferDto>();
        // reader עובר על התוצאות רשומה אחרי רשומה. כל רשומה הופכת לעצם מסוג TransferDto.
        while (reader.Read())
        {
            transfers.Add(new TransferDto
            {
                TransferId = reader.GetInt32(0),
                PlayerId = reader.GetInt32(1),
                FromTeamId = reader.GetInt32(2),
                ToTeamId = reader.GetInt32(3),
                TransferDate = reader.GetDateTime(4),
                Price = Convert.ToDecimal(reader[5]),
                PlayerName = $"{reader.GetString(6)} {reader.GetString(7)}",
                FromTeamName = reader.GetString(8),
                ToTeamName = reader.GetString(9)
            });
        }

        return transfers;
    }

    /// <summary>שומרת העברה חדשה (INSERT) או מעדכנת קיימת (UPDATE). זה רישום בלבד: הסגלים של הקבוצות לא משתנים.</summary>
    /// <param name="transfer">פרטי ההעברה.</param>
    public bool Save(TransferDto transfer)
    {
        using var connection = database.OpenConnection();
        using var command = connection.CreateCommand();
        // מספר 0 = רשומה חדשה (INSERT). מספר אחר = עדכון (UPDATE).
        command.CommandText = transfer.TransferId == 0
            ? "INSERT INTO [Transfers] ([PlayerId], [FromTeamId], [ToTeamId], [TransferDate], [Price]) " +
              "VALUES (?, ?, ?, ?, ?)"
            : "UPDATE [Transfers] SET [PlayerId] = ?, [FromTeamId] = ?, [ToTeamId] = ?, " +
              "[TransferDate] = ?, [Price] = ? WHERE [TransferId] = ?";
        command.Parameters.Add("@PlayerId", OleDbType.Integer).Value = transfer.PlayerId;
        command.Parameters.Add("@FromTeamId", OleDbType.Integer).Value = transfer.FromTeamId;
        command.Parameters.Add("@ToTeamId", OleDbType.Integer).Value = transfer.ToTeamId;
        command.Parameters.Add("@TransferDate", OleDbType.Date).Value = transfer.TransferDate;
        command.Parameters.Add("@Price", OleDbType.Currency).Value = transfer.Price;
        if (transfer.TransferId != 0)
        {
            command.Parameters.Add("@TransferId", OleDbType.Integer).Value = transfer.TransferId;
        }

        // ExecuteNonQuery מחזיר כמה שורות השתנו. אם השתנתה שורה אחת, השמירה הצליחה.
        return command.ExecuteNonQuery() == 1;
    }

    /// <summary>פקודת DELETE: מוחקת העברה לפי המפתח הראשי שלה.</summary>
    /// <param name="transferId">מספר ההעברה.</param>
    public bool Delete(int transferId)
    {
        using var connection = database.OpenConnection();
        using var command = new OleDbCommand("DELETE FROM [Transfers] WHERE [TransferId] = ?", connection);
        command.Parameters.Add("@TransferId", OleDbType.Integer).Value = transferId;
        return command.ExecuteNonQuery() == 1;
    }
}

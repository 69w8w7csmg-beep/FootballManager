// מטרה: שומר את ההרכב שמאמן הכין למשחק.
// מי משתמש: FootballManagerService.FootballHub.cs ו־LineupEndpoints.cs.
// פעולות: LoadAsync טוענת תוכנית, SaveAsync שומרת אותה.
// תלויות: AccessDatabase, קובצי JSON ו־SemaphoreSlim.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// ההרכב נשמר בקובץ JSON במחשב של השרת, ולא במסד Access.
// מושגים שחובה לדעת בקובץ הזה:
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - סריאליזציה (serialization) = הופכים עצם לטקסט (JSON או XML) כדי לשלוח או לשמור אותו, ובחזרה.
// - רשומה (record) = מחלקה קצרה שתפקידה רק להחזיק נתונים.
// - async ו־await = מחכים לפעולה ארוכה, כמו פנייה לשרת, בלי לתקוע את התוכנה. Task הוא הפעולה שמחכים לה.
// - מנעול (SemaphoreSlim) = נותן רק לפעולה אחת להיכנס בכל רגע, כדי ששתי בקשות לא יפריעו זו לזו.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FootballManager.WCF.Data;

namespace FootballManager.WCF.Services;

/// <summary>רשומה (record): הרכב אחד: המערך (למשל 4-3-3), 11 פותחים ושחקני ספסל.</summary>
public sealed record LineupPlan(string Formation, int[] Starters, int[] Bench);

/// <summary>קורא ושומר הרכבים. קובץ אחד לכל מאמן, משחק וקבוצה.</summary>
public sealed class LineupPlans(AccessDatabase database, IConfiguration configuration)
{
    // הגדרות הכתיבה ל־JSON.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    // מנעול: רק שמירה אחת בכל רגע.
    private readonly SemaphoreSlim _writeGate = new(1);

    // התיקייה של הקבצים.
    private readonly string _directory = Path.Combine(
        configuration["Lineups:Directory"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "Lineups"),
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(database.DatabasePath.ToUpperInvariant()))));

    /// <summary>קוראת הרכב שמור. מחזירה null אם המאמן עוד לא שמר הרכב למשחק.</summary>
    public async Task<LineupPlan?> LoadAsync(int owner, int match, int team, CancellationToken token)
    {
        var path = PathFor(owner, match, team);
        if (!File.Exists(path)) return null;
        // מי שקורא עכשיו את הקובץ הישן יכול לסיים, גם אם נשמר קובץ חדש.
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<LineupPlan>(stream, Json, token);
    }

    /// <summary>סריאליזציה: הופכת את ההרכב ל־JSON ושומרת בקובץ. קודם כותבת לקובץ זמני ורק אז מחליפה את הקובץ הקיים.</summary>
    public async Task SaveAsync(int owner, int match, int team, LineupPlan plan, CancellationToken token)
    {
        var path = PathFor(owner, match, team);
        var temporary = path + ".tmp";
        await _writeGate.WaitAsync(token);
        try
        {
            Directory.CreateDirectory(_directory);
            await using (var stream = File.Create(temporary))
                await JsonSerializer.SerializeAsync(stream, plan, Json, token);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            finally { _writeGate.Release(); }
        }
    }

    /// <summary>בונה את שם הקובץ: מאמן, משחק, קבוצה.</summary>
    private string PathFor(int owner, int match, int team) => Path.Combine(_directory, $"{owner}-{match}-{team}.json");
}

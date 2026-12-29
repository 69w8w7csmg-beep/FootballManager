// מטרה: שומר את הפרופיל של משתמש במסך הכדורגל האמיתי: שם לתצוגה, ליגה, קבוצה ומועדפים.
// מי משתמש: FootballManagerService.FootballHub.cs.
// פעולות: LoadAsync טוענת פרופיל, SaveAsync שומרת אותו.
// תלויות: AccessDatabase, קובצי JSON ו־SemaphoreSlim.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// הפרופיל נשמר בקובץ JSON במחשב של השרת, ולא במסד Access.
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

/// <summary>הנתונים של פרופיל אחד. record הוא מחלקה קצרה שרק מחזיקה נתונים.</summary>
public sealed record FootballProfile(string DisplayName, int League, int Season, int Team, string TeamName,
    string TeamLogo, int Player, int[] FavoriteLeagues, int[] FavoriteTeams);

/// <summary>קורא ושומר פרופילים. לכל משתמש יש קובץ אחד.</summary>
public sealed class FootballProfiles(AccessDatabase database, IConfiguration configuration)
{
    // התיקייה של הקבצים. השם שלה נבנה מהמקום של המסד, כדי שלא יתערבבו פרופילים של שני מסדים.
    private readonly string _directory = Path.Combine(configuration["Profiles:Directory"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "Profiles"),
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(database.DatabasePath.ToUpperInvariant()))));
    // מנעול: רק שמירה אחת בכל רגע.
    private readonly SemaphoreSlim _gate = new(1);
    // הגדרות הכתיבה ל־JSON.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>קוראת את הפרופיל של המשתמש. מחזירה null אם עוד אין לו פרופיל.</summary>
    public async Task<FootballProfile?> LoadAsync(int owner)
    {
        var file = Path.Combine(_directory, owner + ".json");
        if (!File.Exists(file)) return null;
        await using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<FootballProfile>(input, Json);
    }

    /// <summary>סריאליזציה: הופכת את הפרופיל ל־JSON ושומרת בקובץ. קודם כותבת לקובץ זמני ורק אז
    /// מחליפה, כדי שהקובץ לא ייהרס אם משהו נקטע באמצע.</summary>
    public async Task SaveAsync(int owner, FootballProfile profile)
    {
        await _gate.WaitAsync();
        var file = Path.Combine(_directory, owner + ".json");
        var temp = file + ".tmp";
        try
        {
            Directory.CreateDirectory(_directory);
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(profile, Json));
            File.Move(temp, file, true);
        }
        // מוחקים את הקובץ הזמני ומשחררים את המנעול גם אם הייתה שגיאה.
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); }
            finally { _gate.Release(); }
        }
    }
}

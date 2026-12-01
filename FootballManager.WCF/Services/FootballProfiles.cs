using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FootballManager.WCF.Data;

namespace FootballManager.WCF.Services;

/// <summary>בחירות אישיות של חשבון. קבוצה ושחקן הם שיוך עצמי, ולא אימות שזהותו היא של כדורגלן מקצועני.</summary>
public sealed record FootballProfile(string DisplayName, int League, int Season, int Team, string TeamName,
    string TeamLogo, int Player, int[] FavoriteLeagues, int[] FavoriteTeams);

/// <summary>פרופילים פרטיים בשרת, לצד מאגר ההרכבים. מזהה החשבון מתקבל רק מהשירות המאומת.</summary>
public sealed class FootballProfiles(AccessDatabase database, IConfiguration configuration)
{
    private readonly string _directory = Path.Combine(configuration["Profiles:Directory"] ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FootballManager", "Profiles"),
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(database.DatabasePath.ToUpperInvariant()))));
    private readonly SemaphoreSlim _gate = new(1);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>מחזירה פרופיל לחשבון או null לחשבון ותיק שטרם השלים פרטים.</summary>
    public async Task<FootballProfile?> LoadAsync(int owner)
    {
        var file = Path.Combine(_directory, owner + ".json");
        if (!File.Exists(file)) return null;
        await using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return await JsonSerializer.DeserializeAsync<FootballProfile>(input, Json);
    }

    /// <summary>שומרת קובץ שלם באמצעות החלפה אטומית; אין מזהה בעלים שניתן לבחור מהלקוח.</summary>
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
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); }
            finally { _gate.Release(); }
        }
    }
}

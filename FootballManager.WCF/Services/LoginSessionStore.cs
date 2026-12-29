// מה הקובץ עושה: זוכר מי מחובר עכשיו. לכל משתמש מחובר יש אסימון (token).
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// מי משתמש בו: FootballManagerService בהתחברות, בהתנתקות ובכל בקשה שדורשת הרשאה.
// האסימונים נשמרים בזיכרון. אם השרת נסגר, כולם צריכים להתחבר מחדש.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Collections.Concurrent;

namespace FootballManager.WCF.Services;

/// <summary>רשימת החיבורים הפעילים.</summary>
public sealed class LoginSessionStore
{
    // חיבור תקף 8 שעות. אחר כך צריך להתחבר שוב.
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    // מילון: האסימון, ולמי הוא שייך.
    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new();

    /// <summary>יוצרת אסימון אקראי אחרי התחברות מוצלחת, ושומרת למי הוא שייך ומתי הוא נגמר.</summary>
    /// <param name="userId">מספר המשתמש.</param>
    public string Create(int userId)
    {
        // 32 בתים אקראיים. אי אפשר לנחש אותם.
        var token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        _sessions[token] = new SessionInfo(userId, DateTimeOffset.UtcNow.Add(SessionLifetime));
        return token;
    }

    /// <summary>מקבלת אסימון ומחזירה את מספר המשתמש. מחזירה null אם האסימון לא קיים או שנגמר הזמן שלו.</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    /// <returns>מזהה אם נמצא, או null אם אין תוצאה.</returns>
    public int? FindUserId(string? token)
    {
        if (string.IsNullOrWhiteSpace(token) || !_sessions.TryGetValue(token, out var session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(token, out _);
            return null;
        }

        return session.UserId;
    }

    /// <summary>מוחקת את האסימון. משמשת בהתנתקות.</summary>
    /// <param name="token">האסימון של המשתמש המחובר.</param>
    public void Remove(string? token)
    {
        if (!string.IsNullOrWhiteSpace(token))
        {
            _sessions.TryRemove(token, out _);
        }
    }

    /// <summary>מה ששומרים על כל חיבור: מספר המשתמש והזמן שבו החיבור נגמר.</summary>
    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}

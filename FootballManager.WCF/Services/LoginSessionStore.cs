// מטרה: זוכר מי מחובר עכשיו. לכל משתמש מחובר יש אסימון (token).
// מי משתמש: FootballManagerService בהתחברות, בהתנתקות ובכל בקשה שדורשת הרשאה.
// פעולות: יצירת אסימון, חיפושו וביטולו.
// תלויות: ConcurrentDictionary ומחולל אקראי להצפנה.
// התיקייה: Services = החוקים של השרת: בדיקת נתונים, הרשאות וקריאה למסד.
// האסימונים נשמרים בזיכרון. אם השרת נסגר, כולם צריכים להתחבר מחדש.
// מושגים שחובה לדעת בקובץ הזה:
// - אסימון (token) = טקסט אקראי שהשרת נותן אחרי התחברות. הלקוח שולח אותו בכל בקשה, במקום הסיסמה.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// - מילון (Dictionary) = אוסף של מפתח וערך. לפי המפתח מוצאים מיד את הערך.
// - רשומה (record) = מחלקה קצרה שתפקידה רק להחזיק נתונים.
// - null = אין ערך. סימן שאלה אחרי הטיפוס, למשל int?, אומר שמותר שהערך יהיה ריק.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Collections.Concurrent;

namespace FootballManager.WCF.Services;

/// <summary>רשימת החיבורים הפעילים (sessions): איזה אסימון שייך לאיזה משתמש.</summary>
public sealed class LoginSessionStore
{
    // חיבור תקף 8 שעות. אחר כך צריך להתחבר שוב.
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    // מילון (Dictionary): המפתח הוא האסימון, והערך הוא המשתמש והזמן שבו החיבור נגמר.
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
    /// <returns>מספר המשתמש, או null אם האסימון לא תקף.</returns>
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

    /// <summary>רשומה (record): מה ששומרים על כל חיבור: מספר המשתמש והזמן שבו החיבור נגמר.</summary>
    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}

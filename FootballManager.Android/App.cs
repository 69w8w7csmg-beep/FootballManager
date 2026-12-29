// מה הקובץ עושה: נקודת הפתיחה של אפליקציית הטלפון. קובע איזה מסך מוצג ראשון.
// התיקייה: FootballManager.Android = אפליקציית הטלפון, שנבנתה ב־.NET MAUI.
// מי משתמש בו: MauiProgram.cs.
// מושגים שחובה לדעת בקובץ הזה:
// - .NET MAUI = טכנולוגיה לכתיבת אפליקציית טלפון ב־C#.
// - מחלקה ועצם (class, object) = מחלקה היא תבנית. עצם הוא דבר אחד שנוצר ממנה, בעזרת new.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.AndroidClient.Views;

namespace FootballManager.AndroidClient;

/// <summary>האפליקציה עצמה. יורשת מ־Application. מקבלת את MainPage, המסך של הניהול והיכולות הקודמות (הזרקת תלויות).</summary>
public sealed class App(MainPage page) : Application
{
    /// <summary>דריסה (override): פותחת את המסך הראשון: FootballWorkspacePage, אותו דף workspace של האתר.</summary>
    /// <param name="activationState">מידע שמערכת Android נותנת בפתיחה.</param>
    /// <returns>החלון של האפליקציה.</returns>
    protected override Window CreateWindow(IActivationState? activationState) => new(new FootballWorkspacePage(new Services.WcfClient(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }), page));
}

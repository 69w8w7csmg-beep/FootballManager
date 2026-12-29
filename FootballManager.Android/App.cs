// מה הקובץ עושה: נקודת הפתיחה של אפליקציית הטלפון. קובע איזה מסך מוצג ראשון.
// התיקייה: FootballManager.Android = אפליקציית הטלפון, שנבנתה ב־.NET MAUI.
// מי משתמש בו: MauiProgram.cs.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using FootballManager.AndroidClient.Views;

namespace FootballManager.AndroidClient;

/// <summary>מחלקת האפליקציה. מקבלת את MainPage, המסך של הניהול והיכולות הקודמות.</summary>
public sealed class App(MainPage page) : Application
{
    /// <summary>פותחת את המסך הראשון: FootballWorkspacePage, אותו דף workspace של האתר.</summary>
    /// <param name="activationState">מידע ההפעלה שמספקת הפלטפורמה.</param>
    /// <returns>חלון FootballManager.</returns>
    protected override Window CreateWindow(IActivationState? activationState) => new(new FootballWorkspacePage(new Services.WcfClient(new HttpClient { Timeout = TimeSpan.FromMinutes(2) }), page));
}

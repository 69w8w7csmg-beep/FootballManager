// מטרה: בונה את האפליקציה ורושם את המחלקות שלה.
// מי משתמש: MainApplication.cs, כשהאפליקציה נפתחת.
// פעולות: CreateMauiApp רושם את המסך ואת מתאם WCF.
// תלויות: App, MainPage, WcfClient ו־HttpClient.
// התיקייה: FootballManager.Android = אפליקציית הטלפון, שנבנתה ב־.NET MAUI.
// מושגים שחובה לדעת בקובץ הזה:
// - .NET MAUI = טכנולוגיה לכתיבת אפליקציית טלפון ב־C#.
// - הזרקת תלויות (Dependency Injection) = המחלקה לא יוצרת בעצמה את מה שהיא צריכה, אלא מקבלת אותו בפעולה הבונה.
// - Singleton ו־Transient = עצם אחד לכל זמן הריצה, או עצם חדש בכל פעם שמבקשים.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using Microsoft.Extensions.DependencyInjection;
using FootballManager.AndroidClient.Services;
using FootballManager.AndroidClient.Views;

namespace FootballManager.AndroidClient;

/// <summary>מחלקה סטטית (static): ההתחלה של קוד ה־MAUI.</summary>
public static class MauiProgram
{
    /// <summary>רושמת את המחלקות (הזרקת תלויות): שולח הבקשות, החיבור לשרת והמסך. MAUI יוצר אותן לבד ומעביר למי שצריך.</summary>
    /// <returns>האפליקציה, מוכנה להפעלה.</returns>
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
        builder.Services.AddSingleton<WcfClient>();
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}

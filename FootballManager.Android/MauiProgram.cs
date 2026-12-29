// מה הקובץ עושה: בונה את האפליקציה ורושם את המחלקות שלה.
// התיקייה: FootballManager.Android = אפליקציית הטלפון, שנבנתה ב־.NET MAUI.
// מי משתמש בו: MainApplication.cs, כשהאפליקציה נפתחת.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using Microsoft.Extensions.DependencyInjection;
using FootballManager.AndroidClient.Services;
using FootballManager.AndroidClient.Views;

namespace FootballManager.AndroidClient;

/// <summary>ההתחלה של קוד ה־MAUI.</summary>
public static class MauiProgram
{
    /// <summary>רושמת את המחלקות: שולח הבקשות, החיבור לשרת והמסך. MAUI יוצר אותן לבד ומעביר למי שצריך.</summary>
    /// <returns>מופע MAUI ששכבת Android יכולה להפעיל.</returns>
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

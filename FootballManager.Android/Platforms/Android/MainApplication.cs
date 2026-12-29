// מה הקובץ עושה: מחבר בין מערכת Android לבין קוד ה־MAUI.
// התיקייה: Platforms = קבצים שמיוחדים למערכת Android.
// מי משתמש בו: מערכת Android, לפני שהמסך הראשון נפתח.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using Android.App;
using Android.Runtime;

namespace FootballManager.AndroidClient;

/// <summary>האפליקציה כמו שמערכת Android מכירה אותה.</summary>
[Application]
public sealed class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    /// <summary>מפעילה את MauiProgram.</summary>
    /// <returns>יישום MAUI עם המסך ושירות התקשורת.</returns>
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

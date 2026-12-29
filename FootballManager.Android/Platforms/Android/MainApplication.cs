// מטרה: מחבר בין מערכת Android לבין קוד ה־MAUI.
// מי משתמש: מערכת Android, לפני שהמסך הראשון נפתח.
// פעולות: CreateMauiApp מעביר את האתחול ל־MauiProgram.
// תלויות: MauiApplication ו־MauiProgram.
// התיקייה: Platforms = קבצים שמיוחדים למערכת Android.
// מושגים שחובה לדעת בקובץ הזה:
// - .NET MAUI = טכנולוגיה לכתיבת אפליקציית טלפון ב־C#.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using Android.App;
using Android.Runtime;

namespace FootballManager.AndroidClient;

/// <summary>האפליקציה כמו שמערכת Android מכירה אותה.</summary>
[Application]
public sealed class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    /// <summary>דריסה (override): מפעילה את MauiProgram.</summary>
    /// <returns>האפליקציה עם המסך והחיבור לשרת.</returns>
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}

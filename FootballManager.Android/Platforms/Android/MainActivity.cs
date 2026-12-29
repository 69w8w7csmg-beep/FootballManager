// מה הקובץ עושה: החלון הראשי של האפליקציה ב־Android. קובץ שכל אפליקציית MAUI צריכה.
// התיקייה: Platforms = קבצים שמיוחדים למערכת Android.
// מי משתמש בו: מערכת Android, כשלוחצים על האייקון.
// מושגים שחובה לדעת בקובץ הזה:
// - Activity = מסך במערכת Android. ממנו האפליקציה נפתחת.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using Android.App;
using Android.Content.PM;

namespace FootballManager.AndroidClient;

/// <summary>Activity הוא מסך ב־Android. MainLauncher אומר שממנו מתחילים. ConfigurationChanges אומר שסיבוב הטלפון לא מפעיל אותו מחדש.</summary>
[Activity(Theme = "@style/FootballManagerTheme", MainLauncher = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public sealed class MainActivity : MauiAppCompatActivity;

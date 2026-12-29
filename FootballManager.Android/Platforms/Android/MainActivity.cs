// מטרה: החלון הראשי של האפליקציה ב־Android. קובץ שכל אפליקציית MAUI צריכה.
// מי משתמש: מערכת Android, כשלוחצים על האייקון.
// פעולות: מגדיר את פעילות הכניסה של היישום.
// תלויות: MauiAppCompatActivity וערכת FootballManagerTheme.
// התיקייה: Platforms = קבצים שמיוחדים למערכת Android.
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

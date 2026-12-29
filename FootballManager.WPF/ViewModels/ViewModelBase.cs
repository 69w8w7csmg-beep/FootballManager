// מטרה: מחלקת בסיס ל־ViewModels. דואגת שהמסך יתעדכן כשנתון משתנה.
// מי משתמש: AiScoutViewModel ו־MatchesViewModel יורשים ממנו.
// פעולות: OnPropertyChanged.
// תלויות: INotifyPropertyChanged ו־Binding.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מושגים שחובה לדעת בקובץ הזה:
// - MVVM = חלוקה לשלושה: Model הוא הנתונים, View הוא המסך, ViewModel מחזיק את הנתונים והפעולות של המסך.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - מחלקה מופשטת (abstract class) = מחלקה שאי אפשר ליצור ממנה עצם. היא קיימת כדי שירשו ממנה.
// - INotifyPropertyChanged = ממשק שדרכו ה־ViewModel מודיע למסך שמאפיין השתנה.
// - קישור נתונים (Data Binding) = חיבור בין פקד למאפיין ב־ViewModel. כשהמאפיין משתנה, המסך מתעדכן.
// - אירוע (event) = הודעה שמשהו קרה, למשל לחיצה. מי שנרשם לאירוע מקבל קריאה כשהוא קורה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FootballManager.WPF.ViewModels;

/// <summary>מחלקה מופשטת (abstract): מחלקת הבסיס של ה־ViewModels. מממשת את
/// INotifyPropertyChanged פעם אחת, והמחלקות היורשות מקבלות את זה מוכן.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    // המסך נרשם לאירוע הזה דרך ה־Binding. כשהאירוע קורה, המסך קורא את הערך החדש.
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>מפעילה את האירוע ואומרת למסך איזה מאפיין השתנה. CallerMemberName ממלא לבד את שם המאפיין.
    /// protected אומר שרק המחלקה והיורשים שלה יכולים לקרוא לפעולה.</summary>
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// מה הקובץ עושה: מחלקת בסיס ל־ViewModels. דואגת שהמסך יתעדכן כשנתון משתנה.
// התיקייה: ViewModels = הנתונים והפעולות של המסכים, בלי העיצוב (MVVM).
// מי משתמש בו: AiScoutViewModel ו־MatchesViewModel יורשים ממנו.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FootballManager.WPF.ViewModels;

/// <summary>abstract אומר שלא יוצרים ממנה אובייקט, רק יורשים ממנה.</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    // אירוע שהמסך מאזין לו. כשהוא קורה, המסך קורא את הערך החדש.
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>מודיעה למסך איזה נתון השתנה. CallerMemberName ממלא לבד את שם המאפיין.</summary>
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

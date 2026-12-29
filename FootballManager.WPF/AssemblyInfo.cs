// מטרה: הגדרה טכנית ש־Visual Studio יוצר לבד. אומרת ל־WPF איפה לחפש עיצובים.
// מי משתמש: WPF עצמו. לא משנים אותו.
// פעולות: מאפיין ThemeInfo.
// תלויות: System.Windows.
// התיקייה: FootballManager.WPF = תוכנת הלקוח למחשב.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Windows;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,            // אין מילון ערכת נושא ספציפי לכל עמוד.
                                                // משאב (Resource) שלא נמצא בחלון יחפשו בתוכנה עצמה.
    ResourceDictionaryLocation.SourceAssembly   // העיצובים המשותפים נמצאים בתוך התוכנה עצמה.
)]

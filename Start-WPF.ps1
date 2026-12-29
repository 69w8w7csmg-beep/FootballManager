# מטרה: מפעיל את לקוח ה־WPF. השרת צריך לפעול לפני כן.
# מי משתמש: Start-All.ps1, או מי שרוצה להפעיל רק את לקוח ה־WPF.
# פעולות: מפעיל את הלקוח עם dotnet run.
# תלויות: dotnet והפרויקט FootballManager.WPF.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# מושגים שחובה לדעת בקובץ הזה:
# - סקריפט (script) = קובץ של פקודות שרצות אחת אחרי השנייה. כאן הוא כתוב ב־PowerShell.
# - Build ו־Run = Build הופך את הקוד לתוכנה ומוצא שגיאות. Run מפעיל אותה.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
$ErrorActionPreference='Stop'
# בונה ומריץ את הלקוח.
dotnet run --project (Join-Path $PSScriptRoot 'FootballManager.WPF/FootballManager.WPF.csproj')

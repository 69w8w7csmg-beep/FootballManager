# מה הקובץ עושה: מפעיל את לקוח ה־WPF. השרת צריך לפעול לפני כן.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
$ErrorActionPreference='Stop'
# בונה ומריץ את הלקוח.
dotnet run --project (Join-Path $PSScriptRoot 'FootballManager.WPF/FootballManager.WPF.csproj')

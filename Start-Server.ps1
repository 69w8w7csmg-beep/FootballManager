# מטרה: מפעיל את השרת לבד. זה הדבר הראשון שצריך להפעיל.
# מי משתמש: Start-All.ps1, או מי שרוצה להפעיל רק את השרת.
# פעולות: קורא את מפתח ה־AI מההגדרות ומפעיל את השרת עם dotnet run.
# תלויות: dotnet והפרויקט FootballManager.WCF.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# מושגים שחובה לדעת בקובץ הזה:
# - סקריפט (script) = קובץ של פקודות שרצות אחת אחרי השנייה. כאן הוא כתוב ב־PowerShell.
# - מפתח API ומשתנה סביבה = המפתח מזהה אותנו אצל שירות חיצוני. הוא נשמר בהגדרות Windows (environment variable) ולא בקוד.
# - Build ו־Run = Build הופך את הקוד לתוכנה ומוצא שגיאות. Run מפעיל אותה.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
$ErrorActionPreference = 'Stop'
# טוענים את המפתח של API-Football מהגדרות Windows. הוא לא כתוב בקוד.
if ([string]::IsNullOrWhiteSpace($env:FOOTBALLMANAGER_API_FOOTBALL_KEY)) {
    $env:FOOTBALLMANAGER_API_FOOTBALL_KEY = [Environment]::GetEnvironmentVariable('FOOTBALLMANAGER_API_FOOTBALL_KEY', 'User')
    if ([string]::IsNullOrWhiteSpace($env:FOOTBALLMANAGER_API_FOOTBALL_KEY)) {
        $env:FOOTBALLMANAGER_API_FOOTBALL_KEY = [Environment]::GetEnvironmentVariable('FOOTBALLMANAGER_FOOTBALL_API_KEY', 'User')
    }
}
# טוענים את המפתח של Gemini. בלי מפתח השרת עובד, אבל ה־AI לא.
if ([string]::IsNullOrWhiteSpace($env:FOOTBALLMANAGER_GEMINI_API_KEY) -and
    [string]::IsNullOrWhiteSpace($env:LocalAi__Endpoint)) {
    $env:FOOTBALLMANAGER_GEMINI_API_KEY = [Environment]::GetEnvironmentVariable('FOOTBALLMANAGER_GEMINI_API_KEY', 'User')
    if ([string]::IsNullOrWhiteSpace($env:FOOTBALLMANAGER_GEMINI_API_KEY)) {
        Write-Warning 'Gemini is not configured. The website and WPF start; AI displays a service unavailable message.'
    }
}
# בונה ומריץ את השרת.
dotnet run --project (Join-Path $PSScriptRoot 'FootballManager.WCF/FootballManager.WCF.csproj')

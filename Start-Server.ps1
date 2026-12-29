# מה הקובץ עושה: מפעיל את השרת לבד. זה הדבר הראשון שצריך להפעיל.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# מי משתמש בו: Start-All.ps1, או מי שרוצה להפעיל רק את השרת.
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

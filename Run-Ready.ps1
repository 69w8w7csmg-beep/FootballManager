# מטרה: מפעיל את המערכת מגרסה מוכנה (תיקייה Runtime). אם אין גרסה כזאת, מפעיל את Start-All.ps1.
# מי משתמש: Run-FootballManager.cmd. לחיצה כפולה על הקובץ ההוא מריצה את הקובץ הזה.
# פעולות: בודק אם יש גרסה מוכנה, מפעיל את השרת, מחכה לו ופותח את לקוח ה־WPF.
# תלויות: התיקייה Runtime או הקובץ Start-All.ps1.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# הסדר: קודם השרת, מחכים שיהיה מוכן, ואז לקוח ה־WPF.
# מושגים שחובה לדעת בקובץ הזה:
# - סקריפט (script) = קובץ של פקודות שרצות אחת אחרי השנייה. כאן הוא כתוב ב־PowerShell.
# - תהליך (process) = תוכנה שרצה עכשיו. השרת והלקוח הם שני תהליכים נפרדים.
# - מפתח API ומשתנה סביבה = המפתח מזהה אותנו אצל שירות חיצוני. הוא נשמר בהגדרות Windows (environment variable) ולא בקוד.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
$ErrorActionPreference='Stop'
# המקום של השרת ושל הלקוח המוכנים.
$server=Join-Path $PSScriptRoot 'Runtime/Server/FootballManager.WCF.exe'
$client=Join-Path $PSScriptRoot 'Runtime/WPF/FootballManager.WPF.exe'
# אין גרסה מוכנה? מריצים מקוד המקור.
if(-not (Test-Path -LiteralPath $server)){
    & (Join-Path $PSScriptRoot 'Start-All.ps1')
    return
}
# טוענים את המפתחות מהגדרות Windows של המשתמש. הם לא כתובים בקוד.
foreach($name in @('FOOTBALLMANAGER_API_FOOTBALL_KEY','FOOTBALLMANAGER_FOOTBALL_API_KEY','FOOTBALLMANAGER_GEMINI_API_KEY')){
    $value=[Environment]::GetEnvironmentVariable($name,'User')
    if(-not [string]::IsNullOrWhiteSpace($value)){[Environment]::SetEnvironmentVariable($name,$value,'Process')}
}
# בודקים אם השרת כבר פועל.
$running=$false
try{$running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady}catch{}
# לא פועל? מפעילים אותו ומחכים עד 30 ניסיונות.
if(-not $running){
    Start-Process -FilePath $server -WorkingDirectory (Split-Path $server) -WindowStyle Hidden
    for($attempt=0;$attempt -lt 30;$attempt++){
        try{$running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady;if($running){break}}catch{}
        Start-Sleep -Seconds 1
    }
    if(-not $running){throw 'The server did not start. Check .NET 9 and Microsoft ACE OLE DB 16 x64.'}
}
# השרת מוכן, ולכן פותחים את הלקוח.
Start-Process -FilePath $client -WorkingDirectory (Split-Path $client)

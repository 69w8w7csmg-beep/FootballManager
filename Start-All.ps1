# מטרה: מפעיל את כל המערכת מקוד המקור: קודם השרת ואז לקוח ה־WPF.
# מי משתמש: Run-Ready.ps1, או מי שמפתח את הפרויקט.
# פעולות: מפעיל את Start-Server.ps1, מחכה שהשרת יענה, ואז מפעיל את Start-WPF.ps1.
# תלויות: Start-Server.ps1 ו־Start-WPF.ps1.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# מושגים שחובה לדעת בקובץ הזה:
# - סקריפט (script) = קובץ של פקודות שרצות אחת אחרי השנייה. כאן הוא כתוב ב־PowerShell.
# - תהליך (process) = תוכנה שרצה עכשיו. השרת והלקוח הם שני תהליכים נפרדים.
# - localhost ופורט (port) = localhost הוא המחשב הזה. פורט הוא מספר שמבדיל בין תוכנות באותו מחשב.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
$ErrorActionPreference='Stop'
# השרת והלקוח הם שתי תוכנות נפרדות.
$serverScript=Join-Path $PSScriptRoot 'Start-Server.ps1'
$running=$false
try { $running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady } catch { }
# אם השרת לא פועל, מפעילים אותו ומחכים שיהיה מוכן.
if(-not $running){
    $shell=(Get-Process -Id $PID).Path
    Start-Process -FilePath $shell -ArgumentList @('-NoProfile','-File',('"'+$serverScript+'"')) -WorkingDirectory $PSScriptRoot -WindowStyle Hidden
    for($attempt=0;$attempt -lt 45;$attempt++){
        try { $running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady; if($running){break} } catch { }
        Start-Sleep -Seconds 1
    }
    if(-not $running){throw 'FootballManager server did not start. Run Start-Server.ps1 to see the error.'}
}
# פותחים את הלקוח.
& (Join-Path $PSScriptRoot 'Start-WPF.ps1')

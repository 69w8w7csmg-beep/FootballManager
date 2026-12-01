$ErrorActionPreference='Stop'
# השרת והלקוח מופעלים כשני תהליכים נפרדים.
$serverScript=Join-Path $PSScriptRoot 'Start-Server.ps1'
$running=$false
try { $running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady } catch { }
if(-not $running){
    $shell=(Get-Process -Id $PID).Path
    Start-Process -FilePath $shell -ArgumentList @('-NoProfile','-File',('"'+$serverScript+'"')) -WorkingDirectory $PSScriptRoot -WindowStyle Hidden
    for($attempt=0;$attempt -lt 45;$attempt++){
        try { $running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady; if($running){break} } catch { }
        Start-Sleep -Seconds 1
    }
    if(-not $running){throw 'FootballManager server did not start. Run Start-Server.ps1 to see the error.'}
}
& (Join-Path $PSScriptRoot 'Start-WPF.ps1')

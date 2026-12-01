$ErrorActionPreference='Stop'
$server=Join-Path $PSScriptRoot 'Runtime/Server/FootballManager.WCF.exe'
$client=Join-Path $PSScriptRoot 'Runtime/WPF/FootballManager.WPF.exe'
if(-not (Test-Path -LiteralPath $server)){
    & (Join-Path $PSScriptRoot 'Start-All.ps1')
    return
}
foreach($name in @('FOOTBALLMANAGER_API_FOOTBALL_KEY','FOOTBALLMANAGER_FOOTBALL_API_KEY','FOOTBALLMANAGER_GEMINI_API_KEY')){
    $value=[Environment]::GetEnvironmentVariable($name,'User')
    if(-not [string]::IsNullOrWhiteSpace($value)){[Environment]::SetEnvironmentVariable($name,$value,'Process')}
}
$running=$false
try{$running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady}catch{}
if(-not $running){
    Start-Process -FilePath $server -WorkingDirectory (Split-Path $server) -WindowStyle Hidden
    for($attempt=0;$attempt -lt 30;$attempt++){
        try{$running=(Invoke-RestMethod 'http://localhost:5152/api/status' -TimeoutSec 2).databaseReady;if($running){break}}catch{}
        Start-Sleep -Seconds 1
    }
    if(-not $running){throw 'The server did not start. Check .NET 9 and Microsoft ACE OLE DB 16 x64.'}
}
Start-Process -FilePath $client -WorkingDirectory (Split-Path $client)

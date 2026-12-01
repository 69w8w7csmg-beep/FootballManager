$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot 'FootballManager.Android/FootballManager.Android.csproj'
dotnet build $project
if($LASTEXITCODE -ne 0){throw 'MAUI build failed'}
$adbCandidates=@(
    (Join-Path ${env:ProgramFiles(x86)} 'Android/android-sdk/platform-tools/adb.exe'),
    (Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe')
)
$adb=$adbCandidates|Where-Object {Test-Path -LiteralPath $_}|Select-Object -First 1
if(-not $adb){throw 'Android SDK platform-tools were not found'}
& $adb reverse tcp:5152 tcp:5152
if($LASTEXITCODE -ne 0){throw 'Connect an Android device or start an emulator'}
$apk=Join-Path $PSScriptRoot 'FootballManager.Android/bin/Debug/net9.0-android/il.school.footballmanager-Signed.apk'
& $adb install -r $apk
if($LASTEXITCODE -ne 0){throw 'APK installation failed'}
& $adb shell monkey -p il.school.footballmanager -c android.intent.category.LAUNCHER 1

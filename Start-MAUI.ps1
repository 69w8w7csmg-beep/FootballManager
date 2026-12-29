# מטרה: בונה את אפליקציית הטלפון ומתקין אותה במכשיר Android מחובר או באמולטור.
# מי משתמש: מי שרוצה להתקין את האפליקציה בטלפון או באמולטור.
# פעולות: בונה את האפליקציה, מחבר את הטלפון לשרת, מתקין ופותח.
# תלויות: dotnet, adb והפרויקט FootballManager.Android.
# התיקייה: התיקייה הראשית = קבצים שמפעילים את המערכת.
# השרת צריך לפעול על המחשב לפני כן.
# מושגים שחובה לדעת בקובץ הזה:
# - סקריפט (script) = קובץ של פקודות שרצות אחת אחרי השנייה. כאן הוא כתוב ב־PowerShell.
# - adb = הכלי של Android שמחבר בין המחשב לטלפון.
# - APK = קובץ ההתקנה של אפליקציית Android.
# - Build ו־Run = Build הופך את הקוד לתוכנה ומוצא שגיאות. Run מפעיל אותה.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
$ErrorActionPreference='Stop'
$project=Join-Path $PSScriptRoot 'FootballManager.Android/FootballManager.Android.csproj'
# בונה את האפליקציה.
dotnet build $project
if($LASTEXITCODE -ne 0){throw 'MAUI build failed'}
# מחפשים את adb, הכלי של Android שמדבר עם הטלפון.
$adbCandidates=@(
    (Join-Path ${env:ProgramFiles(x86)} 'Android/android-sdk/platform-tools/adb.exe'),
    (Join-Path $env:LOCALAPPDATA 'Android/Sdk/platform-tools/adb.exe')
)
$adb=$adbCandidates|Where-Object {Test-Path -LiteralPath $_}|Select-Object -First 1
if(-not $adb){throw 'Android SDK platform-tools were not found'}
# מחברים את פורט 5152 של הטלפון לפורט 5152 של המחשב, כדי שהאפליקציה תגיע לשרת.
& $adb reverse tcp:5152 tcp:5152
if($LASTEXITCODE -ne 0){throw 'Connect an Android device or start an emulator'}
$apk=Join-Path $PSScriptRoot 'FootballManager.Android/bin/Debug/net9.0-android/il.school.footballmanager-Signed.apk'
# מתקינים את האפליקציה.
& $adb install -r $apk
if($LASTEXITCODE -ne 0){throw 'APK installation failed'}
# פותחים אותה.
& $adb shell monkey -p il.school.footballmanager -c android.intent.category.LAUNCHER 1

# מטרה: בדיקה מול שרת אמיתי ונתונים אמיתיים: הרשמה, הרכב, סקאוט והכנה למשחק.
# מי משתמש: מי שבודק את המערכת מול שרת פועל.
# פעולות: Call-Hub שולחת פעולה לשרת ובודקת את התשובה.
# תלויות: שרת FootballManager פועל, API-Football ו־Gemini.
# התיקייה: tests = בדיקות אוטומטיות שהשרת עובד נכון.
# איך מריצים: ב־PowerShell 7, כששרת פועל. מעבירים את הכתובת שלו ב־BaseUrl. הבדיקה יוצרת חשבון מאמן חדש במסד של השרת הזה.
# היא משתמשת במכסת הבקשות של API-Football ושל Gemini.
# מושגים שחובה לדעת בקובץ הזה:
# - סקריפט (script) = קובץ של פקודות שרצות אחת אחרי השנייה. כאן הוא כתוב ב־PowerShell.
# - קוד תשובה (status code) = מספר שאומר מה קרה לבקשה: 200 הצליחה, 400 לא תקינה, 401 לא מחובר, 403 אין הרשאה.
# סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
# BaseUrl היא הכתובת של השרת שבודקים.
# חשבון אדמין של השרת הזה. כל מי שנרשם הוא שחקן, ולכן האדמין הופך את חשבון הבדיקה למאמן.
param([string]$BaseUrl='http://localhost:5153',[Parameter(Mandatory)][string]$AdminUser,[Parameter(Mandatory)][string]$AdminPassword)
$ErrorActionPreference='Stop'
# התיקייה שבה נשמר הדוח.
$qaRoot=Join-Path $PSScriptRoot '..\qa'
New-Item -ItemType Directory -Path $qaRoot -Force | Out-Null
# שולחת פעולה לשרת ומחזירה את הנתונים. אם הקוד אינו 200, הבדיקה נעצרת.
function Call-Hub([string]$Action,$Payload,[Microsoft.PowerShell.Commands.WebRequestSession]$Session) {
    $body=@{action=$Action;payloadJson=($Payload|ConvertTo-Json -Depth 20 -Compress)}|ConvertTo-Json -Compress
    $arguments=@{Uri="$BaseUrl/api/workspace";Method='Post';ContentType='application/json';Body=[Text.Encoding]::UTF8.GetBytes($body)}
    if($Session){$arguments.WebSession=$Session}
    $reply=Invoke-RestMethod @arguments
    if($reply.status -ne 200){throw "Unexpected status $($reply.status): $($reply.message)"}
    return ($reply.dataJson|ConvertFrom-Json -Depth 40)
}
# קריאת נתונים שפתוחים לכולם: ליגות, קבוצות, שחקנים ומשחקים.
$catalog=Call-Hub 'catalog' @{} $null
$teams=Call-Hub 'teams' @{league=383;season=2024} $null
$club=$teams|Where-Object {$_.team.name -eq 'Maccabi Haifa'}|Select-Object -First 1
if(-not $club){throw 'Maccabi Haifa was not returned by provider'}
$squad=Call-Hub 'seasonSquad' @{league=383;season=2024;team=$club.team.id} $null
if($squad.players.Count -lt 11){throw 'Season squad missing'}
$current=Call-Hub 'squad' @{team=$club.team.id} $null
$games=Call-Hub 'fixtures' @{league=383;season=2024} $null
$game=$games|Where-Object {($_.teams.home.id -eq $club.team.id -or $_.teams.away.id -eq $club.team.id) -and $_.fixture.status.short -eq 'FT'}|Sort-Object {$_.fixture.timestamp} -Descending|Select-Object -First 1
$lineups=Call-Hub 'lineups' @{match=$game.fixture.id} $null
$performance=Call-Hub 'performance' @{match=$game.fixture.id} $null
$events=Call-Hub 'events' @{match=$game.fixture.id} $null
# יוצרים חשבון מאמן עם סיסמה אקראית.
$manager=New-Object Microsoft.PowerShell.Commands.WebRequestSession
$password='Qa-'+[Guid]::NewGuid().ToString('N')+'!'
$username='QaCoach'+[DateTime]::Now.ToString('HHmmss')
$profile=@{displayName='בדיקת מאמן';league=383;season=2024;team=$club.team.id;player=0}
$register=$profile.Clone();$register.username=$username;$register.password=$password
$account=Call-Hub 'register' $register $manager
# האדמין נכנס, מוצא את החשבון החדש ומשנה את התפקיד שלו.
$admin=New-Object Microsoft.PowerShell.Commands.WebRequestSession
$entry=Invoke-RestMethod "$BaseUrl/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$AdminUser;password=$AdminPassword}|ConvertTo-Json) -WebSession $admin
if(-not $entry.succeeded){throw 'Admin login failed'}
$created=(Invoke-RestMethod "$BaseUrl/api/admin/users" -WebSession $admin).users|Where-Object {$_.username -eq $username}
Invoke-RestMethod "$BaseUrl/api/admin/users/$($created.userId)/role" -Method Post -ContentType 'application/json' -Body (@{role='Manager'}|ConvertTo-Json) -WebSession $admin | Out-Null
$session=Call-Hub 'session' @{} $manager
if($session.role -ne 'Manager' -or $session.profile.team -ne $club.team.id){throw 'Manager profile mismatch'}
# בונים הרכב מהסגל האמיתי: שוער, 10 שחקני שדה ומחליפים.
$players=$current[0].players
$keeper=$players|Where-Object {$_.position -eq 'Goalkeeper'}|Select-Object -First 1
$field=@($players|Where-Object {$_.position -ne 'Goalkeeper'}|Select-Object -First 10)
$rest=@($players|Where-Object {$_.id -notin $field.id -and $_.id -ne $keeper.id}|Select-Object -First 6)
$plan=@{match=$game.fixture.id;formation='4-3-3';starters=@($keeper.id)+@($field.id);bench=@($rest.id)}
# שומרים את ההרכב וטוענים אותו שוב.
$saved=Call-Hub 'plan.save' $plan $manager
$loaded=Call-Hub 'plan.load' @{match=$game.fixture.id} $manager
if($loaded.plan.starters.Count -ne 11){throw 'Lineup reload mismatch'}
# מבקשים ניתוח AI לשחקן והכנה למשחק למאמן.
$selected=$squad.players|Where-Object {$_.statistics[0].games.appearences -gt 10}|Select-Object -First 1
$analysis=Call-Hub 'scout' @{league=383;season=2024;team=$club.team.id;player=$selected.player.id} $manager
if($analysis.answer.Length -lt 40){throw 'AI analysis missing'}
$preparation=Call-Hub 'coach.prepare' @{match=$game.fixture.id} $manager
if($preparation.answer.Length -lt 40){throw 'Coach preparation missing'}
# הדוח נשמר רק בתיקייה qa, שלא עולה ל־GitHub.
@{username=$username;password=$password;team=$club.team.id;match=$game.fixture.id;player=$selected.player.id}|ConvertTo-Json|Set-Content (Join-Path $qaRoot 'test-account.json') -Encoding utf8
# שומרים דוח קצר בקובץ JSON.
$report=[ordered]@{IsraelTeams=$teams.Count;Club=$club.team.name;SeasonPlayers=$squad.players.Count;CurrentPlayers=$players.Count;Fixtures=$games.Count;Fixture=$game.fixture.id;LineupTeams=$lineups.Count;StartingPlayers=@($lineups|ForEach-Object {$_.startXI}).Count;PerformanceTeams=$performance.Count;Events=$events.Count;ManagerRole=$session.role;SavedStarters=$loaded.plan.starters.Count;AnalysisPlayer=$selected.player.name;AnalysisCharacters=$analysis.answer.Length;PreparationCharacters=$preparation.answer.Length;MissingPreparationData=$preparation.missing}
$report|ConvertTo-Json -Depth 10|Set-Content (Join-Path $qaRoot 'live-report.json') -Encoding utf8
$report|ConvertTo-Json -Depth 10

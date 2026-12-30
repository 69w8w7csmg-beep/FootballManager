// מטרה: בדיקות אוטומטיות של השרת: הרשמה, הרשאות, פרופיל, הרכב וסיסמאות.
// מי משתמש: מי שבודק את הפרויקט, עם הפקודה dotnet run.
// פעולות: Check בודקת תנאי ומדפיסה PASS, Call שולחת פעולה לשרת.
// תלויות: FootballManagerService, מסד Access זמני והמחלקה TestFeed.
// התיקייה: tests = בדיקות אוטומטיות שהשרת עובד נכון.
// איך מריצים: dotnet run בתיקייה הזאת. כל בדיקה שעברה מדפיסה PASS.
// הבדיקות עובדות על מסד זמני ועל נתונים מזויפים. הן לא נוגעות במסד האמיתי ולא פונות לאינטרנט.
// מושגים שחובה לדעת בקובץ הזה:
// - בדיקת עשן (smoke test) = בדיקה מהירה שהפעולות החשובות עובדות.
// - ספק מזויף (fake) = מחלקה שמחזירה תשובות קבועות, כדי לבדוק בלי אינטרנט.
// - ירושה (inheritance) = מחלקה מקבלת את מה שיש במחלקה אחרת ומוסיפה עליו. בקוד: נקודתיים אחרי שם המחלקה.
// - דריסה (override) = המחלקה היורשת כותבת מחדש פעולה של מחלקת הבסיס.
// - אימות והרשאה (authentication, authorization) = אימות: מי אתה. הרשאה: מה מותר לך לעשות.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using System.Text;
using System.Text.Json;
using System.Net;
using FootballManager.Contracts;
using FootballManager.WPF.Services;
using FootballManager.WCF.Services;
using FootballManager.WCF.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

// תיקייה זמנית חדשה לכל הרצה.
var root = Path.Combine(Path.GetTempPath(), "FootballManagerSmoke-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
// הגדרות מיוחדות לבדיקה: מסד, פרופילים והרכבים בתיקייה הזמנית.
var builder = WebApplication.CreateBuilder();
builder.Configuration.AddInMemoryCollection(new Dictionary<string,string?>
{
    ["AccessDatabase:Path"] = Path.Combine(root,"test.accdb"), ["Profiles:Directory"] = Path.Combine(root,"profiles"),
    ["Lineups:Directory"] = Path.Combine(root,"plans"), ["FootballFeed:CacheDirectory"] = Path.Combine(root,"feed")
});
// יוצרים את אותן מחלקות שהשרת משתמש בהן, אבל עם המסד הזמני.
var database = new AccessDatabase(builder.Configuration,builder.Environment); database.Initialize();
var users = new AccessUserRepository(database); var hasher = new PasswordHasher<UserRecord>();
var feed = new FootballFeed(new HttpClient(new TestFeed()) { BaseAddress = new Uri("https://v3.football.api-sports.io/") }, new MemoryCache(new MemoryCacheOptions()), builder.Configuration);
var sessions = new LoginSessionStore(); var profiles = new FootballProfiles(database,builder.Configuration);var plans=new LineupPlans(database,builder.Configuration);
// היומן של הבדיקה. שומר את ההודעות ברשימה, כדי לבדוק מה נכתב בו.
var log = new TestLog();
var gemini = new GeminiChatProvider(new HttpClient(new BrokenAi()),builder.Configuration,log);
// השרת עצמו, בלי רשת. קוראים לפעולות שלו ישירות.
var service = new FootballManagerService(database,users,new AccessFootballRepository(database),new AccessMatchRepository(database),
    new AccessTransferRepository(database),new AccessPlayerStatisticRepository(database),hasher,sessions,new GeminiPlayerAnalysisProvider(gemini),gemini,
    new AiChatHistoryStore(),feed,profiles,plans,builder.Configuration);
var checkedCases=new List<string>();
// הפעולה שבודקת (assert): אם התנאי לא נכון, נזרקת חריגה וההרצה נעצרת עם FAILED.
void Check(bool ok,string name){if(!ok)throw new Exception("FAILED: "+name);checkedCases.Add(name);Console.WriteLine("PASS: "+name);}
// קיצור לשליחת פעולה לשרת.
async Task<FootballHubResponseDto> Call(string action,object payload,string token="")=>await service.FootballHubAsync(token,new(){Action=action,PayloadJson=JsonSerializer.Serialize(payload)});
// סיסמה לבדיקה בלבד. היא לא שייכת לאף חשבון אמיתי.
var password=Guid.NewGuid().ToString("N");
var baseProfile=new{displayName="בדיקת פרופיל",league=383,season=2024,team=1,player=0};
// כל מי שנרשם הוא שחקן, גם אם הבקשה מנסה לשלוח תפקיד אחר.
var manager=await Call("register",new{username="SmokeManager",password,role="Manager",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
Check(manager.Status==200&&users.FindByUsername("SmokeManager")!.Role=="Player","Registration ignores a role sent by the client");
// אדמין הופך שחקן למאמן. התפקיד נקרא מהמסד בכל בקשה, ולכן השינוי עובד מיד.
users.CreateInitialAdmin("SmokeAdmin",hasher.HashPassword(new UserRecord{Username="SmokeAdmin",Role="Admin"},password));
var admin=service.Login(new(){Username="SmokeAdmin",Password=password});
Check(service.UpdateUserRole(admin.SessionToken,users.FindByUsername("SmokeManager")!.UserId,"Manager").Succeeded,"Admin promotes a player to manager");
// שחקן יכול להירשם.
var a=await Call("register",new{username="SmokePlayer",password,role="Player",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
Check(a.Status==200&&a.SessionToken.Length>0,"Player registers with name and team");
// שחקן שני, כדי לבדוק שאחד לא רואה את הפרטים של האחר.
var b=await Call("register",new{username="OtherPlayer",password,role="Player",displayName="חשבון אחר",baseProfile.league,baseProfile.season,baseProfile.team});
Check(b.Status==200,"Second account registers");
// אי אפשר להירשם כאדמין.
await Call("register",new{username="AttackAdmin",password,role="Admin",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
Check(users.FindByUsername("AttackAdmin")!.Role=="Player","Public registration cannot create Admin");
// בדיקת אימות: מי שלא מחובר מקבל 401.
Check((await Call("session",new{})).Status==401,"Guest cannot read a private profile");
// בדיקת הרשאה: שחקן שמנסה פעולה של מאמן מקבל 403.
Check((await Call("coach.prepare",new{match=10},a.SessionToken)).Status==403,"Player cannot invoke coach AI");
// כל משתמש משנה רק את הפרופיל שלו.
Check((await Call("profile.save",new{displayName="שם מעודכן",league=383,season=2024,team=1,userId=999},a.SessionToken)).Status==200,"Profile saves with server-derived owner");
// שחקן אחר לא רואה את השינוי.
var other=await Call("session",new{owner=1},b.SessionToken);
Check(!other.DataJson.Contains("שם מעודכן"),"Other account cannot select profile owner");
// קבוצה שלא קיימת בליגה נחסמת.
Check((await Call("profile.save",new{displayName="בדיקה",league=383,season=2024,team=999},a.SessionToken)).Status==400,"Invalid club rejected in profile");
// הרכב עם שחקנים כפולים נחסם.
Check((await Call("plan.save",new{match=10,formation="4-3-3",starters=new[]{1,1,1,1,1,1,1,1,1,1,1},bench=Array.Empty<int>()},manager.SessionToken)).Status==400,"Duplicate lineup rejected");
// הרכב תקין נשמר ואפשר לטעון אותו שוב.
var plan=new{match=10,formation="4-3-3",starters=Enumerable.Range(1,11).ToArray(),bench=new[]{12}};
Check((await Call("plan.save",plan,manager.SessionToken)).Status==200,"Valid lineup persists");
Check((await Call("plan.load",new{match=10},manager.SessionToken)).DataJson.Contains("4-3-3"),"Saved lineup reloads");
// מאמן אחר לא רואה את ההרכב.
var otherManager=await Call("register",new{username="OtherManager",password,role="Manager",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
service.UpdateUserRole(admin.SessionToken,users.FindByUsername("OtherManager")!.UserId,"Manager");
var otherPlan=await Call("plan.load",new{match=10,owner=1},otherManager.SessionToken);
using(var data=JsonDocument.Parse(otherPlan.DataJson))Check(data.RootElement.GetProperty("plan").ValueKind==JsonValueKind.Null,"Another manager cannot read the first manager's lineup");
// שחקן לא יכול לראות הרכב של מאמן.
Check((await Call("plan.load",new{match=10},a.SessionToken)).Status==403,"Player cannot read manager lineup");
// מאמן לא יכול לתכנן משחק של קבוצה אחרת.
Check((await Call("plan.load",new{match=11},manager.SessionToken)).Status==403,"Coach cannot plan a fixture without their selected club");
// אין נתונים? השרת לא ממציא ניתוח.
Check((await Call("scout",new{league=383,season=2024,team=1,player=5000},a.SessionToken)).Status==404,"Missing player data does not produce invented AI analysis");
// תקלה ב־AI: המשתמש מקבל הודעה, והשרת כותב ליומן בלי המפתח ובלי השאלה.
var testKey=Guid.NewGuid().ToString("N");
Environment.SetEnvironmentVariable("FOOTBALLMANAGER_GEMINI_API_KEY",testKey);
var chat=await service.ChatAsync(new(){SessionToken=b.SessionToken,Question="שאלת בדיקה"});
Check(!chat.Succeeded&&chat.Message.Length>0&&log.Lines.Count==1,"AI failure returns a message and is logged once");
Check(!log.Lines[0].Contains(testKey)&&!log.Lines[0].Contains("שאלת בדיקה"),"AI log holds no key and no question");
// במסד נשמר Hash ולא הסיסמה.
var record=users.FindByUsername("SmokePlayer")!;
Check(record.PasswordHash!=password&&hasher.VerifyHashedPassword(record,record.PasswordHash,password)!=PasswordVerificationResult.Failed,"Password stored as verifiable hash");
// אחרי התנתקות האסימון לא עובד יותר.
service.Logout(a.SessionToken);Check((await Call("session",new{},a.SessionToken)).Status==401,"Logout invalidates session");
// הפעולות הישנות של השרת עדיין עובדות.
Check(service.GetPlayers("","",0,100).Succeeded,"Existing C2 contract still responds");
// בדיקות נוספות מול שרת שפועל באמת. רצות רק עם המילה --live.
if(args.Contains("--live"))
{
    var wpf=new WcfServiceClient();var response=await wpf.FootballHubAsync("",new(){Action="catalog"});
    Check(response.Status==200&&response.DataJson.Contains("383"),"WPF SOAP adapter reaches live server");
    Check((await wpf.FootballHubAsync("",new(){Action="session"})).Status==401,"WPF receives HTTP 401 for a private anonymous request");
    var android=new FootballManager.AndroidClient.Services.WcfClient(new HttpClient());
    var mobile=await android.CallAsync<FootballHubResponseDto>("FootballHub",("sessionToken",""),("request",new FootballHubRequestDto{Action="catalog"}));
    Check(mobile.Status==200&&mobile.DataJson.Contains("383"),"MAUI SOAP adapter reaches same live contract");
    Check((await android.FootballHubAsync("",new(){Action="session"})).Status==401,"MAUI receives HTTP 401 for a private anonymous request");
}
Console.WriteLine($"ALL {checkedCases.Count} CHECKS PASSED. Isolated test artifacts: {root}");

/// <summary>יומן לבדיקה. מממש את הממשק ILogger ושומר את ההודעות ברשימה.</summary>
sealed class TestLog : ILogger<GeminiChatProvider>
{
    // כל ההודעות שנכתבו.
    public List<string> Lines { get; } = [];
    /// <summary>לא נדרש בבדיקה.</summary>
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    /// <summary>היומן תמיד פעיל.</summary>
    public bool IsEnabled(LogLevel logLevel) => true;
    /// <summary>שומרת את ההודעה ברשימה.</summary>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
}

/// <summary>שירות AI מזויף שתמיד מחזיר שגיאה 500, כדי לבדוק איך השרת מתנהג בתקלה.</summary>
sealed class BrokenAi : HttpMessageHandler
{
    /// <summary>דריסה (override): מחזירה תשובת שגיאה בלי לפנות לאינטרנט.</summary>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
}

/// <summary>ספק נתונים מזויף (fake). יורש מ־HttpMessageHandler ומחזיר תשובות קבועות במקום לפנות לאינטרנט.</summary>
sealed class TestFeed : HttpMessageHandler
{
    /// <summary>דריסה (override): מחזירה סגל, משחק או קבוצה לפי הכתובת שביקשו.</summary>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
    {
        var path=request.RequestUri!.PathAndQuery;object data;
        if(path.Contains("players/squads"))data=new[]{new{players=Enumerable.Range(1,12).Select(i=>new{id=i,name="Test "+i,position=i==1?"Goalkeeper":"Attacker"})}};
        else if(path.Contains("fixtures?id="))data=new[]{new{teams=new{home=new{id=path.Contains("id=11")?3:1},away=new{id=2}},league=new{id=383,season=2024}}};
        else if(path.Contains("teams?"))data=new[]{new{team=new{id=1,name="Test club",logo="https://media.api-sports.io/football/teams/1.png"}}};
        else data=Array.Empty<object>();
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(new{errors=Array.Empty<string>(),response=data}),Encoding.UTF8,"application/json")});
    }
}

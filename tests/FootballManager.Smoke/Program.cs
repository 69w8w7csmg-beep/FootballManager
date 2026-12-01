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

// בדיקות מבודדות: מאגר Access זמני וספק דמה מוזרק, שלעולם אינו מוצג למשתמש כנתון אמת.
var root = Path.Combine(Path.GetTempPath(), "FootballManagerSmoke-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var builder = WebApplication.CreateBuilder();
builder.Configuration.AddInMemoryCollection(new Dictionary<string,string?>
{
    ["AccessDatabase:Path"] = Path.Combine(root,"test.accdb"), ["Profiles:Directory"] = Path.Combine(root,"profiles"),
    ["Lineups:Directory"] = Path.Combine(root,"plans"), ["FootballFeed:CacheDirectory"] = Path.Combine(root,"feed")
});
var database = new AccessDatabase(builder.Configuration,builder.Environment); database.Initialize();
var users = new AccessUserRepository(database); var hasher = new PasswordHasher<UserRecord>();
var feed = new FootballFeed(new HttpClient(new TestFeed()) { BaseAddress = new Uri("https://v3.football.api-sports.io/") }, new MemoryCache(new MemoryCacheOptions()), builder.Configuration);
var sessions = new LoginSessionStore(); var profiles = new FootballProfiles(database,builder.Configuration);var plans=new LineupPlans(database,builder.Configuration);
var gemini = new GeminiChatProvider(new HttpClient(),builder.Configuration);
var service = new FootballManagerService(database,users,new AccessFootballRepository(database),new AccessMatchRepository(database),
    new AccessTransferRepository(database),new AccessPlayerStatisticRepository(database),hasher,sessions,new GeminiPlayerAnalysisProvider(gemini),gemini,
    new AiChatHistoryStore(),feed,profiles,plans,builder.Configuration);
var checkedCases=new List<string>();
void Check(bool ok,string name){if(!ok)throw new Exception("FAILED: "+name);checkedCases.Add(name);Console.WriteLine("PASS: "+name);}
async Task<FootballHubResponseDto> Call(string action,object payload,string token="")=>await service.FootballHubAsync(token,new(){Action=action,PayloadJson=JsonSerializer.Serialize(payload)});
var password="SmokeOnly!9283";
var baseProfile=new{displayName="בדיקת פרופיל",league=383,season=2024,team=1,player=0};
var manager=await Call("register",new{username="SmokeManager",password,role="Manager",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
Check(manager.Status==200&&manager.SessionToken.Length>0,"Manager registers without admin approval");
var a=await Call("register",new{username="SmokePlayer",password,role="Player",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
Check(a.Status==200,"Player registers with name and team");
var b=await Call("register",new{username="OtherPlayer",password,role="Player",displayName="חשבון אחר",baseProfile.league,baseProfile.season,baseProfile.team});
Check(b.Status==200,"Second account registers");
Check((await Call("register",new{username="AttackAdmin",password,role="Admin"})).Status==400,"Public registration cannot create Admin");
Check((await Call("session",new{})).Status==401,"Guest cannot read a private profile");
Check((await Call("coach.prepare",new{match=10},a.SessionToken)).Status==403,"Player cannot invoke coach AI");
Check((await Call("profile.save",new{displayName="שם מעודכן",league=383,season=2024,team=1,userId=999},a.SessionToken)).Status==200,"Profile saves with server-derived owner");
var other=await Call("session",new{owner=1},b.SessionToken);
Check(!other.DataJson.Contains("שם מעודכן"),"Other account cannot select profile owner");
Check((await Call("profile.save",new{displayName="בדיקה",league=383,season=2024,team=999},a.SessionToken)).Status==400,"Invalid club rejected in profile");
Check((await Call("plan.save",new{match=10,formation="4-3-3",starters=new[]{1,1,1,1,1,1,1,1,1,1,1},bench=Array.Empty<int>()},manager.SessionToken)).Status==400,"Duplicate lineup rejected");
var plan=new{match=10,formation="4-3-3",starters=Enumerable.Range(1,11).ToArray(),bench=new[]{12}};
Check((await Call("plan.save",plan,manager.SessionToken)).Status==200,"Valid lineup persists");
Check((await Call("plan.load",new{match=10},manager.SessionToken)).DataJson.Contains("4-3-3"),"Saved lineup reloads");
var otherManager=await Call("register",new{username="OtherManager",password,role="Manager",baseProfile.displayName,baseProfile.league,baseProfile.season,baseProfile.team});
var otherPlan=await Call("plan.load",new{match=10,owner=1},otherManager.SessionToken);
using(var data=JsonDocument.Parse(otherPlan.DataJson))Check(data.RootElement.GetProperty("plan").ValueKind==JsonValueKind.Null,"Another manager cannot read the first manager's lineup");
Check((await Call("plan.load",new{match=10},a.SessionToken)).Status==403,"Player cannot read manager lineup");
Check((await Call("plan.load",new{match=11},manager.SessionToken)).Status==403,"Coach cannot plan a fixture without their selected club");
Check((await Call("scout",new{league=383,season=2024,team=1,player=5000},a.SessionToken)).Status==404,"Missing player data does not produce invented AI analysis");
var record=users.FindByUsername("SmokePlayer")!;
Check(record.PasswordHash!=password&&hasher.VerifyHashedPassword(record,record.PasswordHash,password)!=PasswordVerificationResult.Failed,"Password stored as verifiable hash");
service.Logout(a.SessionToken);Check((await Call("session",new{},a.SessionToken)).Status==401,"Logout invalidates session");
Check(service.GetPlayers("","",0,100).Succeeded,"Existing C2 contract still responds");
// בדיקת החוזה החי בשני מתאמי הלקוחות, בלי חשיפה של מפתחות או אסימונים.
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

sealed class TestFeed : HttpMessageHandler
{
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

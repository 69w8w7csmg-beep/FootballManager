// מה הקובץ עושה: הקובץ שמפעיל את השרת. זה הקובץ הראשון שרץ בצד השרת.
// התיקייה: FootballManager.WCF = השרת.
// מי משתמש בו: Start-Server.ps1 מריץ אותו בעזרת dotnet run.
// הסדר: מכינים את המסד, רושמים את המחלקות, מגישים את האתר, פותחים את שירות ה־WCF ומתחילים להאזין.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Channels;
using CoreWCF.Description;
using System.Security.Cryptography;
using FootballManager.WCF.Contracts;
using FootballManager.WCF.Data;
using FootballManager.WCF.Services;
using FootballManager.WCF.Web;
using Microsoft.AspNetCore.Identity;

// מתחילים לבנות את השרת. כאן נקראות גם ההגדרות מהקובץ appsettings.json.
var builder = WebApplication.CreateBuilder(args);
// השרת מאזין רק למחשב הזה (localhost), בפורט 5152. מחשב אחר ברשת לא יכול להתחבר אליו.
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(builder.Configuration.GetValue("Server:Port", 5152));
});

// מכינים את מסד הנתונים לפני הכול. אם הקובץ או הטבלאות חסרים, הם נוצרים כאן.
var database = new AccessDatabase(builder.Configuration, builder.Environment);
// לפני הפעלת השירות מוודאים שמסד Access והטבלאות קיימים.
database.Initialize();

// פקודות תחזוקה. כשמריצים את השרת עם אחת המילים האלה, הוא מבצע את הפקודה ונסגר.
// --create-admin יוצר את האדמין הראשון.
if (args.Contains("--create-admin", StringComparer.OrdinalIgnoreCase))
{
    CreateInitialAdmin(database);
    return;
}

// --seed-demo-users יוצר שחקן ומאמן להדגמה.
if (args.Contains("--seed-demo-users", StringComparer.OrdinalIgnoreCase))
{
    CreateDemoUsers(database);
    return;
}

// --prepare-demo-accounts מכין שלושה חשבונות להדגמה עם סיסמאות חדשות.
if (args.Contains("--prepare-demo-accounts", StringComparer.OrdinalIgnoreCase))
{
    PrepareDemoAccounts(database);
    return;
}

// --seed-demo-content מכניס למסד קבוצות ושחקנים לדוגמה.
if (args.Contains("--seed-demo-content", StringComparer.OrdinalIgnoreCase))
{
    new AccessFootballRepository(database).SeedDemoContent();
    Console.WriteLine("נתוני ההדגמה לקבוצות, שחקנים וסגלים הוכנסו (או כבר קיימים).");
    return;
}

// מכאן רושמים את המחלקות של השרת. אחרי הרישום, השרת יוצר אותן לבד ומעביר אותן למי שצריך (Dependency Injection).
// Singleton = אובייקט אחד לכל זמן הריצה. Transient = אובייקט חדש בכל שימוש.
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton(database);
// מחלקות ה־Data: אחת לכל נושא במסד.
builder.Services.AddSingleton<AccessUserRepository>();
builder.Services.AddSingleton<AccessFootballRepository>();
builder.Services.AddSingleton<AccessMatchRepository>();
builder.Services.AddSingleton<AccessTransferRepository>();
builder.Services.AddSingleton<AccessPlayerStatisticRepository>();
// הופך סיסמה ל־Hash, כדי שהסיסמה עצמה לא תישמר במסד.
builder.Services.AddSingleton<PasswordHasher<UserRecord>>();
// זוכר מי מחובר עכשיו.
builder.Services.AddSingleton<LoginSessionStore>();
// זוכר את השיחות עם ה־AI.
builder.Services.AddSingleton<AiChatHistoryStore>();
// החיבור ל־Gemini. ממתין לתשובה עד 25 שניות, ולא כותב את המפתח ליומן.
builder.Services.AddHttpClient<GeminiChatProvider>(client => client.Timeout = TimeSpan.FromSeconds(25))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RedactLoggedHeaders(["x-goog-api-key", "Authorization"]);
builder.Services.AddMemoryCache();
// שמירת ההרכבים של המאמן.
builder.Services.AddSingleton<LineupPlans>();
// שמירת הפרופילים של המשתמשים.
builder.Services.AddSingleton<FootballProfiles>();
// החיבור ל־API-Football, האתר שנותן נתוני כדורגל אמיתיים. ממתין עד 15 שניות.
builder.Services.AddHttpClient<FootballFeed>(client =>
{
    client.BaseAddress = new Uri("https://v3.football.api-sports.io/");
    client.Timeout = TimeSpan.FromSeconds(15);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RedactLoggedHeaders(["x-apisports-key"]);
// ספק AI נוסף של OpenAI. הוא רשום כאן, אבל בפועל השורה הבאה בוחרת ב־Gemini.
builder.Services.AddHttpClient<OpenAiPlayerAnalysisProvider>(client =>
{
    // זמן קצוב קצר משאיר את חלון הלקוח זמין גם כששירות AI אינו עונה.
    client.Timeout = TimeSpan.FromSeconds(25);
});
// מי שמבקש PlayerAnalysisProvider מקבל את Gemini. אפשר להחליף ספק כאן בלי לשנות שאר הקוד.
builder.Services.AddTransient<PlayerAnalysisProvider>(services =>
    new GeminiPlayerAnalysisProvider(services.GetRequiredService<GeminiChatProvider>()));
// המחלקה הראשית של השרת. נוצרת מחדש לכל בקשה.
builder.Services.AddTransient<FootballManagerService>();

// הרישום הסתיים. מכאן מגדירים מה השרת עושה עם כל בקשה.
var app = builder.Build();

// מגישים את קבצי האתר. הדף הראשון הוא workspace.html.
var defaults = new DefaultFilesOptions();
defaults.DefaultFileNames.Clear();
defaults.DefaultFileNames.Add("workspace.html");
app.UseDefaultFiles(defaults);
app.UseStaticFiles();
// כשעובדים מתוך תיקיית הפיתוח, קבצי האתר נלקחים ישר מהתיקייה FootballManager.Web.
var presentation = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "FootballManager.Web"));
if (Directory.Exists(presentation)) app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(presentation)
});
// כניסה לכתובת הראשית מעבירה ל־workspace.html.
app.MapGet("/", () => Results.Redirect("/workspace.html"));

// פותחים את שירות ה־WCF. תוכנת ה־WPF ואפליקציית הטלפון פונות אליו בכתובת /FootballManagerService, בפרוטוקול SOAP.
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<FootballManagerService>();
    serviceBuilder.AddServiceEndpoint<FootballManagerService, IFootballManagerService>(
        new BasicHttpBinding(BasicHttpSecurityMode.None) { MaxReceivedMessageSize = 1024 * 1024, SendTimeout = TimeSpan.FromMinutes(2) },
        "/FootballManagerService");

    var metadata = app.Services.GetRequiredService<ServiceMetadataBehavior>();
    metadata.HttpsGetEnabled = true;
    metadata.HttpGetEnabled = false;
});

// הכתובות של האתר (HTTP ו־JSON). הקוד שלהן בתיקייה Web.
app.MapFootballManagerWebApi();
app.MapFootballFeed();
app.MapFootballWorkspace();

// מתחיל להאזין. השורה הזאת לא מסתיימת עד שסוגרים את השרת.
app.Run();

/// <summary>יוצרת את האדמין הראשון. מבקשת שם וסיסמה בחלון הפקודה, בודקת אותם ושומרת במסד Hash של הסיסמה.
/// אם כבר יש אדמין, לא עושה כלום. זו הדרך היחידה ליצור אדמין בלי שאדמין אחר ייצור אותו.</summary>
/// <param name="database">החיבור למסד הנתונים.</param>
static void CreateInitialAdmin(AccessDatabase database)
{
    var repository = new AccessUserRepository(database);
    if (repository.AnyAdminExists())
    {
        Console.WriteLine("כבר קיים חשבון Admin. לא נוצר חשבון נוסף.");
        return;
    }

    Console.WriteLine("יצירת Admin ראשוני מקומית. הסיסמה לא תוצג ולא תישמר בקוד.");
    string username;
    while (true)
    {
        Console.Write("שם משתמש (3-30 תווים באנגלית/ספרות/_): ");
        username = Console.ReadLine()?.Trim() ?? string.Empty;
        var error = AccountRules.ValidateUsername(username);
        if (error is null)
        {
            break;
        }

        Console.WriteLine(error);
    }

    // מבקשים את הסיסמה פעמיים, כדי לוודא שלא הייתה טעות הקלדה.
    var password = ReadPassword("סיסמה (8-128 תווים): ");
    var passwordError = AccountRules.ValidatePassword(password);
    if (passwordError is not null)
    {
        Console.WriteLine(passwordError);
        return;
    }

    var confirmation = ReadPassword("הקלד את הסיסמה שוב: ");
    if (!string.Equals(password, confirmation, StringComparison.Ordinal))
    {
        Console.WriteLine("הסיסמאות אינן תואמות.");
        return;
    }

    var user = new UserRecord { Username = username, Role = "Admin" };
    // שומרים Hash ולא את הסיסמה. אי אפשר להחזיר מה־Hash את הסיסמה.
    var hash = new PasswordHasher<UserRecord>().HashPassword(user, password);
    try
    {
        repository.CreateInitialAdmin(username, hash);
        Console.WriteLine("חשבון Admin נוצר בהצלחה. כעת אפשר להפעיל את שירות WCF.");
    }
    catch (InvalidOperationException exception)
    {
        Console.WriteLine(exception.Message);
    }
}

/// <summary>יוצרת שני חשבונות להדגמה: DemoPlayer ו־DemoManager, עם סיסמאות אקראיות. הסיסמאות מוצגות פעם אחת.</summary>
/// <param name="database">החיבור למסד הנתונים.</param>
static void CreateDemoUsers(AccessDatabase database)
{
    var repository = new AccessUserRepository(database);
    if (!repository.AnyAdminExists())
    {
        Console.WriteLine("יש ליצור Admin מקומי לפני יצירת משתמשי הדגמה.");
        return;
    }

    var playerPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    var managerPassword = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    var hasher = new PasswordHasher<UserRecord>();
    var player = new UserRecord { Username = "DemoPlayer", Role = "Player" };
    var manager = new UserRecord { Username = "DemoManager", Role = "Manager" };
    var playerHash = hasher.HashPassword(player, playerPassword);
    var managerHash = hasher.HashPassword(manager, managerPassword);

    try
    {
        repository.CreateDemoAccounts(playerHash, managerHash);
        Console.WriteLine("נוצרו שני חשבונות הדגמה. הסיסמאות מוצגות פעם אחת בלבד:");
        Console.WriteLine($"DemoPlayer: {playerPassword}");
        Console.WriteLine($"DemoManager: {managerPassword}");
        Console.WriteLine("שמור אותן במקום פרטי; במסד נשמרו hashes בלבד.");
    }
    catch (InvalidOperationException exception)
    {
        Console.WriteLine(exception.Message);
    }
}

/// <summary>מכינה שלושה חשבונות להצגה: אדמין, מאמן ושחקן. נותנת לכולם סיסמאות חדשות ומציגה אותן פעם אחת.</summary>
/// <param name="database">החיבור למסד הנתונים.</param>
static void PrepareDemoAccounts(AccessDatabase database)
{
    var repository = new AccessUserRepository(database);
    var hasher = new PasswordHasher<UserRecord>();
    var existingAdmin = repository.GetAll().FirstOrDefault(user => user.Role == "Admin" && user.Username != "DemoAdmin")
        ?? repository.GetAll().FirstOrDefault(user => user.Role == "Admin");
    if (existingAdmin is null)
    {
        Console.WriteLine("יש ליצור Admin לפני הכנת חשבונות ההדגמה.");
        return;
    }

    var accounts = new[]
    {
        (Username: existingAdmin.Username, Role: "Admin"),
        (Username: "DemoManager", Role: "Manager"),
        (Username: "DemoPlayer", Role: "Player")
    };
    var credentials = accounts.Select(item =>
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(10));
        var user = new UserRecord { Username = item.Username, Role = item.Role };
        return (item.Username, item.Role, Password: password, Hash: hasher.HashPassword(user, password));
    }).ToArray();

    repository.PrepareDemoAccounts(credentials.Select(item => (item.Username, item.Role, item.Hash)).ToArray());
    Console.WriteLine("חשבונות הדגמה מוכנים. שמור את הסיסמאות הבאות בנפרד מה-ZIP:");
    foreach (var item in credentials)
    {
        Console.WriteLine($"{item.Username}: {item.Password}");
    }
}

/// <summary>קוראת סיסמה מהמקלדת ומציגה כוכביות במקום האותיות.</summary>
/// <param name="prompt">הטקסט שמסביר למפעיל איזה נתון להקליד.</param>
/// <returns>הסיסמה שהוקלדה.</returns>
static string ReadPassword(string prompt)
{
    Console.Write(prompt);
    var characters = new List<char>();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            break;
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (characters.Count > 0)
            {
                characters.RemoveAt(characters.Count - 1);
                Console.Write("\b \b");
            }

            continue;
        }

        if (!char.IsControl(key.KeyChar))
        {
            characters.Add(key.KeyChar);
            Console.Write('*');
        }
    }

    return new string(characters.ToArray());
}


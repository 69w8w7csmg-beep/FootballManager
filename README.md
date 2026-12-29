# FootballManager

מערכת מידע בנושא כדורגל, בנויה בשיטת שרת ולקוח. פרויקט גמר של יניב בנינו בחלופה אפליקציות משולבות נתונים, 883589.

המערכת מציגה קבוצות, שחקנים, משחקים והרכבים אמיתיים מ־API-FOOTBALL. שחקן ומאמן יכולים לפתוח חשבון, ומאמן יכול לתכנן הרכב ולשמור אותו. Gemini מנתח נתונים של שחקנים ומשחקים. מסכי השלבים הקודמים, שעובדים מול Access, נשמרו גם הם.

## איך מריצים

1. מורידים את הענף `main`.
2. מגדירים את מפתחות השירותים כמשתני סביבה, לפי הטבלה למטה.
3. לוחצים פעמיים על `Run-FootballManager.cmd`. הקובץ בונה את השרת ואת WPF ומפעיל את שניהם.

אפשר גם להפעיל כל חלק לבד:

| קובץ | מה הוא מפעיל |
|---|---|
| `Start-All.ps1` | שרת ו־WPF יחד |
| `Start-Server.ps1` | שרת ואתר, בכתובת http://localhost:5152/ |
| `Start-WPF.ps1` | לקוח Windows. השרת צריך לפעול קודם |
| `Start-MAUI.ps1` | בונה ומתקין את יישום Android על אמולטור או מכשיר מחובר |

### מה צריך להתקין

- .NET 9 SDK
- Windows עם Microsoft ACE OLE DB 16 בגרסת 64 סיביות, בשביל Access
- Microsoft Edge WebView2 Runtime, בשביל WPF
- Android SDK ו־workloads של MAUI, רק בשביל Android

### מפתחות

| משתנה סביבה | שימוש |
|---|---|
| `FOOTBALLMANAGER_FOOTBALL_API_KEY` | API-FOOTBALL. נתמך גם השם `FOOTBALLMANAGER_API_FOOTBALL_KEY` |
| `FOOTBALLMANAGER_GEMINI_API_KEY` | Gemini |

המפתחות נקראים בשרת בלבד. אין להכניס אותם לקוד או ל־GitHub. במנוי החינמי של API-FOOTBALL יש מכסת בקשות, ולא כל עונה זמינה. מידע שלא פורסם מוצג כחסר.

## מבנה המאגר

| תיקייה | תפקיד |
|---|---|
| `_SLN` | כל קובצי ה־Solution. מכאן פותחים את הפרויקט ב־Visual Studio |
| `FootballManager.WCF` | השרת: חוזה השירות, הלוגיקה, ההרשאות והגישה ל־Access |
| `FootballManager.Contracts` | מחלקות DTO משותפות לשרת וללקוחות |
| `FootballManager.WPF` | לקוח Windows: `Views`, `ViewModels`, `Services`, `Models`, `Resources`, `Images` |
| `FootballManager.Web` | קובצי האתר וסביבת הכדורגל |
| `FootballManager.Android` | לקוח Android ב־MAUI |
| `tests` | בדיקות אוטומטיות |
| `learning` | שיעורים ומפת קוד ללימוד |
| `docs` | תיעוד של שלבים קודמים ופירוט השינויים |
| `packages` | חבילות קוד מקור מ־01/12/2026 |
| `submissions` | קובצי ההגשה של כל סבב ושלב |

קובצי ה־Solution נמצאים בתיקייה [`_SLN`](_SLN). לכל חלק יש קובץ משלו: `FootballManager.Server.sln`, `FootballManager.WPF.sln`, `FootballManager.MAUI.sln` ו־`FootballManager.Shared.sln`. הקובץ `FootballManager.All.sln` פותח את כל הפרויקטים יחד.

## תיעוד והגשות

- [ספר הפרויקט, שלב 10](submissions/stage10/Yaniv%20Banino,%20FootballManager,%20Stage%2010.docx), לפי גרסת הקוד `358b854`
- [שיעורים ומפת הקוד](learning/README.md)
- [פירוט השינויים מ־01/12/2026](docs/UPGRADE-2026-12-01.md)
- [תיעוד שלב 9](docs/README-stage9.md)
- הגשות קודמות: [סבב 2](submissions/cycle2), [סבב 3](submissions/cycle3), [סבב 4](submissions/cycle4), [שלב 8](submissions/stage8), [שלב 9](submissions/stage9)

## ענפים

`main` הוא הענף הראשי ובו הגרסה העדכנית. שאר הענפים הם היסטוריה של שלבי הפיתוח.

# FootballManager

[תוכנית לימודים ותרגול מהיסודות ועד לקוד](learning/README.md) — 68 שיעורים, מתוכם 28 שיעורי יסודות, ומפת הקוד לקריאה ולתרגול.

הגרסה העדכנית מציגה קבוצות, שחקנים, משחקים והרכבים אמיתיים מ־API-FOOTBALL. המסכים משתמשים בצבעי הפרויקט המקוריים: כחול כהה וצהוב. ברירת המחדל היא סביבת הכדורגל החדשה; מסכי השלבים הקודמים נשמרו לתאימות וללימוד.

## קבצים נפרדים

- `FootballManager.Server.sln` — שרת WCF ו־Access.
- `FootballManager.WPF.sln` — לקוח Windows בלבד והחוזים שהוא צריך.
- `FootballManager.MAUI.sln` — לקוח Android ב־MAUI והחוזים שלו.
- `FootballManager.Shared.sln` — DTOs משותפים.
- `FootballManager.Web` — קובצי מסכי האתר, בנפרד מקוד השרת.
- `FootballManager.All.sln` — כל הפרויקטים יחד.

## הפעלה

מריצים `Start-All.ps1` כדי לפתוח את השרת ואת WPF כתהליכים נפרדים. אפשר גם להפעיל בנפרד `Start-Server.ps1` ו־`Start-WPF.ps1`. האתר נמצא ב־http://localhost:5152/.

`Start-MAUI.ps1` בונה ומתקין את יישום Android על אמולטור או מכשיר מחובר. נדרשים .NET 9, Android SDK ו־workloads של MAUI. השרת דורש Windows וספק Microsoft ACE OLE DB 16 בגודל 64 סיביות. WPF משתמש ב־Microsoft Edge WebView2 Runtime.

מפתח API-FOOTBALL מוגדר בשרת בלבד. הקוד תומך גם בשם המקורי `FOOTBALLMANAGER_FOOTBALL_API_KEY` וגם בשם `FOOTBALLMANAGER_API_FOOTBALL_KEY`. מפתח הבינה נקרא מ־`FOOTBALLMANAGER_GEMINI_API_KEY`. אין להכניס מפתחות לקוד או לגיטהאב.

החשבון המקומי הוא במנוי חינמי. נתוני 2024 נבדקו; גישה לעונה הנוכחית ולכל דירוג תלויה בכיסוי ובמנוי. מידע חסר מוצג כחסר, ואינו מוחלף בשחקני דמה.

[פירוט השינויים, האחסון והבדיקות](UPGRADE-2026-12-01.md) · [תיעוד שלב 9 ההיסטורי](docs/README-stage9.md)

## ספר הפרויקט

[ספר שלב 10 המעודכן](submissions/stage10/Yaniv%20Banino,%20FootballManager,%20Stage%2010.docx) מתאר את סביבת הכדורגל בשלושת הלקוחות, את ההרשאות, האחסון, הבינה ומדריך המשתמש. הספר עודכן ב־02/12/2026 לפי גרסת הקוד `358b854`, וכולל נספח טקסט של 110 קובצי מקור. צילומי הגרסאות הקודמות מסומנים כתיעוד היסטורי.

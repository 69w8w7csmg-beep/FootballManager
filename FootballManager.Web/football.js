// מטרה: הפעולות הראשיות של football.html: טעינת ליגה, משחקים, קבוצות, סגל והרכבים.
// מי משתמש: football.html.
// פעולות: loadLeague טוענת ליגה, showStandings מציגה טבלה, showMatches משחקים, loadLineups הרכבים, loadSquad סגל.
// תלויות: נתיבי /api/football בשרת ופקדי העמוד.
// התיקייה: FootballManager.Web = האתר: HTML למבנה, CSS לעיצוב ו־JavaScript לפעולות.
// הדפדפן פונה לשרת שלנו (FootballFeedEndpoints.cs), והשרת פונה ל־API-Football.
// הקובץ מודיע לשני הקבצים האחרים מה נבחר, בעזרת CustomEvent.
// מושגים שחובה לדעת בקובץ הזה:
// - DOM = הדף כמו שהקוד רואה אותו. JavaScript משנה את ה־DOM, והמסך מתעדכן מיד.
// - מאזין לאירוע (event listener) = פעולה שרצה כשקורה משהו בדף, למשל לחיצה או שליחת טופס.
// - fetch = שולחת בקשת HTTP לשרת בלי לטעון את הדף מחדש.
// - Promise = תשובה שתגיע בהמשך. await מחכה לה, ו־Promise.all מחכה לכמה תשובות ביחד.
// - אירוע (event) = הודעה שמשהו קרה, למשל לחיצה. מי שנרשם לאירוע מקבל קריאה כשהוא קורה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
(() => {
  // קיצור למציאת רכיב לפי ה־id שלו.
  const $ = id => document.getElementById(id);
  // המשחקים שנטענו, והמשחק שנבחר.
  let matches = [];
  let match = null;
  // מספר הטעינה האחרונה. לפיו מתעלמים מתשובות ישנות.
  let version = 0;
  // הספק כותב עמדה ומצב משחק באנגלית או בקיצור. כאן התרגום לעברית.
  const positions = { Goalkeeper: 'שוערים', Defender: 'הגנה', Midfielder: 'קישור', Attacker: 'התקפה' };
  const statuses = { FT: 'הסתיים', AET: 'הסתיים בהארכה', PEN: 'הסתיים בפנדלים', NS: 'טרם התחיל', TBD: 'השעה לא נקבעה', PST: 'נדחה', CANC: 'בוטל', ABD: 'הופסק' };

  // שמות הטבלאות של ליגת העל.
  const rounds = { 'Regular Season': 'העונה הסדירה', 'Championship Round': 'פלייאוף עליון', 'Relegation Round': 'פלייאוף תחתון' };

  // יוצרת רכיב חדש. textContent מציג טקסט בלבד ולא מריץ אותו כקוד (הגנה מ־XSS).
  function node(tag, text, className) {
    const element = document.createElement(tag);
    if (text != null) element.textContent = text;
    if (className) element.className = className;
    return element;
  }

  // יוצרת תמונה של סמל או שחקן. מרשה רק תמונות מהאתר של ספק הנתונים. lazy = התמונה נטענת רק כשמגיעים אליה.
  function image(url, className) {
    const picture = node('img', null, className);
    picture.alt = '';
    picture.loading = 'lazy';
    picture.addEventListener('error', () => { picture.style.visibility = 'hidden'; });
    if (/^https:\/\/(media\.api-sports\.io|media\.api-football\.com)\//.test(url || '')) picture.src = url;
    else picture.style.visibility = 'hidden';
    return picture;
  }

  // מביאה JSON מהשרת. אם הייתה שגיאה, זורקת את ההודעה.
  async function read(path) {
    const response = await fetch('/api/football/' + path);
    const data = await response.json();
    if (!response.ok) throw new Error(data.message || 'הבקשה לשרת נכשלה.');
    return data;
  }

  // ממלאת רשימה נפתחת.
  function options(id, rows, key, text) {
    $(id).replaceChildren(...rows.map(row => new Option(text(row), key(row))));
    $(id).disabled = rows.length === 0;
  }

  // בונה את לוח התוצאה: קבוצת הבית מימין, התוצאה באמצע, קבוצת החוץ משמאל.
  function scoreboard(game) {
    const board = node('div', null, 'scoreboard');
    const side = team => {
      const box = node('div');
      box.append(image(team.logo, 'crest'), node('strong', team.name));
      return box;
    };
    const middle = node('div', `${game.goals?.home ?? '–'} : ${game.goals?.away ?? '–'}`, 'score');
    middle.append(node('small', statuses[game.fixture.status?.short] ?? 'במשחק'));
    board.append(side(game.teams.home), middle, side(game.teams.away));
    return board;
  }

  // בחירת משחק: מציגה את התוצאה ומודיעה לשאר הדף.
  function selectMatch(game) {
    match = game ?? null;
    for (const row of $('matches').children) row.classList.toggle('selected', Number(row.dataset.id) === match?.fixture.id);
    $('match-score').replaceChildren(...(match ? [scoreboard(match)] : []));
    $('lineups').disabled = !match;
    $('lineup-message').textContent = '';
    $('match-lineups').replaceChildren();
    document.dispatchEvent(new CustomEvent('football-match-selected', { detail: match }));
  }

  // מציגה את רשימת המשחקים. כל משחק הוא כפתור.
  function showMatches() {
    $('matches').replaceChildren(...matches.map(game => {
      const row = node('button', null, 'match');
      row.type = 'button';
      row.dataset.id = game.fixture.id;
      const info = node('span', null, 'match-info');
      info.append(node('span', new Date(game.fixture.date).toLocaleDateString('he-IL')), node('span', statuses[game.fixture.status?.short] ?? 'במשחק'));
      row.append(info);
      for (const side of ['home', 'away']) {
        const team = game.teams[side];
        const line = node('span', null, team.winner ? 'match-side winner' : 'match-side');
        line.append(image(team.logo, 'crest'), node('span', team.name), node('strong', game.goals?.[side] ?? '–'));
        row.append(line);
      }
      row.addEventListener('click', () => selectMatch(game));
      return row;
    }));
  }

  // מציגה את טבלת הליגה. בליגת העל יש כמה טבלאות (עונה סדירה ופלייאוף), ולכן עוברים על כולן.
  function showStandings(groups) {
    // הכותרות: extra = עמודה שמוסתרת בטלפון.
    const columns = [['מקום', 'rank'], ['קבוצה', 'club'], ['משחקים', ''], ['ניצחונות', 'extra'], ['תיקו', 'extra'],
      ['הפסדים', 'extra'], ['שערים', 'extra'], ['הפרש', ''], ['נקודות', 'points']];
    const blocks = groups.map(rows => {
      const table = node('table');
      const head = table.createTHead().insertRow();
      for (const [title, style] of columns) {
        const cell = node('th', title, style === 'extra' || style === 'club' ? style : '');
        cell.scope = 'col';
        head.append(cell);
      }
      const body = table.createTBody();
      for (const row of rows) {
        // הספק כותב ב־description לאן המקום מוביל, למשל Champions League או Relegation (ירידה).
        const line = body.insertRow();
        const note = row.description ?? '';
        if (/relegation/i.test(note) && !/round|group/i.test(note)) line.className = 'down';
        else if (/champions league|europa|conference|libertadores/i.test(note)) line.className = 'top';
        const club = node('span', null, 'club-name');
        club.append(image(row.team.logo, 'crest'), node('span', row.team.name));
        // הפרש חיובי מוצג עם פלוס. הסימן \u200E שומר על הסימן בצד הנכון בעברית.
        const difference = `\u200E${row.goalsDiff > 0 ? '+' : ''}${row.goalsDiff}`;
        const values = [row.rank, club, row.all.played, row.all.win, row.all.draw, row.all.lose,
          `${row.all.goals.for}:${row.all.goals.against}`, difference, row.points];
        // insertCell מוסיפה תא לשורה.
        values.forEach((value, i) => {
          const cell = line.insertCell();
          cell.className = columns[i][1];
          cell.append(value);
        });
      }
      // יש כמה טבלאות? כותבים מעל כל אחת את השם שלה.
      return groups.length === 1 ? [table] : [node('h3', rounds[rows[0]?.group?.split(': ').pop()] ?? rows[0]?.group), table];
    });
    $('standings').replaceChildren(...blocks.flat());
    // מקרא: מה אומר כל צבע. מוצג רק אם הצבע מופיע בטבלה.
    const legend = node('p', null, 'legend');
    if ($('standings').querySelector('.top')) legend.append(node('span', 'מקום שמוביל לאירופה'));
    if ($('standings').querySelector('.down')) legend.append(node('span', 'ירידת ליגה', 'down'));
    if (legend.children.length) $('standings').append(legend);
    $('standings-message').textContent = groups.length ? '' : 'אין טבלה זמינה לעונה זו.';
  }

  // כפתור „טען משחקים וקבוצות”: מביאה הכול לפי הליגה והעונה.
  async function loadLeague(event) {
    event.preventDefault();
    const request = ++version;
    const query = new URLSearchParams({ league: $('league').value, season: $('season').value });
    $('load').disabled = true;
    $('message').textContent = 'טוען נתונים מהשרת…';
    matches = [];
    $('matches').replaceChildren();
    $('team').replaceChildren();
    $('players').replaceChildren();
    $('standings').replaceChildren();
    $('team').disabled = $('squad').disabled = true;
    $('standings-message').textContent = '';
    $('squad-message').textContent = '';
    selectMatch(null);
    // שלוש בקשות ביחד. allSettled אומר שגם אם אחת נכשלה, השאר מוצגות.
    const [fixtures, clubs, table] = await Promise.allSettled([read('matches?' + query), read('teams?' + query), read('standings?' + query)]);
    if (request !== version) return;
    const errors = [...new Set([fixtures, clubs].filter(item => item.status === 'rejected').map(item => item.reason.message))];
    // המשחקים: הקרוב ביותר להיום מוצג ראשון.
    if (fixtures.status === 'fulfilled') {
      const now = Date.now();
      matches = fixtures.value.sort((a,b) => Math.abs(a.fixture.timestamp * 1000 - now) - Math.abs(b.fixture.timestamp * 1000 - now));
      showMatches();
      selectMatch(matches[0]);
    }
    // הקבוצות.
    if (clubs.status === 'fulfilled') {
      options('team', clubs.value, item => item.team.id, item => item.team.name);
      $('squad').disabled = clubs.value.length === 0;
    }
    // טבלת הליגה.
    if (table.status === 'fulfilled') showStandings(table.value[0]?.league?.standings ?? []);
    else $('standings-message').textContent = table.reason.message;
    // מודיעים ל־player-performance.js שהליגה נטענה.
    document.dispatchEvent(new CustomEvent('football-league-loaded', { detail: {
      matches, league: Number($('league').value), season: Number($('season').value)
    } }));
    $('message').textContent = errors.join(' ') || (matches.length || $('team').value ? 'בחר משחק או קבוצה.' : 'אין נתונים לליגה ולעונה שנבחרו.');
    $('load').disabled = false;
  }

  // מציגה את הסגל בכרטיסים, מחולק לפי עמדה.
  function showSquad(players) {
    const blocks = [];
    for (const [key, title] of Object.entries(positions)) {
      const group = players.filter(player => player.position === key);
      if (!group.length) continue;
      const line = node('div', null, 'squad-line');
      for (const player of group) {
        const card = node('div', null, 'player');
        const text = node('div', player.name);
        text.append(node('small', player.age ? `גיל ${player.age}` : 'גיל לא פורסם'));
        card.append(image(player.photo), text);
        if (player.number != null) card.append(node('span', player.number, 'number'));
        line.append(card);
      }
      blocks.push(node('h3', title), line);
    }
    $('players').replaceChildren(...blocks);
  }

  // כפתור „הצג סגל”.
  async function loadSquad() {
    const selected = $('team').value;
    const request = version;
    $('players').replaceChildren();
    $('squad-message').textContent = 'טוען סגל…';
    try {
      const groups = await read('squad/' + selected);
      if (request !== version || selected !== $('team').value) return;
      const players = groups[0]?.players ?? [];
      document.dispatchEvent(new CustomEvent('football-squad-loaded', { detail: { team: Number(selected), players } }));
      showSquad(players);
      $('squad-message').textContent = players.length ? 'הסגל הנוכחי של הקבוצה לפי הספק.' : 'לא פורסם סגל לקבוצה שנבחרה.';
    } catch (error) {
      if (request === version && selected === $('team').value) $('squad-message').textContent = error.message;
    }
  }

  // מציירת שחקנים על המגרש לפי המערך, למשל 4-3-3. השוער למטה וההתקפה למעלה.
  function drawPitch(field, players, formation) {
    const lines = [1, ...(formation || '4-3-3').split('-').map(Number)];
    let next = 0;
    field.replaceChildren(...lines.flatMap((count, line) => Array.from({ length: count }, (_, place) => {
      const player = players[next++];
      if (!player) return null;
      // הספק נותן לכל שחקן מקום: grid הוא „שורה:טור”. אם אין, משתמשים בסדר של הרשימה.
      const grid = /^\d+:\d+$/.test(player.grid || '') ? player.grid.split(':').map(Number) : null;
      const row = grid ? grid[0] : line + 1;
      const column = grid ? grid[1] : place + 1;
      const inRow = grid ? players.filter(other => other.grid?.startsWith(row + ':')).length : count;
      const spot = node('div', null, row === 1 ? 'pitch-player keeper' : 'pitch-player');
      spot.style.width = `${Math.min(30, 96 / inRow)}%`;
      spot.style.left = `${(column - 0.5) / inRow * 100}%`;
      spot.style.top = `${86 - (row - 1) * (76 / (lines.length - 1))}%`;
      spot.append(node('span', player.number ?? '', 'shirt'), node('span', player.name, 'pitch-name'));
      return spot;
    })).filter(Boolean));
  }

  // כפתור „הרכבים שפורסמו”: מגרש ומחליפים לכל אחת משתי הקבוצות.
  async function loadLineups() {
    const selected = match;
    $('match-lineups').replaceChildren();
    $('lineup-message').textContent = 'טוען הרכבים…';
    try {
      const teams = await read('lineups/' + selected.fixture.id);
      // נבחר משחק אחר בזמן ההמתנה? מתעלמים מהתשובה.
      if (selected !== match) return;
      for (const team of teams) {
        const away = team.team.id === match.teams.away.id;
        const section = node('section', null, away ? 'lineup-team away' : 'lineup-team');
        const title = node('h3', null, 'lineup-title');
        title.append(image(team.team.logo, 'crest'), node('span', [team.team.name, team.formation].filter(Boolean).join(' · ')));
        const field = node('div', null, 'pitch');
        drawPitch(field, (team.startXI ?? []).map(row => row.player), team.formation);
        const bench = node('div', null, 'bench');
        bench.append(...(team.substitutes ?? []).map(row => node('span', [row.player.number, row.player.name].filter(value => value != null).join(' · '))));
        section.append(title, field, node('strong', 'מחליפים'), bench);
        $('match-lineups').append(section);
      }
      $('lineup-message').textContent = teams.length ? '' : 'עדיין אין הרכבים שפורסמו למשחק הזה אצל הספק.';
    } catch (error) {
      if (selected === match) $('lineup-message').textContent = error.message;
    }
  }

  // „תצוגת מערך”: מציירת 11 חולצות לפי המערך שנבחר, בלי שמות של שחקנים אמיתיים.
  function paintFormation() {
    const formation = $('formation').value;
    const lines = formation.split('-').map(Number);
    const names = ['שוער', ...lines.flatMap((count, i) => Array(count).fill(i === 0 ? 'הגנה' : i === lines.length - 1 ? 'התקפה' : 'קישור'))];
    drawPitch($('pitch'), names.map((name, i) => ({ name, number: i + 1 })), formation);
  }

  // מה שקורה כשהדף נפתח: טוענים ליגות, מערכים ועונה.
  async function initialize() {
    try {
      const catalog = await read('catalog');
      options('league', catalog.leagues, item => item.id, item => item.name);
      options('formation', catalog.formations, item => item, item => item);
      $('season').value = catalog.season;
      $('season').max = new Date().getFullYear();
      $('load').disabled = false;
      paintFormation();
    } catch (error) { $('message').textContent = error.message; }
  }

  // מאזין לאירוע (event listener): מכאן: איזה פקד מפעיל איזו פעולה.
  $('filters').addEventListener('submit', loadLeague);
  $('team').addEventListener('change', () => {
    $('players').replaceChildren();
    $('squad-message').textContent = '';
  });
  $('lineups').addEventListener('click', loadLineups);
  $('squad').addEventListener('click', loadSquad);
  $('formation').addEventListener('change', paintFormation);
  initialize();
})();

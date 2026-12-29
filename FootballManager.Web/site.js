// מטרה: הפעולות של index.html: ניווט, כניסה, הרשמה, שחקנים, קבוצות ואזור אישי.
// מי משתמש: index.html ודפדפן המשתמש.
// פעולות: בדיקת קלט, התחברות, טעינת תוכן וניהול משתמשים.
// תלויות: FootballManagerWebApi ו־DOM.
// התיקייה: FootballManager.Web = האתר: HTML למבנה, CSS לעיצוב ו־JavaScript לפעולות.
// הדרך של כל לחיצה: כפתור, פעולה כאן, api, השרת (FootballManagerWebApi.cs), ובחזרה למסך.
// הבדיקות כאן נועדו לנוחות בלבד. השרת בודק שוב את הנתונים ואת ההרשאות.
// מושגים שחובה לדעת בקובץ הזה:
// - DOM = הדף כמו שהקוד רואה אותו. JavaScript משנה את ה־DOM, והמסך מתעדכן מיד.
// - מאזין לאירוע (event listener) = פעולה שרצה כשקורה משהו בדף, למשל לחיצה או שליחת טופס.
// - fetch = שולחת בקשת HTTP לשרת בלי לטעון את הדף מחדש.
// - Promise = תשובה שתגיע בהמשך. await מחכה לה, ו־Promise.all מחכה לכמה תשובות ביחד.
// - JSON = טקסט שמתאר נתונים בזוגות של שם וערך.
// - מצב (state) = מה שהדף זוכר כרגע: מי מחובר, מה נבחר ואילו נתונים נטענו.
// - XSS = ניסיון להכניס קוד לדף דרך טקסט שמשתמש כתב. מונעים אותו כשמציגים את הטקסט כטקסט בלבד.
// - בדיקת תקינות (validation) = בודקים שהקלט הגיוני לפני שמשתמשים בו. בלקוח זה לנוחות, ובשרת זה לאבטחה.
// סימון AI: הקוד בקובץ הזה נכתב בעזרת כלי AI.
(() => {
  // קיצור למציאת רכיב ב־DOM לפי בורר (selector), למשל $('#logout').
  const $ = (selector) => document.querySelector(selector);
  // המצב (state): מה שהדף זוכר. מי מחובר, השחקנים, הקבוצות והחשבונות.
  const state = { user: null, players: [], teams: [], adminUsers: [], adminSection: 'users' };
  // שמות התפקידים בעברית.
  const roleLabels = { Guest: 'אורח', Player: 'שחקן', Manager: 'מאמן', Admin: 'מנהל מערכת' };
  // הגנה מ־XSS: הופכת סימנים מיוחדים לטקסט רגיל, כדי שמשתמש לא יוכל להכניס קוד לדף.
  const esc = (value) => String(value ?? '').replace(/[&<>"']/g, (char) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);

  // שולחת בקשת HTTP לשרת עם fetch ומחזירה את תשובת ה־JSON. אם השרת החזיר שגיאה, זורקת הודעה.
  async function api(url, options = {}) {
    const response = await fetch(url, { credentials: 'same-origin', headers: { 'Content-Type': 'application/json', ...(options.headers || {}) }, ...options });
    const payload = response.status === 204 ? {} : await response.json().catch(() => ({}));
    if (!response.ok) throw new Error(payload.message || `שגיאת שירות (${response.status})`);
    return payload;
  }

  // מציגה הודעה במקום המתאים. הודעת שגיאה מוצגת בצבע אחר.
  function setMessage(selector, message, error = false) {
    const el = $(selector); if (!el) return;
    el.textContent = message || ''; el.classList.toggle('error', error);
  }

  // הניווט: מציגה מסך אחד ומסתירה את השאר, בלי לטעון את הדף מחדש (SPA). אם צריך, טוענת נתונים.
  function showView(name) {
    document.querySelectorAll('.view').forEach((view) => view.classList.toggle('active', view.id === `view-${name}`));
    document.querySelectorAll('.nav-link').forEach((button) => button.classList.toggle('active', button.dataset.view === name));
    if (name === 'players') loadPlayers();
    if (name === 'teams') loadTeams();
    if (name === 'dashboard') loadDashboard();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  // מעדכנת את הסרגל: שם המשתמש, ואילו כפתורים להציג.
  function updateAccountBar() {
    const loggedIn = Boolean(state.user);
    $('#account-label').textContent = loggedIn ? `${state.user.username} · ${roleLabels[state.user.role] || state.user.role}` : 'אורח';
    $('#login-open').classList.toggle('hidden', loggedIn);
    $('#register-open').classList.toggle('hidden', loggedIn);
    $('#logout').classList.toggle('hidden', !loggedIn);
    $('#dashboard-open').classList.toggle('hidden', !loggedIn);
  }

  // בונה כרטיס של שחקן. כפתור המועדפים מוצג רק לשחקן מחובר.
  function playerCard(player, allowFavorite = false) {
    const favorite = allowFavorite ? `<button class="mini-button favorite-button" data-favorite="${player.playerId}">＋ הוסף למועדפים</button>` : '';
    return `<article class="player-card"><span class="rating">${esc(player.rating)}</span><h3>${esc(player.firstName)} ${esc(player.lastName)}</h3><div class="player-meta">${esc(player.position)} · גיל ${esc(player.age)}</div><div class="player-stats"><span>מהירות ${esc(player.speed)}</span><span>מסירה ${esc(player.passing)}</span><span>הגנה ${esc(player.defense)}</span></div>${favorite}</article>`;
  }

  // מביאה שחקנים לפי החיפוש והעמדה ומציגה כרטיסים.
  async function loadPlayers() {
    const box = $('#players-list'); box.innerHTML = '<p class="muted">טוען נתונים…</p>';
    const params = new URLSearchParams();
    if ($('#player-search').value.trim()) params.set('searchText', $('#player-search').value.trim());
    if ($('#position-filter').value) params.set('position', $('#position-filter').value);
    try {
      const result = await api(`/api/players?${params}`); state.players = result.players || [];
      box.innerHTML = state.players.length ? state.players.map((player) => playerCard(player, state.user?.role === 'Player')).join('') : '<p class="muted">לא נמצאו שחקנים. בדוק שנתוני ההדגמה נוספו למסד.</p>';
      setMessage('#players-message', result.message);
    } catch (error) { box.innerHTML = ''; setMessage('#players-message', error.message, true); }
  }

  // מביאה את הקבוצות ומציגה כרטיסים.
  async function loadTeams() {
    const box = $('#teams-list'); box.innerHTML = '<p class="muted">טוען נתונים…</p>';
    try {
      const result = await api('/api/teams'); state.teams = result.teams || [];
      box.innerHTML = state.teams.length ? state.teams.map((team) => `<article class="team-card" data-team="${team.teamId}"><span class="eyebrow">${esc(team.country)}</span><h3>${esc(team.name)}</h3><p>${esc(team.league)} · תקציב ${Number(team.budget).toLocaleString('he-IL')}</p></article>`).join('') : '<p class="muted">אין קבוצות במסד. הפעל הכנת נתוני ההדגמה.</p>';
      setMessage('#teams-message', result.message);
    } catch (error) { box.innerHTML = ''; setMessage('#teams-message', error.message, true); }
  }

  // לחיצה על קבוצה: מביאה את הסגל שלה.
  async function loadRoster(teamId) {
    const team = state.teams.find((item) => item.teamId === Number(teamId));
    if (!team) return;
    $('#roster-title').textContent = team.name;
    $('#roster-panel').classList.remove('hidden');
    const result = await api(`/api/teams/${teamId}/roster`);
    $('#roster-list').innerHTML = (result.players || []).length ? result.players.map((player) => playerCard(player, false)).join('') : '<p class="muted">אין שחקנים בסגל הפעיל של הקבוצה.</p>';
  }

  // פותחת את האזור האישי ומציגה רק את החלק של התפקיד המחובר.
  async function loadDashboard() {
    if (!state.user) return showView('home');
    $('#dashboard-title').textContent = `שלום, ${state.user.username}`;
    $('#dashboard-subtitle').textContent = `מחובר בתפקיד ${roleLabels[state.user.role] || state.user.role}. הפעולות נבדקות גם בשירות.`;
    ['player', 'manager', 'admin'].forEach((role) => $(`#${role}-dashboard`).classList.toggle('hidden', state.user.role.toLowerCase() !== role));
    if (state.user.role === 'Player') await loadFavorites();
    if (state.user.role === 'Manager') await loadManagerTools();
    if (state.user.role === 'Admin') await loadAdminUsers();
  }

  // מביאה את המועדפים של השחקן המחובר.
  async function loadFavorites() {
    try {
      const result = await api('/api/favorites');
      $('#favorites-list').innerHTML = (result.players || []).length ? result.players.map((player) => `<div class="compact-row"><span>${esc(player.firstName)} ${esc(player.lastName)}<small>${esc(player.position)} · דירוג ${esc(player.rating)}</small></span><button class="mini-button" data-remove-favorite="${player.playerId}">הסר</button></div>`).join('') : '<p class="muted">עדיין לא שמרת שחקנים.</p>';
    } catch (error) { $('#favorites-list').innerHTML = `<p class="muted">${esc(error.message)}</p>`; }
  }

  // מביאה למאמן את השחקנים והקבוצות. Promise.all שולח את שתי הבקשות ביחד.
  async function loadManagerTools() {
    try {
      const [playerResult, teamResult] = await Promise.all([api('/api/players'), api('/api/teams')]);
      state.players = playerResult.players || []; state.teams = teamResult.teams || [];
      $('#manager-players-list').innerHTML = state.players.map((player) => `<div class="compact-row"><span>${esc(player.firstName)} ${esc(player.lastName)}<small>${esc(player.position)} · ${esc(player.rating)}</small></span><button class="mini-button danger" data-delete-player="${player.playerId}">מחק</button></div>`).join('') || '<p class="muted">אין שחקנים.</p>';
      $('#manager-player-select').innerHTML = state.players.map((player) => `<option value="${player.playerId}">${esc(player.firstName)} ${esc(player.lastName)}</option>`).join('');
      $('#manager-team-select').innerHTML = state.teams.map((team) => `<option value="${team.teamId}">${esc(team.name)}</option>`).join('');
    } catch (error) { setMessage('#manager-message', error.message, true); }
  }

  // מציגה את אזור האדמין לפי הכרטיס שנבחר.
  function renderUsers() {
    const users = state.adminUsers;
    $('#admin-users-count').textContent = `${users.length} חשבונות במערכת`;
    $('#admin-blocked-count').textContent = `${users.filter((user) => user.isBlocked).length} חסומים`;
    $('#admin-stat-summary').textContent = `${users.filter((user) => !user.isBlocked).length} פעילים`;
    const counts = { Player: 0, Manager: 0, Admin: 0 };
    users.forEach((user) => { if (Object.hasOwn(counts, user.role)) counts[user.role]++; });
    const title = { users: 'משתמשי המערכת', control: 'חשבונות בבקרה', stats: 'סטטיסטיקת חשבונות', communication: 'ספר המשתמשים' };
    const subtitle = { users: 'פעולות ניהול נשמרות במסד דרך WCF', control: 'רשימת החשבונות החסומים והפעילים', stats: 'ספירה חיה מטבלת Users', communication: 'שמות משתמש ותפקידים מתוך Users' };
    $('#admin-section-title').textContent = title[state.adminSection];
    $('#admin-section-eyebrow').textContent = subtitle[state.adminSection];
    $('#admin-create-area').classList.toggle('hidden', state.adminSection !== 'users');
    if (state.adminSection === 'stats') {
      $('#admin-section-body').innerHTML = `<div class="stats-grid">${[['כל החשבונות', users.length], ['פעילים', users.filter((user) => !user.isBlocked).length], ['שחקנים', counts.Player], ['מאמנים', counts.Manager], ['מנהלי מערכת', counts.Admin], ['חסומים', users.filter((user) => user.isBlocked).length]].map(([label, value]) => `<div class="stat-box"><b>${value}</b><span>${label}</span></div>`).join('')}</div>`;
      return;
    }
    const visible = state.adminSection === 'control' ? users.filter((user) => user.isBlocked) : users;
    if (state.adminSection === 'communication') {
      $('#admin-section-body').innerHTML = `<p class="muted">ספר המשתמשים מציג את המידע הקיים בטבלת Users. אין בטבלה כתובות דוא״ל או הודעות, ולכן אין כאן שליחת הודעות.</p>${userTable(visible, false, true)}`;
      return;
    }
    $('#admin-section-body').innerHTML = userTable(visible, state.adminSection === 'users', false);
  }

  // בונה את טבלת החשבונות עם הכפתורים: שינוי תפקיד, חסימה ומחיקה.
  function userTable(users, actions, copy) {
    if (!users.length) return '<p class="muted">אין חשבונות להצגה.</p>';
    return `<div class="table-scroll"><table class="data-table"><thead><tr><th>שם משתמש</th><th>תפקיד</th><th>מצב</th><th>${actions ? 'פעולות' : (copy ? 'כלי עזר' : '')}</th></tr></thead><tbody>${users.map((user) => `<tr><td>${esc(user.username)}</td><td>${esc(roleLabels[user.role] || user.role)}</td><td><span class="badge ${user.isBlocked ? 'blocked' : ''}">${user.isBlocked ? 'חסום' : 'פעיל'}</span></td><td>${actions ? `<div class="table-actions"><select class="mini-role" data-user-role="${user.userId}" aria-label="תפקיד חדש"><option value="Player" ${user.role === 'Player' ? 'selected' : ''}>Player</option><option value="Manager" ${user.role === 'Manager' ? 'selected' : ''}>Manager</option><option value="Admin" ${user.role === 'Admin' ? 'selected' : ''}>Admin</option></select><button class="mini-button" data-save-role="${user.userId}">עדכן</button><button class="mini-button" data-toggle-block="${user.userId}" data-blocked="${user.isBlocked}">${user.isBlocked ? 'שחרר' : 'חסום'}</button><button class="mini-button danger" data-delete-user="${user.userId}">מחק</button></div>` : copy ? `<button class="mini-button" data-copy-user="${esc(user.username)}">העתק שם</button>` : ''}</td></tr>`).join('')}</tbody></table></div>`;
  }

  // מביאה את החשבונות מהשרת. לאדמין בלבד.
  async function loadAdminUsers() {
    try {
      const result = await api('/api/admin/users');
      if (!result.succeeded) { $('#admin-section-body').innerHTML = `<p class="muted">${esc(result.message)}</p>`; return; }
      state.adminUsers = result.users || []; renderUsers();
    } catch (error) { setMessage('#dashboard-message', error.message, true); }
  }

  // בדיקת תקינות (validation): מדליקה את כפתור הכניסה רק כשהשדות מלאים.
  function validateLogin() {
    $('#login-submit').disabled = !($('#login-username').value.trim().length >= 3 && $('#login-password').value.length >= 8);
  }

  // בדיקת תקינות (validation) של טופס ההרשמה, תוך כדי הקלדה. מציגה הערות.
  function validateRegistration() {
    const username = $('#register-username').value.trim(); const password = $('#register-password').value; const confirm = $('#register-confirm').value;
    const usernameValid = /^[A-Za-z0-9_]{3,30}$/.test(username);
    const passwordValid = password.length >= 8 && password.length <= 128;
    const confirmValid = confirm.length > 0 && confirm === password;
    $('#register-user-hint').classList.toggle('error', username.length > 0 && !usernameValid);
    $('#register-password-hint').classList.toggle('error', password.length > 0 && !passwordValid);
    $('#register-confirm-hint').textContent = confirm.length && !confirmValid ? 'הסיסמאות אינן תואמות.' : '';
    $('#register-confirm-hint').classList.toggle('error', confirm.length > 0 && !confirmValid);
    $('#register-submit').disabled = !(usernameValid && passwordValid && confirmValid);
  }

  // מאזין אחד לכל הלחיצות בדף. בודקים על מה לחצו ומפעילים את הפעולה המתאימה.
  document.addEventListener('click', async (event) => {
    // כפתור ניווט: עובר למסך שכתוב ב־data-view.
    const viewButton = event.target.closest('[data-view]');
    if (viewButton) { showView(viewButton.dataset.view); return; }
    if (event.target.closest('#login-open')) { showView('login'); return; }
    if (event.target.closest('#register-open,#hero-register,#switch-register')) { showView('register'); return; }
    if (event.target.closest('#switch-login')) { showView('login'); return; }
    // כפתור העין: מציג או מסתיר את הסיסמה.
    const eye = event.target.closest('[data-toggle-password]');
    if (eye) { const input = $(`#${eye.dataset.togglePassword}`); input.type = input.type === 'password' ? 'text' : 'password'; return; }
    if (event.target.closest('#player-search-button')) { loadPlayers(); return; }
    // כרטיס קבוצה: פותח את הסגל.
    const teamCard = event.target.closest('[data-team]');
    if (teamCard) { try { await loadRoster(teamCard.dataset.team); } catch (error) { setMessage('#teams-message', error.message, true); } return; }
    // „הוסף למועדפים”. אורח עובר למסך הכניסה.
    const favorite = event.target.closest('[data-favorite]');
    if (favorite) {
      if (!state.user) return showView('login');
      const result = await api(`/api/favorites/${favorite.dataset.favorite}`, { method: 'POST', body: '{}' });
      setMessage('#players-message', result.message, !result.succeeded); if (result.succeeded) favorite.textContent = '✓ נוסף'; return;
    }
    // הסרה מהמועדפים.
    const removeFavorite = event.target.closest('[data-remove-favorite]');
    if (removeFavorite) { const result = await api(`/api/favorites/${removeFavorite.dataset.removeFavorite}`, { method: 'DELETE' }); setMessage('#dashboard-message', result.message, !result.succeeded); await loadFavorites(); return; }
    // כרטיס באזור האדמין.
    const adminTab = event.target.closest('[data-admin-section]');
    if (adminTab) { state.adminSection = adminTab.dataset.adminSection; document.querySelectorAll('.admin-card').forEach((card) => card.classList.toggle('selected', card === adminTab)); renderUsers(); return; }
    if (event.target.closest('#admin-refresh')) { await loadAdminUsers(); return; }
    // חסימת חשבון או ביטול חסימה.
    const block = event.target.closest('[data-toggle-block]');
    if (block) { const result = await api(`/api/admin/users/${block.dataset.toggleBlock}/block`, { method: 'POST', body: JSON.stringify({ isBlocked: block.dataset.blocked !== 'true' }) }); setMessage('#admin-message', result.message, !result.succeeded); await loadAdminUsers(); return; }
    // שמירת תפקיד חדש.
    const saveRole = event.target.closest('[data-save-role]');
    if (saveRole) { const role = document.querySelector(`[data-user-role="${saveRole.dataset.saveRole}"]`).value; const result = await api(`/api/admin/users/${saveRole.dataset.saveRole}/role`, { method: 'POST', body: JSON.stringify({ role }) }); setMessage('#admin-message', result.message, !result.succeeded); await loadAdminUsers(); return; }
    // מחיקת חשבון. קודם שואלים אם בטוחים.
    const deleteUser = event.target.closest('[data-delete-user]');
    if (deleteUser) { const user = state.adminUsers.find((item) => item.userId === Number(deleteUser.dataset.deleteUser)); if (!confirm(`למחוק את החשבון ${user?.username || ''}?`)) return; const result = await api(`/api/admin/users/${deleteUser.dataset.deleteUser}`, { method: 'DELETE' }); setMessage('#admin-message', result.message, !result.succeeded); await loadAdminUsers(); return; }
    // המאמן מוחק שחקן. קודם שואלים אם בטוחים.
    const deletePlayer = event.target.closest('[data-delete-player]');
    if (deletePlayer) { if (!confirm('למחוק את רשומת השחקן?')) return; const result = await api(`/api/manager/players/${deletePlayer.dataset.deletePlayer}`, { method: 'DELETE' }); setMessage('#manager-message', result.message, !result.succeeded); await loadManagerTools(); return; }
    // העתקת שם משתמש.
    const copyUser = event.target.closest('[data-copy-user]');
    if (copyUser) { await navigator.clipboard?.writeText(copyUser.dataset.copyUser); copyUser.textContent = 'הועתק'; return; }
    // המאמן מוסיף שחקן לסגל.
    if (event.target.closest('#manager-assign')) {
      const team = $('#manager-team-select').value, player = $('#manager-player-select').value;
      if (!team || !player) return setMessage('#manager-message', 'בחר קבוצה ושחקן.', true);
      const result = await api(`/api/manager/teams/${team}/players/${player}`, { method: 'POST', body: '{}' }); setMessage('#manager-message', result.message, !result.succeeded); return;
    }
    // התנתקות וחזרה לבית.
    if (event.target.closest('#logout')) {
      await api('/api/auth/logout', { method: 'POST', body: '{}' }); state.user = null; updateAccountBar(); showView('home');
    }
  });

  // מאזין לאירוע (event listener): כל הקלדה בטפסים מפעילה בדיקה.
  $('#login-username').addEventListener('input', validateLogin); $('#login-password').addEventListener('input', validateLogin);
  $('#register-username').addEventListener('input', validateRegistration); $('#register-password').addEventListener('input', validateRegistration); $('#register-confirm').addEventListener('input', validateRegistration);
  // בודקת את הטפסים של האדמין ושל המאמן ומדליקה את הכפתורים שלהם.
  function validateManagementForms() {
    const admin = $('#admin-create-form');
    const username = $('#admin-new-username').value.trim();
    const password = $('#admin-new-password').value;
    admin.querySelector('[type=submit]').disabled = !/^[a-zA-Z0-9_]{3,30}$/.test(username) ||
      password.length < 8 || password.length > 128;
    const manager = $('#manager-player-form');
    manager.querySelector('[type=submit]').disabled = !manager.checkValidity() ||
      !['#manager-first', '#manager-last', '#manager-age', '#manager-rating'].every(selector => $(selector).value.trim());
  }

  $('#admin-create-form').addEventListener('input', validateManagementForms);
  $('#manager-player-form').addEventListener('input', validateManagementForms);
  validateManagementForms();
  // מאזין לאירוע (event listener): Enter בתיבת החיפוש מחפש, וגם בחירת עמדה.
  $('#player-search').addEventListener('keydown', (event) => { if (event.key === 'Enter') loadPlayers(); });
  $('#position-filter').addEventListener('change', loadPlayers);

  // מאזין לאירוע (event listener): שליחת טופס הכניסה (submit). השרת שומר את האסימון (token) בעוגייה, והדף עובר לאזור האישי.
  $('#login-form').addEventListener('submit', async (event) => {
    event.preventDefault(); $('#login-submit').disabled = true;
    try {
      const result = await api('/api/auth/login', { method: 'POST', body: JSON.stringify({ username: $('#login-username').value.trim(), password: $('#login-password').value }) });
      if (!result.succeeded) { setMessage('#login-message', result.message, true); return; }
      state.user = { username: result.username, role: result.role }; updateAccountBar(); showView('dashboard');
    } catch (error) { setMessage('#login-message', error.message, true); }
    finally { validateLogin(); }
  });

  // מאזין לאירוע (event listener): שליחת טופס ההרשמה. אחרי הצלחה עוברים למסך הכניסה.
  $('#register-form').addEventListener('submit', async (event) => {
    event.preventDefault(); $('#register-submit').disabled = true;
    try {
      const result = await api('/api/auth/register', { method: 'POST', body: JSON.stringify({ username: $('#register-username').value.trim(), password: $('#register-password').value }) });
      setMessage('#register-message', result.message, !result.succeeded);
      if (result.succeeded) { $('#login-username').value = $('#register-username').value.trim(); $('#login-password').value = ''; showView('login'); setMessage('#login-message', 'החשבון נוצר. אפשר להתחבר כעת.'); validateLogin(); }
    } catch (error) { setMessage('#register-message', error.message, true); }
    finally { validateRegistration(); }
  });

  // מאזין לאירוע (event listener): האדמין יוצר חשבון.
  $('#admin-create-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    try {
      const result = await api('/api/admin/users', { method: 'POST', body: JSON.stringify({ username: $('#admin-new-username').value.trim(), password: $('#admin-new-password').value, role: $('#admin-new-role').value }) });
      setMessage('#admin-message', result.message, !result.succeeded); if (result.succeeded) { event.target.reset(); await loadAdminUsers(); }
    } catch (error) { setMessage('#admin-message', error.message, true); }
    finally { validateManagementForms(); }
  });

  // מאזין לאירוע (event listener): המאמן מוסיף שחקן.
  $('#manager-player-form').addEventListener('submit', async (event) => {
    event.preventDefault();
    try {
      const result = await api('/api/manager/players', { method: 'POST', body: JSON.stringify({ playerId: 0, firstName: $('#manager-first').value.trim(), lastName: $('#manager-last').value.trim(), age: Number($('#manager-age').value), position: $('#manager-position').value, rating: Number($('#manager-rating').value), speed: 70, shooting: 65, passing: 70, defense: 65 }) });
      setMessage('#manager-message', result.message, !result.succeeded); if (result.succeeded) { event.target.reset(); await loadManagerTools(); }
    } catch (error) { setMessage('#manager-message', error.message, true); }
    finally { validateManagementForms(); }
  });

  // מה שקורה כשהדף נפתח: בודקים שהשרת פועל ומי מחובר.
  async function initialize() {
    try {
      const status = await api('/api/status'); $('#service-status').innerHTML = `<i class="live-dot"></i> ${status.databaseReady ? 'WCF ו־Access מחוברים' : 'המסד אינו זמין'}`;
      if (!status.databaseReady) $('#service-status').classList.add('offline');
    } catch { $('#service-status').textContent = 'השירות אינו זמין'; $('#service-status').classList.add('offline'); }
    try {
      const session = await api('/api/session');
      if (session.succeeded) { state.user = { username: session.username, role: session.role }; updateAccountBar(); }
    } catch { /* אורח ללא חשבון פעיל */ }
  }
  initialize();
})();

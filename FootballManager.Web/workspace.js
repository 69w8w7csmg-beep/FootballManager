/* מסכי סביבת הכדורגל. בדפדפן המתאם מפעיל את החוזה; במארחי WPF/MAUI הגשר שולח SOAP. */
(() => {
  'use strict';
  const $ = id => document.getElementById(id);
  const state = { catalog:null, session:null, teams:[], players:[], planPlayers:[], matches:[], match:null, team:0, league:0, season:0, revision:0, view:new URLSearchParams(location.search).get('view')||'home' };
  const waiting = new Map(); let nextId = 0;
  // הגשר אינו מקבל אסימון מהעמוד. המארח מחזיק אותו ומשייך אותו לקריאה.
  window.fmBridgeReceive = value => {
    const reply = typeof value === 'string' ? JSON.parse(value) : value;
    const pending = waiting.get(reply.id); if (!pending) return;
    clearTimeout(pending.timer); waiting.delete(reply.id); pending.resolve(reply.response);
  };
  if (window.chrome?.webview) window.chrome.webview.addEventListener('message', e => window.fmBridgeReceive(e.data));
  async function call(action, payload={}) {
    let response;
    if (window.chrome?.webview || window.fmMaui) {
      response = await new Promise((resolve,reject) => {
        const id = ++nextId;
        const timer=setTimeout(()=>{waiting.delete(id);reject(new Error('השרת לא ענה בזמן. נסה שוב.'));},130000);
        waiting.set(id,{resolve,timer});
        const message={id,action,payloadJson:JSON.stringify(payload)};
        if(window.chrome?.webview) window.chrome.webview.postMessage(message);
        else location.href='fmbridge://request?data='+encodeURIComponent(JSON.stringify(message));
      });
    } else {
      const result=await fetch('/api/workspace',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({action,payloadJson:JSON.stringify(payload)})});
      response=await result.json();
    }
    if(response.status>=400) throw new Error(`${response.status} · ${response.message}`);
    return JSON.parse(response.dataJson||'{}');
  }
  function status(message,error=false){$('status').textContent=message;$('status').className=error?'error':'';}
  async function run(button,work){if(button?.disabled)return; if(button)button.disabled=true; status('טוען…');try{await work();status('');}catch(e){status(e.message,true);}finally{if(button)button.disabled=false;}}
  function node(tag,text,className){const n=document.createElement(tag);if(text!=null)n.textContent=text;if(className)n.className=className;return n;}
  function image(url,alt=''){const img=node('img');img.alt=alt;if(/^https:\/\/(media\.api-sports\.io|media\.api-football\.com)\//.test(url||'')){img.src=url;img.referrerPolicy='no-referrer';}img.addEventListener('error',()=>{img.hidden=true;});return img;}
  function button(text,fn,primary=false){const b=node('button',text,primary?'primary':'');b.type='button';b.addEventListener('click',()=>run(b,fn));return b;}
  function options(id,rows,getValue,getLabel,empty){const select=$(id);select.replaceChildren();if(empty!=null)select.add(new Option(empty,''));for(const row of rows)select.add(new Option(getLabel(row),String(getValue(row))));select.disabled=rows.length===0;}
  function preferences(){try{const p=JSON.parse(localStorage.getItem('fm.football.preferences.v1')||'{}');return {leagues:Array.isArray(p.leagues)?p.leagues:[],teams:Array.isArray(p.teams)?p.teams:[]};}catch{return {leagues:[],teams:[]};}}
  let prefs=preferences();
  function savePrefs(){try{localStorage.setItem('fm.football.preferences.v1',JSON.stringify(prefs));}catch{}home();}
  function selected(){return {league:Number($('league').value),season:Number($('season').value),team:Number($('team').value),player:Number($('player').value)};}
  function sameSelection(s){const now=selected();return ['league','season','team','player'].every(key=>s[key]===now[key]);}
  function show(view){state.view=view;for(const section of document.querySelectorAll('.view'))section.hidden=section.id!==(view==='home'?'home':view+'-view');for(const b of $('navigation').children)b.classList.toggle('active',b.dataset.view===view);$('browser').hidden=false;}
  function navigation(){const entries=[['home','הבית שלי'],['players','שחקנים'],['matches','משחקים ותוצאות'],['scout','סקאוט AI'],['planner','חדר המאמן'],['profile','הפרופיל שלי']];$('navigation').replaceChildren(...entries.map(([id,title])=>{const b=button(title,async()=>{show(id);if(id==='home')home();});b.dataset.view=id;return b;}));show(state.view);}
  function home(){
    const profile=state.session?.profile;
    $('greeting').textContent=state.session?`שלום, ${profile?.displayName||state.session.username}`:'ברוך הבא ל־FootballManager';
    $('welcome').textContent=profile?`${profile.teamName} · ${state.session.role==='Manager'?'מאמן':'שחקן'} · עונת ${profile.season}`:'בחר ליגות וקבוצות אהובות — הן יישארו כאן גם בביקור הבא במכשיר הזה.';
    $('account-state').textContent=state.session?`${state.session.username} · ${state.session.role==='Manager'?'מאמן':state.session.role==='Admin'?'אדמין':'שחקן'}`:'מצב אורח';
    $('club-logo').hidden=!profile?.teamLogo;if(profile?.teamLogo)$('club-logo').src=profile.teamLogo;
    const cards=[];
    for(const league of prefs.leagues){const c=node('div',null,'card');c.append(node('span','ליגה אהובה','badge'),node('h3',league.name),button('פתח ליגה',async()=>{$('league').value=league.id;await loadTeams();show('players');}),button('הסר',async()=>{prefs.leagues=prefs.leagues.filter(x=>x.id!==league.id);savePrefs();}));cards.push(c);}
    for(const team of prefs.teams){const c=node('div',null,'card');c.append(image(team.logo,team.name),node('h3',team.name),button('פתח קבוצה',async()=>{$('league').value=team.league;$('season').value=team.season;await loadTeams();$('team').value=team.id;await loadSquad();show('players');}),button('הסר',async()=>{prefs.teams=prefs.teams.filter(x=>x.id!==team.id);savePrefs();}));cards.push(c);}
    $('favorites').replaceChildren(...(cards.length?cards:[node('p','עוד אין קבוצות אהובות. בחר ליגה וקבוצה למעלה ולחץ על הלב.','muted')]));
    if(profile){$('display-name').value=profile.displayName;}
  }
  async function refreshSession(){try{state.session=await call('session');}catch(e){if(!e.message.startsWith('401'))throw e;state.session=null;}home();}
  function clearFixture(){state.match=null;$('match-detail').hidden=true;$('lineups').replaceChildren();$('performance').replaceChildren();$('events').replaceChildren();$('preparation').textContent='';}
  async function loadTeams(){
    const selection=selected(),revision=++state.revision;state.league=selection.league;state.season=selection.season;state.teams=[];state.players=[];state.matches=[];clearFixture();
    $('team').replaceChildren();$('squad').replaceChildren();$('player').replaceChildren();$('profile-player').replaceChildren();$('matches').replaceChildren();$('plan-starters').replaceChildren();$('plan-bench').replaceChildren();$('plan-pitch').replaceChildren();$('analysis').textContent='';$('player-facts').replaceChildren();
    const rows=await call('teams',selection);if(revision!==state.revision)return;
    state.teams=rows;options('team',rows,r=>r.team.id,r=>r.team.name,'בחר קבוצה');
    const own=state.session?.profile;if(own?.league===selection.league&&rows.some(r=>r.team.id===own.team))$('team').value=own.team;
    else if(prefs.teams.some(t=>t.league===selection.league)){$('team').value=prefs.teams.find(t=>t.league===selection.league).id;}
    updateClub();
    if(!rows.length)status('הספק לא החזיר קבוצות לליגה ולעונה האלה.');
  }
  function updateClub(){const t=state.teams.find(t=>t.team.id===Number($('team').value));$('register-club').textContent=t?`הקבוצה שנבחרה: ${t.team.name} · עונת ${$('season').value}`:'בחר למעלה ליגה וקבוצה לפני ההרשמה.';}
  async function loadSquad(){const selection=selected(),revision=state.revision;if(!selection.team)throw new Error('בחר קבוצה.');const data=await call('seasonSquad',selection);if(revision!==state.revision||selection.team!==Number($('team').value))return;
    state.players=(data.players||[]).map(row=>({...row.player,position:row.statistics?.[0]?.games?.position,number:row.statistics?.[0]?.games?.number}));state.team=selection.team;
    options('player',state.players,p=>p.id,p=>`${p.number??'—'} · ${p.name} · ${p.position||''}`);
    options('profile-player',state.players,p=>p.id,p=>p.name,'ללא שיוך לכדורגלן');
    if(state.session?.profile?.player)$('profile-player').value=state.session.profile.player;
    $('squad-label').textContent='שחקני עונת '+selection.season+' לפי הספק'+(data.truncated?' · הרשימה מוגבלת':'' );
    $('squad').replaceChildren(...state.players.map(p=>{const c=node('div',null,'card');c.append(image(p.photo,p.name),node('h3',p.name),node('span',`#${p.number??'—'} · ${p.position||'עמדה לא פורסמה'}`,'badge'),node('p',p.age?`גיל ${p.age}`:'גיל לא פורסם'),button('נתונים וניתוח',async()=>{$('player').value=p.id;show('scout');await stats();}));return c;}));
    if(!state.players.length)$('squad').append(node('p','לא פורסם סגל.','muted'));
  }
  function requireLoaded(){if(state.league!==Number($('league').value)||state.season!==Number($('season').value))throw new Error('הליגה או העונה השתנו. טען קבוצות מחדש.');}
  function requirePlayer(){requireLoaded();if(state.team!==Number($('team').value)||!Number($('player').value))throw new Error('בחר קבוצה וטען את השחקנים שלה.');}
  function val(value){return value==null?'לא פורסם':String(value);}
  function statsCards(rows){return rows.map(([label,value])=>{const n=node('div',null,'stat');n.append(node('span',label),node('strong',val(value)));return n;});}
  async function stats(){requirePlayer();const selection=selected();const data=await call('season',selection);if(!sameSelection(selection))return;const stats=data[0]?.statistics?.find(s=>s.team?.id===Number($('team').value))||data[0]?.statistics?.[0];$('player-facts').replaceChildren(...statsCards(stats?[
    ['הופעות',stats.games?.appearences],['דקות',stats.games?.minutes],['דירוג ספק',stats.games?.rating],['שערים',stats.goals?.total],['בישולים',stats.goals?.assists],['הצלות',stats.goals?.saves],['מסירות',stats.passes?.total],['תיקולים',stats.tackles?.total]
  ]:[['נתוני עונה',null]]));}
  function renderMatches(){const team=Number($('team').value);const rows=state.matches.filter(f=>!$('only-team').checked||!team||f.teams.home.id===team||f.teams.away.id===team);
    $('matches').replaceChildren(...rows.map(f=>{const c=node('div',null,'card'),h=node('div',null,'team-head');h.append(image(f.teams.home.logo),node('strong',f.teams.home.name));const a=node('div',null,'team-head');a.append(image(f.teams.away.logo),node('strong',f.teams.away.name));c.append(h,node('p',`${val(f.goals.home)} : ${val(f.goals.away)}`,'score'),a,node('p',`${new Date(f.fixture.date).toLocaleString('he-IL')} · ${f.fixture.status.short}`,'muted'),button('הרכבים, דירוגים ואירועים',async()=>{state.match=f;clearDetail();$('match-detail').hidden=false;scoreboard(f);$('match-detail').scrollIntoView({behavior:'smooth',block:'start'});}));return c;}));
    if(!rows.length)$('matches').append(node('p','אין משחקים לבחירה הזו. אפשר לבטל את סינון הקבוצה או לבחור עונה אחרת.','muted'));
  }
  function clearDetail(){$('lineups').replaceChildren();$('performance').replaceChildren();$('events').replaceChildren();$('preparation').textContent='';}
  function scoreboard(f){const parts=[];for(const side of ['home','away']){const t=f.teams[side],n=node('div');n.append(image(t.logo,t.name),node('h3',t.name));parts.push(n);}parts.splice(1,0,node('strong',`${val(f.goals.home)} : ${val(f.goals.away)}`,'score'));$('scoreboard').replaceChildren(...parts);}
  function matchPayload(){if(!state.match)throw new Error('בחר משחק במסך משחקים ותוצאות.');return {match:state.match.fixture.id};}
  function pitch(players,formation,container){container.replaceChildren();const grouped=new Map();
    const rows=(formation||'4-3-3').split('-').map(Number);rows.unshift(1);let cursor=0;
    for(let row=0;row<rows.length;row++)for(let col=0;col<rows[row];col++){const p=players[cursor++];if(!p)continue;let gr=row+1,gc=col+1,count=rows[row];
      if(/^\d+:\d+$/.test(p.grid||'')){[gr,gc]=p.grid.split(':').map(Number);count=players.filter(x=>x.grid?.startsWith(gr+':')).length||count;}
      const n=node('div',null,'pitch-player');n.style.width=`${Math.min(28,90/(count+0.3))}%`;n.style.left=`${gc/(count+1)*100}%`;n.style.top=`${90-(gr-1)*(76/(rows.length-1))}%`;n.append(node('span',val(p.number),'shirt'),node('span',p.name));container.append(n);
    }
  }
  async function lineups(){const request=matchPayload();const rows=await call('lineups',request);if(state.match?.fixture.id!==request.match)return;$('lineups').replaceChildren();
    for(const side of ['home','away']){const team=state.match.teams[side],data=rows.find(r=>r.team.id===team.id),section=node('section'),heading=node('div',null,'lineup-heading');heading.append(image(team.logo),node('h3',team.name+(data?.formation?' · '+data.formation:'')));section.append(heading);
      if(!data){section.append(node('p','הספק טרם פרסם הרכב לקבוצה הזו.','muted'));}else{const field=node('div',null,'pitch');pitch((data.startXI||[]).map(r=>r.player),data.formation,field);section.append(field,node('h3','מחליפים'));const bench=node('div',null,'bench');for(const r of data.substitutes||[])bench.append(node('span',`#${r.player.number??'—'} ${r.player.name}`));section.append(bench);}
      $('lineups').append(section);
    }
  }
  async function performance(){const request=matchPayload();const rows=await call('performance',request);if(state.match?.fixture.id!==request.match)return;$('performance').replaceChildren();const own=state.session?.profile?.player;
    for(const group of rows){for(const row of [...(group.players||[])].sort((a,b)=>(b.player.id===own)-(a.player.id===own))){const s=row.statistics?.[0]||{},c=node('article',null,'card');c.append(image(row.player.photo),node('h3',row.player.name+(row.player.id===own?' · השחקן שלך':'')),node('p',group.team.name),...statsCards([['דירוג ספק',s.games?.rating],['דקות',s.games?.minutes],['שערים',s.goals?.total],['בישולים',s.goals?.assists],['הצלות',s.goals?.saves],['בעיטות למסגרת',s.shots?.on]]));$('performance').append(c);}}
    if(!rows.length)$('performance').append(node('p','לא פורסמו דירוגים ונתוני שחקנים למשחק הזה.','muted'));
  }
  async function events(){const request=matchPayload();const rows=await call('events',request);if(state.match?.fixture.id!==request.match)return;$('events').replaceChildren(...rows.map(e=>node('li',`${e.time.elapsed}${e.time.extra?'+'+e.time.extra:''}׳ · ${e.team.name} · ${e.type} · ${e.detail} · ${e.player.name||''}${e.assist?.name?' ← '+e.assist.name:''}`)));if(!rows.length)$('events').append(node('li','לא פורסמו אירועים למשחק הזה.'));}
  function profilePayload(name){requireLoaded();const p=selected();if(!p.team)throw new Error('יש לבחור קבוצה.');return {...p,player:Number($('profile-player').value)||0,displayName:name,favoriteLeagues:prefs.leagues.map(x=>x.id),favoriteTeams:prefs.teams.map(x=>x.id)};}
  function buildPlan(saved){if(!state.planPlayers.length)return;options('formation',state.catalog.formations,x=>x,x=>x);if(saved)$('formation').value=saved.formation;
    const starters=saved?.starters||[],bench=saved?.bench||[];
    const create=(container,count,values)=>{container.replaceChildren();for(let i=0;i<count;i++){const label=node('label',container.id==='plan-starters'?`עמדה ${i+1}${i===0?' · שוער':''}`:`מחליף ${i+1}`);const s=node('select');s.add(new Option('בחר שחקן',''));for(const p of state.planPlayers)s.add(new Option(`#${p.number??'—'} ${p.name}`,p.id));s.value=values[i]||'';s.addEventListener('change',paintPlan);label.append(s);container.append(label);}};
    create($('plan-starters'),11,starters);create($('plan-bench'),12,bench);paintPlan();
  }
  function planData(){const starters=[...$('plan-starters').querySelectorAll('select')].map(s=>Number(s.value));const bench=[...$('plan-bench').querySelectorAll('select')].map(s=>Number(s.value)).filter(Boolean);return {...matchPayload(),formation:$('formation').value,starters,bench};}
  function paintPlan(){const starters=[...$('plan-starters').querySelectorAll('select')].map(s=>state.planPlayers.find(p=>p.id===Number(s.value))||{name:'בחר שחקן',number:'—'});pitch(starters,$('formation').value,$('plan-pitch'));const out=[...$('plan-starters').querySelectorAll('select')],inside=[...$('plan-bench').querySelectorAll('select')];
    options('out-player',out.map((s,i)=>({i,p:state.planPlayers.find(p=>p.id===Number(s.value))})).filter(x=>x.p),x=>x.i,x=>x.p.name);
    options('in-player',inside.map((s,i)=>({i,p:state.planPlayers.find(p=>p.id===Number(s.value))})).filter(x=>x.p),x=>x.i,x=>x.p.name);
  }
  async function coach(fromPlanner=false){const request=fromPlanner?planData():matchPayload();status('אוסף נתוני משחק קודם ויריבה ומכין ניתוח. הפעולה עשויה להימשך כדקה בהתאם למכסת הספק.');const result=await call('coach.prepare',request);if(state.match?.fixture.id!==request.match)return;$('preparation').textContent=result.answer;show('matches');$('match-detail').hidden=false;$('preparation').scrollIntoView({behavior:'smooth'});}
  const wire=(id,fn)=>$(id).addEventListener('click',()=>run($(id),fn));
  wire('account-button',async()=>show('account'));wire('start-browse',async()=>{show('players');await loadTeams();});wire('load-teams',loadTeams);
  wire('load-squad',async()=>{requireLoaded();await loadSquad();show('players');});
  wire('favorite-team',async()=>{requireLoaded();const t=state.teams.find(t=>t.team.id===Number($('team').value));if(!t)throw new Error('בחר קבוצה.');if(!prefs.teams.some(x=>x.id===t.team.id))prefs.teams.push({...t.team,league:state.league,season:state.season});savePrefs();});
  wire('favorite-league',async()=>{const l=state.catalog.leagues.find(x=>x.id===Number($('league').value));if(!prefs.leagues.some(x=>x.id===l.id))prefs.leagues.push(l);savePrefs();});
  wire('season-stats',stats);wire('analyze',async()=>{requirePlayer();const selection=selected();$('analysis').textContent='';const result=await call('scout',selection);if(sameSelection(selection))$('analysis').textContent=result.answer;});
  wire('load-matches',async()=>{requireLoaded();const revision=state.revision;const rows=await call('fixtures',selected());if(revision!==state.revision)return;state.matches=rows.sort((a,b)=>Math.abs(Date.parse(a.fixture.date)-Date.now())-Math.abs(Date.parse(b.fixture.date)-Date.now()));renderMatches();});
  wire('next-match',async()=>{requireLoaded();const selection=selected();if(!selection.team)throw new Error('בחר קבוצה.');
    if(!state.matches.length)state.matches=await call('fixtures',selection);
    const next=state.matches.filter(f=>(f.teams.home.id===selection.team||f.teams.away.id===selection.team)&&Date.parse(f.fixture.date)>Date.now()&&['NS','TBD'].includes(f.fixture.status.short)).sort((a,b)=>Date.parse(a.fixture.date)-Date.parse(b.fixture.date))[0];
    if(!next)throw new Error('אין משחק עתידי נגיש לקבוצה בעונה שנבחרה. אם זו עונת עבר, בחר משחק מהתוצאות לתרגול הכנה. זמינות העונה הנוכחית תלויה במנוי הספק.');
    state.match=next;clearDetail();$('match-detail').hidden=false;scoreboard(next);$('match-detail').scrollIntoView({behavior:'smooth'});
  });
  $('only-team').addEventListener('change',renderMatches);wire('show-lineups',lineups);wire('show-events',events);wire('show-performance',performance);wire('prepare',coach);wire('coach-advice',()=>coach(true));
  wire('save-profile',async()=>{await call('profile.save',profilePayload($('display-name').value));await refreshSession();show('home');});
  wire('open-plan',async()=>{const profile=state.session?.profile;if(!profile)throw new Error('התחבר כמאמן והשלם פרופיל.');$('league').value=profile.league;$('season').value=profile.season;
    // אין איפוס משחק בזמן טעינת הסגל של הקבוצה לפרופיל.
    if(state.league!==profile.league||state.season!==profile.season)throw new Error('טען את הליגה והעונה של פרופיל המאמן ובחר משחק שלה.');
    $('team').value=profile.team;const squad=await call('squad',{team:profile.team});state.planPlayers=squad[0]?.players||[];const data=await call('plan.load',matchPayload());buildPlan(data.plan);$('plan-note').textContent=data.plan?'התוכנית השמורה נטענה.':'אין תוכנית שמורה. בחר 11 פותחים ומחליפים מהסגל הנוכחי. בתכנון למשחק עבר ייתכנו שינויים בסגל.';show('planner');});
  wire('save-plan',async()=>{const p=planData();if(p.starters.length!==11||p.starters.some(x=>!x)||new Set([...p.starters,...p.bench]).size!==p.starters.length+p.bench.length)throw new Error('בחר 11 פותחים וללא שחקנים כפולים.');await call('plan.save',p);$('plan-note').textContent='התוכנית נשמרה בשרת בחשבון שלך.';});
  wire('swap',async()=>{const out=$('plan-starters').querySelectorAll('select')[Number($('out-player').value)],inside=$('plan-bench').querySelectorAll('select')[Number($('in-player').value)];if(!out?.value||!inside?.value)throw new Error('בחר שחקן יוצא ושחקן מהספסל.');const old=out.value;out.value=inside.value;inside.value=old;paintPlan();$('plan-note').textContent='החילוף בוצע בטופס. לחץ שמור כדי לשמור אותו בשרת.';});
  $('formation').addEventListener('change',paintPlan);
  $('player').addEventListener('change',()=>{$('analysis').textContent='';$('player-facts').replaceChildren();});
  $('league').addEventListener('change',()=>{state.revision++;state.players=[];$('team').replaceChildren();$('squad').replaceChildren();$('player').replaceChildren();$('profile-player').replaceChildren();state.matches=[];$('matches').replaceChildren();clearFixture();updateClub();status('טען קבוצות לליגה שנבחרה.');});
  $('season').addEventListener('change',()=>{state.revision++;clearFixture();status('העונה השתנתה. טען קבוצות מחדש.');});
  $('team').addEventListener('change',()=>{state.players=[];$('squad').replaceChildren();$('player').replaceChildren();$('profile-player').replaceChildren();$('analysis').textContent='';$('player-facts').replaceChildren();updateClub();renderMatches();});
  $('login-form').addEventListener('submit',e=>{e.preventDefault();run(e.submitter,async()=>{await call('login',{username:$('login-user').value.trim(),password:$('login-password').value});$('login-password').value='';await refreshSession();show(state.session.profile?'home':'profile');});});
  $('register-form').addEventListener('submit',e=>{e.preventDefault();run(e.submitter,async()=>{if($('register-password').value!==$('register-confirm').value)throw new Error('הסיסמאות אינן תואמות.');const payload={...profilePayload($('register-name').value),player:0,username:$('register-user').value.trim(),password:$('register-password').value,role:$('register-role').value};await call('register',payload);$('register-password').value=$('register-confirm').value='';await refreshSession();show('home');});});
  wire('logout',async()=>{await call('logout');state.session=null;home();show('home');});
  run(null,async()=>{state.catalog=await call('catalog');options('league',state.catalog.leagues,x=>x.id,x=>x.name);options('formation',state.catalog.formations,x=>x,x=>x);$('season').value=state.catalog.season;
    if(prefs.leagues.length)$('league').value=prefs.leagues[0].id;await refreshSession();
    if(state.session?.profile){$('league').value=state.session.profile.league;$('season').value=state.session.profile.season;}
    navigation();home();
    // בחירה נשמרת; לא מבצעים עשרות קריאות ספק רק בשל פתיחת מסך.
    if(!state.catalog.configured)throw new Error('השרת אינו מחובר לספק הכדורגל. יש להגדיר מפתח API-FOOTBALL. נתוני הדגמה אינם מוצגים במקום נתוני אמת.');
  });
})();

const TOKEN='__TOKEN__';let S=null,tab=(()=>{const h=location.hash.slice(1);if(['home','report','overlay','settings','help'].includes(h))return h;try{return localStorage.getItem('cc-gui-tab')||'home'}catch(e){return 'home'}})(),estimate=null,stopped=false,copied=false;
const $=s=>document.querySelector(s);
// In the counter's own window (?w=1): the title bar of the page, its buttons sent to the window.
const host=window.chrome&&window.chrome.webview;let maximized=false;
if(host&&new URLSearchParams(location.search).get('w')==='1')document.body.classList.add('windowed');
const scroller=()=>document.body.classList.contains('windowed')?document.getElementById('scroll'):document.scrollingElement;
function winBtn(a){if(host)host.postMessage({win:a})}
function winTitles(){if(!S)return;const T=S.txt;$('#wmin').title=T.wMin;$('#wmin').setAttribute('aria-label',T.wMin);const m=maximized?T.wRestore:T.wMax;$('#wmax').title=m;$('#wmax').setAttribute('aria-label',m);$('#wclose').title=T.wClose;$('#wclose').setAttribute('aria-label',T.wClose)}
if(host)host.addEventListener('message',e=>{const d=e.data;if(d&&typeof d.maximized==='boolean'){maximized=d.maximized;$('#wmaxicon').style.display=maximized?'none':'';$('#wresicon').style.display=maximized?'':'none';winTitles()}});
const esc=s=>String(s??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const fmt=(s,...a)=>a.reduce((r,v,i)=>r.replace('{'+i+'}',v),s);
async function api(action,value){const r=await fetch('/api/action',{method:'POST',headers:{'X-Token':TOKEN,'Content-Type':'application/json'},body:JSON.stringify({action,value})});const j=await r.json();await refresh(true);return j.result}
async function refresh(force){if(stopped)return;try{const r=await fetch('/api/state',{headers:{'X-Token':TOKEN}});S=await r.json();render(force)}catch(e){if(S){$('#app').innerHTML='<div class="card">'+esc(S.txt.offline)+'</div>';appHtml=null;$('#activityPane').classList.add('hidden')}}}
function busy(){const a=document.activeElement;return a&&a.closest&&a.closest('#view')&&/INPUT|SELECT|TEXTAREA/.test(a.tagName)}
function busyHeader(){const a=document.activeElement;return a&&a.closest&&a.closest('#hdr')&&a.tagName==='SELECT'}
function sw(id,on,act){return `<label class="switch"><input type="checkbox" id="${id}" ${on?'checked':''} onchange="api('${act}',this.checked)"><span></span></label>`}
function row(title,help,control){return `<div class="row"><div><div class="t">${title}</div>${help?`<div class="h">${help}</div>`:''}</div><div>${control}</div></div>`}
function sel(act,value,opts){return `<select onchange="api('${act}',this.value)">${opts.map(o=>`<option value="${esc(o[0])}" ${String(o[0])===String(value)?'selected':''}>${esc(o[1])}</option>`).join('')}</select>`}
function setTab(t){tab=t;try{localStorage.setItem('cc-gui-tab',t)}catch(e){}render(true)}
function render(force){
  const T=S.txt;document.documentElement.lang=S.lang;
  const head=`<header><div class="brand"><svg width="44" height="44" viewBox="0 0 56 56" aria-hidden="true"><rect x="6" y="20" width="44" height="28" rx="4" fill="#7a4a1e" stroke="#e7b440" stroke-width="3"/><path d="M6 26 Q28 4 50 26" fill="#965d27" stroke="#e7b440" stroke-width="3"/><rect x="24" y="24" width="8" height="10" rx="2" fill="#e7b440"/></svg><div><h1 class="pirate">${esc(S.appName)}</h1><div class="who">${S.profiles.length>1?`<select aria-label="${esc(T.profile)}" title="${esc(T.profile)}" onchange="api('profile',this.value)">${S.profiles.map(p=>`<option value="${esc(p.key)}" ${p.key===S.profileKey?'selected':''}>${esc(p.name)} (${esc(p.matches)})</option>`).join('')}</select>`:`<span>${esc(S.player||'')}</span>`}<span>v${esc(S.version)}</span></div></div></div><span class="pill ${S.status.kind}"><i></i>${esc(S.status.text)}</span></header>
  <nav>${['home','report','overlay','settings','help'].map(t=>`<button class="${t===tab?'on':''}" onclick="setTab('${t}')">${esc(T[t])}</button>`).join('')}</nav>`;
  if(!force&&busyHeader())return;
  if(!force&&busy()){$('#hdr').innerHTML=head;appHtml=null;return}
  // A click in progress (button pressed, not released yet): rebuilding now would replace its button and the click
  // would be lost. The next refresh, 2 s later, catches up.
  if(!force&&pressedAt&&Date.now()-pressedAt<3000)return;
  let v='';
  if(tab==='home')v=home(T);else if(tab==='overlay')v=overlay(T);else if(tab==='settings')v=settings(T);else if(tab==='help')v=help(T);
  // Rebuilt only when something changed: the buttons stay the same elements between two refreshes.
  const app=`<div id="hdr">${head}</div>${notices(T)}<div id="view">${v}</div>`;
  if(force||app!==appHtml){$('#app').innerHTML=app;appHtml=app}
  // In the counter's own window the close button asks and stops it: no "quit" button needed.
  const foot=S.settings.windowed?`<footer><span>${esc(T.footerWindow)}</span></footer>`:`<footer><span>${esc(T.footer)}</span><button class="b danger" onclick="quit()">${esc(T.quit)}</button></footer>`;
  if(force||foot!==footHtml){$('#foot').innerHTML=foot;footHtml=foot}
  showActivity(T);showReport();winTitles();
}
// pressedAt: when the mouse button went down (0 once released). Forgotten after 3 s in case the release was
// missed (outside the window), so the page never stops refreshing.
let appHtml=null,footHtml=null,pressedAt=0;
document.addEventListener('pointerdown',()=>{pressedAt=Date.now()},true);
['pointerup','pointercancel'].forEach(t=>document.addEventListener(t,()=>{pressedAt=0},true));
let activityHtml=null;
function showActivity(T){
  const pane=$('#activityPane');
  pane.classList.toggle('hidden',tab!=='home');
  if(tab!=='home')return;
  pane.querySelector('h2').textContent=T.activity;
  // Keep the scrolling element mounted while new log entries arrive.
  const log=pane.querySelector('.log');
  const html=S.activity.length?S.activity.map(l=>l.map(s=>`<span class="${s.c}">${esc(s.t)}</span>`).join('')).join('\n'):esc(T.noActivity);
  if(activityHtml===html)return;
  const top=log.scrollTop;
  log.innerHTML=html;
  log.scrollTop=top;
  activityHtml=html;
}
// The report, in the window: loaded once, then again only when the counter rewrote it (new match, setting...).
let repStamp=null,repObs=null;
// Height of the report's content (not of its frame: it shrinks again when a list is folded).
function fitReport(){const f=$('#rep');try{const m=f.contentDocument.querySelector('main');f.style.height=Math.ceil(m.getBoundingClientRect().height)+'px'}catch(e){}}
function showReport(){
  const pane=$('#reportPane'),f=$('#rep');pane.classList.toggle('hidden',tab!=='report');
  if(tab!=='report'||S.reportStamp===repStamp)return;
  const y=scroller().scrollTop;repStamp=S.reportStamp;
  f.onload=()=>{fitReport();scroller().scrollTop=y;try{if(repObs)repObs.disconnect();repObs=new ResizeObserver(fitReport);repObs.observe(f.contentDocument.querySelector('main'))}catch(e){}};
  f.src='/report?t='+TOKEN+'&v='+encodeURIComponent(repStamp);
}
// Messages of content.json (a known problem, a fix to install...): above every tab.
function notices(T){return (S.notices||[]).map(n=>`<div class="card notice ${n.level==='warning'?'warning':''}" role="${n.level==='warning'?'alert':'status'}"><span class="ni" aria-hidden="true">${n.level==='warning'?'!':'i'}</span><div class="nb">${n.title?`<div class="nt">${esc(n.title)}</div>`:''}<div class="nx">${esc(n.text)}</div>${n.link?`<div class="actions"><button class="b ${n.level==='warning'?'main':''}" onclick="window.open('${esc(n.link)}','_blank')">${esc(T.moreInfo)}</button></div>`:''}</div>${n.level==='info'?`<button class="nclose" title="${esc(T.close)}" aria-label="${esc(T.close)}" onclick="api('dismissNotice','${esc(n.id)}')">×</button>`:''}</div>`).join('')}
function home(T){
  let h='';
  if(S.autoClose)h+=`<div class="card notice warning"><b>${esc(S.status.text)}</b><br>${esc(T.autoCloseText)}<div class="actions" style="margin-top:10px"><button class="b main" onclick="api('keepOpen')">${esc(T.keepOpen)}</button></div></div>`;
  if(S.firstRun){const s=S.settings;h+=`<div class="card welcome"><h2 class="pirate" style="color:#7a4a1e">${esc(T.welcome)}</h2><p style="margin-top:0">${esc(T.welcomeText)}</p>
    <div class="t" style="font-weight:600;margin-top:14px">${esc(T.welcomeQuick)}</div>
    ${row(esc(T.language),'',sel('language',s.language,s.languages))}
    ${row(esc(T.inGame),esc(T.inGameHelp),sw('wov',S.overlay.show,'showOverlay'))}
    ${s.windowed?row(esc(T.tray),esc(T.trayHelp),sw('wtr',s.minimizeToTray,'minimizeToTray')):''}
    <div class="actions" style="margin-top:12px"><button class="b main" onclick="api('dismissWelcome')">${esc(T.welcomeDone)}</button></div></div>`}
  if(S.progress)h+=`<div class="card"><b>${esc(T.analyzing)} ${S.progress.done} / ${S.progress.total}</b><div class="bar"><i style="width:${Math.round(100*S.progress.done/Math.max(1,S.progress.total))}%"></i></div></div>`;
  if(S.whatsNew&&S.whatsNew.length)h+=`<div class="card"><h2 class="pirate" style="color:#7a4a1e">${esc(fmt(T.whatsNew,S.version))}</h2><ul>${S.whatsNew.map(n=>`<li>${esc(n)}</li>`).join('')}</ul><button class="b main" onclick="api('dismissWhatsNew')">${esc(T.ok)}</button></div>`;
  if(S.update)h+=`<div class="card"><h2 class="pirate">${esc(fmt(T.newVersion,S.update.version))}</h2><ul>${S.update.notes.map(n=>`<li>${esc(n)}</li>`).join('')}</ul><button class="b main" onclick="api('installUpdate')">${esc(T.install)}</button></div>`;
  h+=`<section class="tiles"><div class="tile hero"><button type="button" class="editbtn" onclick="openManual()" title="${esc(T.editChests)}" aria-label="${esc(T.editChests)}">__PENCIL__</button><div class="l">${esc(T.total)}</div><div class="v num">${esc(S.total)}</div><div class="l">${esc(T.totalSub)}${S.manual?'<br>'+esc(fmt(T.byHand,S.manualText.replace('+',''))):''}</div></div>
    <div class="tile"><div class="v num">${esc(S.session)}</div><div class="l">${esc(T.session)} · ${esc(S.sessionMatches)} ${esc(T.matches)}</div></div>
    <div class="tile"><div class="v num">${esc(S.last?S.last.chests:'—')}</div><div class="l">${esc(T.last)}${S.last?'<br>'+esc(S.last.when)+' · '+esc(S.last.mode):''}</div></div>
    ${S.squad?`<div class="tile"><div class="v num">${esc(S.squad.total)}</div><div class="l">${esc(T.squad)}<span class="badge" title="${esc(T.inaccurateWhy)}">${esc(T.inaccurate)}</span><br>${esc(fmt(T.squadSub,S.squad.team))}</div></div>`:''}
    <div class="tile"><div class="v num">★ ${esc(S.treasures)}</div><div class="l">${esc(T.treasures)} · ${esc(S.matches)} ${esc(T.matches)} · ${esc(fmt(T.perMatch,S.average))}</div></div></section>`;
  h+=`<div class="actions"><button class="b main" onclick="setTab('report')">${esc(T.openReport)}</button>`;
  if(S.overlay.running)h+=`<button class="b" onclick="api('toggleOverlayVisible')">${esc(S.overlay.visible?T.hideOverlay:T.showOverlay)}</button><button class="b" onclick="api('toggleOverlayLock')">${esc(S.overlay.locked?T.unlock:T.lock)}</button>`;
  if(!S.update&&S.updatesOn)h+=`<button class="b" onclick="api('checkUpdate')">${esc(T.checkUpdate)}</button>`;
  h+='</div>';
  return h;
}
function overlay(T){
  const o=S.overlay;
  let h=`<div class="card">${row(esc(T.inGame),esc(T.inGameHelp),sw('ov',o.show,'showOverlay'))}
    ${row(esc(T.style),'',sel('overlayStyle',o.style,[['hud',T.hud],['classic',T.classic]]))}
    ${o.show?row(esc(T.size),'',sel('overlaySize',o.size,o.sizes.map(x=>[x,x+' %'])))+row(esc(T.opacity),'',sel('overlayOpacity',o.opacity,o.opacities.map(x=>[x,x+' %']))):''}
    ${row(esc(T.squadToggle)+`<span class="badge" title="${esc(T.inaccurateWhy)}">${esc(T.inaccurate)}</span>`,esc(T.squadHelp)+'<br>'+esc(T.inaccurateWhy),sw('sq',o.squad,'showSquadTotal'))}</div>
    <section><h2 class="pirate">${esc(T.obs)}</h2><div class="card"><span class="path">${esc(S.paths.overlay)}</span><p class="note" style="color:var(--cmuted)">${esc(T.obsSteps)}</p>
    <div class="actions"><button class="b main" onclick="copyObs()">${esc(copied?T.copied:T.copy)}</button><button class="b" onclick="window.open('/overlay?t='+TOKEN,'_blank')">${esc(T.preview)}</button></div></div></section>`;
  return h;
}
function settings(T){
  const s=S.settings;
  let h=`<div class="card">${row(esc(T.language),'',sel('language',s.language,s.languages))}
    ${row(esc(T.times),esc(T.timesHelp),sel('timeZone',s.timeZone,[['local',fmt(T.timesLocal,s.localZone)],['utc',T.timesUtc]]))}
    ${row(esc(T.clock),'',sel('clockFormat',s.clockFormat,[['auto',fmt(T.clockAuto,s.windowsClock==='24'?T.h24:T.h12)],['12',T.clock12],['24',T.clock24]]))}
    ${S.profiles.length>1?row(esc(T.profile),'',sel('profile',S.profileKey,S.profiles.map(p=>[p.key,p.name+' ('+p.matches+' · '+p.chests+')']))):''}
    ${s.windowed?row(esc(T.tray),esc(T.trayHelp),sw('tr',s.minimizeToTray,'minimizeToTray')):''}
    ${s.canStartWithFortnite?row(esc(T.withFortnite),esc(T.withFortniteHelp),sw('wf',s.startWithFortnite,'startWithFortnite')):''}
    ${row(esc(T.updates),'',sel('updateMode',s.updateMode,[['prompt',T.upPrompt],['auto',T.upAuto],['off',T.upOff]]))}
    ${row(esc(T.cleanup),esc(T.cleanupHelp),`<label class="switch"><input type="checkbox" id="ac" ${s.autoCleanupReplays?'checked':''} onchange="if(this.checked&&!confirm(S.txt.cleanupConfirm)){this.checked=false;return}api('autoCleanupReplays',this.checked)"><span></span></label>`)}
    ${s.autoCleanupReplays?row(esc(T.keepReplays),'',`<input type="number" id="keep" min="10" step="1" value="${s.replaysToKeep}" style="width:80px" onchange="api('replaysToKeep',parseInt(this.value,10))">`):''}
    <div class="row"><div style="flex:1"><div class="t">${esc(T.reviewCleanup)}</div><div class="h">${esc(T.reviewCleanupHelp)}</div><div class="actions" style="margin-top:6px"><button class="b" onclick="openReview()">${esc(T.reviewCleanup)}</button></div></div></div>
    <div class="row"><div style="flex:1"><div class="t">${esc(T.protectedPaths)}</div><div class="h">${esc(T.protectedHelp)}</div>${protectedHtml(T)}<div class="actions" style="margin-top:6px"><input type="text" id="prot" placeholder="${esc(T.protectedPlaceholder)}" aria-label="${esc(T.protectedPlaceholder)}" onkeydown="if(event.key==='Enter')protectPath()"><button class="b" onclick="protectPath()">${esc(T.protect)}</button></div>${protectError?`<div class="h" style="color:var(--warn)">${esc(protectError)}</div>`:''}</div></div>
    <div class="row"><div style="flex:1"><div class="t">${esc(T.demos)}</div>${s.demosExists?'':`<div class="h">${esc(T.demosMissing)}</div>`}<div class="actions" style="margin-top:6px"><input type="text" id="demos" value="${esc(s.demos)}"><button class="b" onclick="api('demosFolder',$('#demos').value)">${esc(T.save)}</button></div></div></div></div>`;
  return h;
}
// The replays the cleanup would delete now (settings): the list is computed by the counter on request, since it
// hashes every replay, and each deletion is asked by file name only: the counter checks it again before deleting.
let review=null,protectError='';
function protectedHtml(T){
  const paths=S.settings.protectedPaths||[];
  if(!paths.length)return `<p class="note" style="color:var(--cmuted)">${esc(T.protectedNone)}</p>`;
  return `<ul class="mhist">${paths.map((p,i)=>`<li><span class="path" style="margin:0">${esc(p)}</span><button type="button" class="mx" title="${esc(T.unprotect)}" aria-label="${esc(T.unprotect)}" onclick="unprotect(${i})">×</button></li>`).join('')}</ul>`;
}
async function protectPath(){const i=$('#prot');if(!i)return;const r=await api('protectReplayPath',i.value);protectError=r&&r.error?r.error:'';render(true)}
async function unprotect(i){const p=(S.settings.protectedPaths||[])[i];if(!p)return;await api('unprotectReplayPath',p);protectError='';render(true)}
function reviewHtml(T){
  if(!review)return '';
  if(review.error)return esc(review.error);
  const head=`<p class="note" style="color:var(--cmuted);margin-top:0">${esc(T.reviewWarning)}</p>${review.freed?`<p class="note" style="color:var(--warn)">${esc(review.freed)}</p>`:''}`;
  if(!review.files.length)return head+`<p>${esc(T.reviewNone)}</p>`;
  return head+`<div class="mtotal">${esc(review.total)}</div><ul class="mhist" style="max-height:340px">${review.files.map((f,i)=>`<li><b>${esc(f.size)}</b><span>${esc(f.name)}<br>${esc(f.when)}</span><button class="b danger" onclick="deleteReplay(${i})">${esc(T.deletePermanent)}</button></li>`).join('')}</ul>`;
}
function reviewDialog(T){$('#dlgT').textContent=T.reviewCleanup;$('#dlgX').setAttribute('aria-label',T.close);$('#dlgB').innerHTML=reviewHtml(T);if(!$('#dlg').open)$('#dlg').showModal()}
async function openReview(){review=null;reviewDialog(S.txt);$('#dlgB').innerHTML=`<p>${esc(S.txt.analyzing)}</p>`;review=await api('cleanupReview');reviewDialog(S.txt)}
async function deleteReplay(i){
  const f=review&&review.files[i];if(!f)return;
  if(!confirm(fmt(S.txt.deleteConfirm,f.name)))return;
  const r=await api('cleanupDelete',f.name),freed=(r&&r.freed)||0;
  review=await api('cleanupReview');
  if(review&&review.files)review.freed=freed>0?fmt(S.txt.reviewFreed,(freed/1048576).toFixed(1)+' MiB'):S.txt.reviewFailed;
  reviewDialog(S.txt);
}
// Chests added by hand (and the estimate from the Career matches): p = 's' in the settings, 'd' in the edit box.
// The box starts empty each time: the number typed is added to what was already added, and each addition can be
// undone with its cross (issue #27).
function manualForm(T,p){
  const hist=S.manualHistory||[];
  return `<p class="note" style="color:var(--cmuted);margin-top:0">${esc(T.manualHelp)}</p>
    <div class="mtotal">${esc(fmt(T.manualTotal,S.manualText))}</div>
    <div class="actions"><input type="number" id="${p}manual" step="1" placeholder="0" aria-label="${esc(T.manual)}" onkeydown="if(event.key==='Enter')addManual('${p}')"><button class="b main" onclick="addManual('${p}')">${esc(T.addBtn)}</button></div>
    ${S.manualWeek?`<label class="mweek"><input type="checkbox" id="${p}week"><b>${esc(T.thisWeek)}</b><span>${esc(fmt(T.thisWeekHelp,S.manualWeek))}</span></label>`:''}
    ${hist.length?`<ul class="mhist">${hist.map(e=>`<li><b class="num">${esc(e.chests)}</b><span>${esc([e.what,e.when].filter(Boolean).join(' · '))}</span><button type="button" class="mx" title="${esc(T.removeEntry)}" aria-label="${esc(T.removeEntry)}" onclick="removeManual('${p}','${esc(e.id)}')">×</button></li>`).join('')}</ul>`:''}
    <div class="t" style="margin-top:16px;font-weight:600">${esc(T.estimate)}</div><p class="note" style="color:var(--cmuted)">${esc(T.estimateHelp)}</p>
    <div class="actions"><input type="number" id="${p}career" min="0" placeholder="${esc(T.career)}" aria-label="${esc(T.career)}"><button class="b" onclick="doEstimate('${p}')">${esc(T.compute)}</button></div>
    <div class="estimate" id="${p}est">${estimate&&estimate.p===p?estimateHtml(T,p):''}</div>`;
}
function estimateHtml(T,p){if(estimate.error)return esc(estimate.error);return esc(estimate.text)+`<div class="actions" style="margin-top:8px"><button class="b main" onclick="addEstimate('${p}')">${esc(fmt(T.add,estimate.chestsText))}</button></div>`}
async function doEstimate(p){const r=await api('estimate',parseInt($('#'+p+'career').value||'0',10));estimate=Object.assign({p},r);const e=$('#'+p+'est');if(e)e.innerHTML=estimateHtml(S.txt,p)}
async function addManual(p){const i=$('#'+p+'manual'),w=$('#'+p+'week'),n=parseInt(i&&i.value||'0',10);if(!n){if(i)i.focus();return}await api('manualAdd',{chests:n,thisWeek:!!(w&&w.checked)});redrawManual(p)}
async function addEstimate(p){if(!estimate||estimate.error)return;await api('manualEstimate',{chests:estimate.chests,career:estimate.career});redrawManual(p)}
async function removeManual(p,id){await api('manualRemove',id);redrawManual(p)}
// After a change the box stays open, with the new total and history, ready for the next number.
function redrawManual(p){estimate=null;if(p!=='d'){render(true);return}$('#dlgB').innerHTML=manualForm(S.txt,'d');const i=$('#dmanual');if(i)i.focus()}
// The edit box of "chests in total" (home tab, and the report's pencil through a message).
function openManual(){const T=S.txt,d=$('#dlg');estimate=null;$('#dlgT').textContent=T.editChests;$('#dlgB').innerHTML=manualForm(T,'d');$('#dlgX').setAttribute('aria-label',T.close);if(!d.open)d.showModal();const i=$('#dmanual');if(i){i.focus();i.select()}}
$('#dlgX').onclick=()=>$('#dlg').close();
$('#wmin').onclick=()=>winBtn('min');$('#wmax').onclick=()=>winBtn('max');$('#wclose').onclick=()=>winBtn('close');
// A click on the dimmed backdrop closes the box, only when it starts there too: selecting the number with the mouse
// and releasing the button outside the box must not close it.
let dlgDownOut=false;
function dlgOutside(e){const r=$('#dlg').getBoundingClientRect();return e.target.id==='dlg'&&(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)}
$('#dlg').addEventListener('pointerdown',e=>{dlgDownOut=dlgOutside(e)});
$('#dlg').addEventListener('click',e=>{if(dlgDownOut&&dlgOutside(e))$('#dlg').close();dlgDownOut=false});
window.addEventListener('message',e=>{if(e.origin===location.origin&&e.data&&e.data.cc==='editChests'&&S)openManual()});
async function copyObs(){await api('copyObsPath');copied=true;render(true);setTimeout(()=>{copied=false;render(true)},2000)}
function help(T){
  return `<div class="card"><p style="margin-top:0">${esc(T.helpText)}</p><div class="actions"><button class="b" onclick="api('openDataFolder')">${esc(T.dataFolder)}</button>${S.paths.errorLog?`<button class="b" onclick="api('openErrorLog')">${esc(T.errorLog)}</button>`:''}<button class="b" onclick="api('openIssues')">${esc(T.issue)}</button><button class="b" onclick="api('openRepo')">${esc(T.project)}</button></div></div>
  ${S.canUninstall?`<section><h2 class="pirate">${esc(T.uninstall)}</h2><div class="card"><span class="path">${esc(S.paths.data)}</span>
  <div class="actions"><button class="b danger" onclick="uninstall(false)">${esc(T.uninstall)} · ${esc(T.keepData)}</button><button class="b danger" onclick="uninstall(true)">${esc(T.uninstall)} · ${esc(T.deleteData)}</button></div></div></section>`:''}`;
}
function closedView(){stopped=true;$('#app').innerHTML='<div class="card">'+esc(S.txt.closed)+'</div>';$('#foot').innerHTML='';appHtml=footHtml=null;$('#activityPane').classList.add('hidden');$('#reportPane').classList.add('hidden')}
async function uninstall(all){if(!confirm(S.txt.uninstallConfirm))return;await api('uninstall',all);closedView()}
async function quit(){if(!confirm(S.txt.quitConfirm))return;try{await api('quit')}catch(e){}closedView()}
refresh(true);setInterval(()=>refresh(false),2000);

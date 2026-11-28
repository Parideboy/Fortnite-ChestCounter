<script>(function(){
function get(k){try{return localStorage.getItem(k)}catch(e){return null}}
function put(k,v){try{localStorage.setItem(k,v)}catch(e){}}
var pagers=[];
[].forEach.call(document.querySelectorAll('.pager'),function(box){
  var t=document.getElementById(box.getAttribute('data-for'));if(!t)return;
  var step=+box.getAttribute('data-step')||10,key='chestcounter-rows-'+t.id,n=parseInt(get(key),10);if(!(n>=step))n=step;
  var more=box.querySelector('.more'),all=box.querySelector('.all'),less=box.querySelector('.less'),info=box.querySelector('.count');
  function rows(){return [].filter.call(t.querySelectorAll('tr.r'),function(r){return !r.classList.contains('fi')&&(!r.classList.contains('team')||document.body.classList.contains('showteam'))})}
  function apply(){
    [].forEach.call(t.querySelectorAll('tr.r'),function(r){r.classList.remove('pg')});
    var v=rows();v.forEach(function(r,i){if(i>=n)r.classList.add('pg')});
    var shown=Math.min(n,v.length);
    info.textContent=info.getAttribute('data-fmt').replace('{0}',shown).replace('{1}',v.length);
    more.hidden=all.hidden=shown>=v.length;less.hidden=n<=step;box.hidden=v.length<=step;
  }
  more.onclick=function(){n+=step*2;put(key,n);apply()};
  all.onclick=function(){n=1e9;put(key,n);apply()};
  less.onclick=function(){n=step;put(key,n);apply()};
  apply();pagers.push(apply);
});
if(window.self!==window.top)document.documentElement.classList.add('embed');
// Opened in the counter's window (?t=...): choices are saved by the counter itself (config, data.json).
var tok=new URLSearchParams(location.search).get('t');
// In the counter's window, the pencil of "chests in total" opens the window's edit box.
if(tok&&window.self!==window.top){document.documentElement.classList.add('incounter');var eb=document.getElementById('editchests');if(eb)eb.onclick=function(){try{window.parent.postMessage({cc:'editChests'},location.origin)}catch(e){}}}
function post(action,value){if(!tok)return;try{fetch('/api/action',{method:'POST',headers:{'X-Token':tok,'Content-Type':'application/json'},body:JSON.stringify({action:action,value:value})})}catch(e){}}
// Switches: the counter's setting, or (report opened as a file) what this browser remembers.
function toggle(id,cls,action){
  var b=document.getElementById(id),key='chestcounter-'+cls,v=document.body.getAttribute('data-'+cls)==='1';
  if(!tok){var saved=get(key);if(saved!==null)v=saved==='1'}
  function set(x){document.body.classList.toggle(cls,x);if(b)b.checked=x;pagers.forEach(function(p){p()})}
  set(v);
  if(b)b.addEventListener('change',function(){set(b.checked);put(key,b.checked?'1':'0');post(action,b.checked)});
}
toggle('showteam','showteam','showTeamInReport');
toggle('showsquad','showsquad','showSquadInReport');
// Folding sections: the title opens or closes the whole section.
[].forEach.call(document.querySelectorAll('section.fold'),function(s){
  var key='chestcounter-fold-'+s.getAttribute('data-fold'),btn=s.querySelector('.foldbtn'),open=s.getAttribute('data-open')==='1';
  var saved=get(key);if(saved!==null)open=saved==='1';
  function set(o){s.classList.toggle('closed',!o);btn.setAttribute('aria-expanded',o?'true':'false')}
  set(open);
  btn.addEventListener('click',function(){var o=s.classList.contains('closed');set(o);put(key,o?'1':'0')});
});
var ok={};try{ok=JSON.parse(get('chestcounter-obtained')||'{}')||{}}catch(e){}
function send(id,on){post('obtained',{id:id,on:on})}
var boxes=document.querySelectorAll('input[data-prize]');
function refresh(){
  var n=0;[].forEach.call(boxes,function(c){c.parentNode.classList.toggle('got',c.checked);if(c.checked)n++});
  var cc=document.getElementById('colcount');if(cc)cc.textContent=n+'/'+boxes.length;
  [].forEach.call(document.querySelectorAll('[data-items]'),function(card){
    var got=card.getAttribute('data-items').split(' ').some(function(id){var c=document.querySelector('input[data-prize="'+id+'"]');return c&&c.checked});
    card.classList.toggle('got',got);
  });
}
[].forEach.call(boxes,function(c){
  if(c.hasAttribute('data-auto'))return;if(!c.hasAttribute('data-saved'))c.checked=!!ok[c.getAttribute('data-prize')];
  c.addEventListener('change',function(){var id=c.getAttribute('data-prize');if(c.checked)ok[id]=1;else delete ok[id];put('chestcounter-obtained',JSON.stringify(ok));send(id,c.checked);refresh()});
});
refresh();
// Match filter: "Last match", 3, 5... limit the per-match figures (tiles, chart, match tables) to the N latest ones.
// The choice is remembered in this browser only; the page is rewritten every few seconds by the counter. With the
// script off (or before it runs), every chip is inactive and the page shows all matches, as it always did.
(function(){
  var box=document.getElementById('filters'),src=document.getElementById('cfdata');if(!box||!src)return;
  var D;try{D=JSON.parse(src.textContent)}catch(e){return}
  if(!D||!D.rows)return;
  var key='chestcounter-n',n=parseInt(get(key),10);if(!(n>=0))n=0;
  function fmt(v,d){try{return v.toLocaleString(D.locale,{minimumFractionDigits:d||0,maximumFractionDigits:d||0})}catch(e){return String(v)}}
  function unit(v){return D.lang==='fr'?(v>1?D.text.chests:D.text.chest):(v===1?D.text.chest:D.text.chests)}
  function set(id,v){var e=document.getElementById(id);if(e)e.textContent=v}
  // What the server wrote: put back exactly as it was when "All" is chosen again.
  var ids=['v-total','k-total','hero-sub','hero-manual','v-squad','squad-sub','v-n','v-avg','v-best','v-tre','tre-sub','tcount-matches','tcount-treasures','tcount-seen','axis-best'],orig={};
  ids.forEach(function(id){var e=document.getElementById(id);if(e)orig[id]=e.innerHTML});
  var cols=[].map.call(document.querySelectorAll('.bars .col'),function(c){
    var b=c.querySelector('.bar'),t=c.querySelector('.tip');
    return {col:c,bar:b,tip:t,h:b.style.height,cls:b.className,txt:t.textContent,bot:t.style.bottom,aria:c.getAttribute('aria-label')};
  });
  function render(){
    var all=n<=0||n>=D.rows.length,list=all?D.rows:D.rows.slice(0,n),i;
    [].forEach.call(box.querySelectorAll('.chip'),function(c){c.setAttribute('aria-pressed',+c.getAttribute('data-n')===n?'true':'false')});
    [].forEach.call(document.querySelectorAll('tr[data-i]'),function(r){r.classList.toggle('fi',!all&&+r.getAttribute('data-i')>=n)});
    pagers.forEach(function(p){p()});
    if(all){
      ids.forEach(function(id){var e=document.getElementById(id);if(e&&orig[id]!=null)e.innerHTML=orig[id]});
      cols.forEach(function(c){c.bar.style.height=c.h;c.bar.className=c.cls;c.tip.textContent=c.txt;c.tip.style.bottom=c.bot;c.col.setAttribute('aria-label',c.aria)});
      return;
    }
    var tot=0,team=0,tre=0,ttre=0,ses=0,best=0;
    list.forEach(function(x){tot+=x[0];team+=x[1];tre+=x[2];ttre+=x[3];if(x[4])ses+=x[0];if(x[0]>best)best=x[0]});
    set('k-total',D.text.hero);set('v-total',fmt(tot));set('v-n',fmt(list.length));
    set('v-avg',fmt(list.length?tot/list.length:0,1));set('v-best',fmt(best));set('v-tre',fmt(tre));
    set('hero-sub',D.text.heroSub.replace('{0}',fmt(ses)));
    var hm=document.getElementById('hero-manual');
    if(hm)hm.textContent=D.text.manualOff.replace('{0}',(D.manual>0?'+':'')+fmt(D.manual));
    set('v-squad',fmt(tot+team));set('squad-sub',D.text.squad.replace('{0}',fmt(team)));
    var sub=tre>0?D.text.every.replace('{0}',fmt(Math.round(tot/tre))):'';
    if(ttre>0)sub+=(sub?'<br>':'')+D.text.teamTreasures.replace('{0}',fmt(ttre));
    var ts=document.getElementById('tre-sub');if(ts)ts.innerHTML=sub;
    set('tcount-matches',fmt(list.length));set('tcount-treasures',fmt(tre));
    var seen=document.querySelectorAll('#t-seen tr[data-i]'),sn=0;
    [].forEach.call(seen,function(r){if(+r.getAttribute('data-i')<n)sn++});
    if(seen.length)set('tcount-seen',fmt(sn));
    var per=D.days.map(function(_,d){var s=0;for(i=0;i<list.length;i++)if(list[i][5]===d)s+=list[i][0];return s});
    var mx=Math.max.apply(null,per.concat([1])),bi=per.indexOf(Math.max.apply(null,per));
    cols.forEach(function(c,d){
      var v=per[d],h=Math.round(100*v/mx),t=D.days[d]+D.text.sep+v+' '+unit(v);
      c.bar.style.height=h+'%';c.bar.className='bar'+(v===0?' zero':v===mx?' top':'');
      c.tip.textContent=t;c.tip.style.bottom='calc('+Math.max(h,3)+'% + 6px)';c.col.setAttribute('aria-label',t);
    });
    if(per[bi]>0)set('axis-best',D.text.bestDay+D.text.sep+D.days[bi]+' · '+per[bi]+' '+unit(per[bi]));
    else set('axis-best','');
  }
  // Statistics: the counter wrote one variant of the part per choice (the others in <template data-stats-n="N">);
  // show the one of the chosen chip, and the version of all matches when that choice has no variant of its own.
  var stats=document.getElementById('stats'),statsbody=stats?stats.querySelector('.statsbody'):null,statsAll=statsbody?statsbody.innerHTML:'';
  function showStats(){
    if(!statsbody)return;
    var t=n>0&&n<D.rows.length?stats.querySelector('template[data-stats-n="'+n+'"]'):null;
    statsbody.innerHTML=t?t.innerHTML:statsAll;
  }
  [].forEach.call(box.querySelectorAll('.chip'),function(c){c.addEventListener('click',function(){n=parseInt(c.getAttribute('data-n'),10)||0;put(key,String(n));render();showStats()})});
  render();showStats();
})();
})();</script>

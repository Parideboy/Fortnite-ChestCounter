<script>(function(){
function get(k){try{return localStorage.getItem(k)}catch(e){return null}}
function put(k,v){try{localStorage.setItem(k,v)}catch(e){}}
var pagers=[];
[].forEach.call(document.querySelectorAll('.pager'),function(box){
  var t=document.getElementById(box.getAttribute('data-for'));if(!t)return;
  var step=+box.getAttribute('data-step')||10,key='chestcounter-rows-'+t.id,n=parseInt(get(key),10);if(!(n>=step))n=step;
  var more=box.querySelector('.more'),all=box.querySelector('.all'),less=box.querySelector('.less'),info=box.querySelector('.count');
  function rows(){return [].filter.call(t.querySelectorAll('tr.r'),function(r){return !r.classList.contains('team')||document.body.classList.contains('showteam')})}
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
})();</script>

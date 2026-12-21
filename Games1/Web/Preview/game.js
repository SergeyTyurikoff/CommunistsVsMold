'use strict';
const $=q=>document.querySelector(q),canvas=$('#game'),screenBox=$('#screen'),ctx=canvas.getContext('2d',{alpha:false});
const art={},held=new Set(),pending={key:null,mouse:null,rank:99},fade=document.createElement('canvas'),fx=fade.getContext('2d');
const actions={Digit1:'one',Digit2:'two',Digit3:'chapter3',Digit4:'chapter4',Digit5:'chapter5',Digit6:'chapter6',Digit7:'chapter7',Digit8:'chapter8',Digit9:'chapter9',Digit0:'chapter10',Minus:'chapter11',Equal:'chapter12',Backspace:'skip',Enter:'next',Space:'jump',Escape:'close',Tab:'reload',};
let state,last=0;
const cues={},storageKey='games1.story.v1';
let stored=null,unsaved=null,nextWrite=0,readFailed=false;
const warning=document.createElement('div');
warning.setAttribute('role','status');
warning.style.cssText='position:absolute;bottom:15%;left:50%;transform:translateX(-50%);background:#8c241b;color:#fff4d8;padding:6px 12px;text-align:center;pointer-events:none';
warning.hidden=true;
screenBox.append(warning);
function storageWarning(message){warning.textContent=message;warning.hidden=!message}
try{stored=localStorage.getItem(storageKey)}catch{
 readFailed=true;
 storageWarning('Сохранения недоступны. Игра идёт без записи.');
}
function flush(now){
 if(readFailed||unsaved===null||now<nextWrite)return;
 try{localStorage.setItem(storageKey,unsaved);unsaved=null;storageWarning('')}
 catch{nextWrite=now+2000;storageWarning('Прогресс не записан. Повторяем сохранение…')}
}
addEventListener('pagehide',()=>{nextWrite=0;flush(performance.now())});
let score,playing,voice,spoken,duck=1,lastMix=0,scoreMix=.4;
function resumeAudio(clip){
 if(!clip||!clip.paused||clip.ended||clip.error||clip.pending||navigator.userActivation?.hasBeenActive===false)return;
 clip.pending=true;
 clip.play().catch(()=>{}).finally(()=>{clip.pending=false});
}
function music(frame){
 if(frame.paused||!frame.volume){
  voice?.pause();score?.pause();
  for(const clip of Object.values(cues))if(!clip.paused)clip.pause();
  return;
 }
 if(spoken!==frame.archive){
  voice?.pause();spoken=frame.archive;
  voice=spoken&&frame.volume?new Audio('art/'+spoken+'.wav'):null;
 }
 if(voice){
  voice.volume=frame.volume*frame.mix[1]/10000;
  resumeAudio(voice);
 }
 const now=performance.now();
 const dt=Math.min(.1,(now-lastMix)*.001),speaking=frame.mix[1]>0&&voice&&!voice.paused&&!voice.ended&&!voice.error;
 duck=speaking?Math.max(.22,duck-dt*22):Math.min(1,duck+dt*1.75);
 scoreMix+=Math.max(-dt*1.1,Math.min(dt*1.1,frame.gain-scoreMix));
 lastMix=now;
 if(!frame.music){score?.pause();if(frame.feastEnded)playing=null;return}
 if(playing!==frame.music){
  score?.pause();playing=frame.music;
  score=new Audio('art/'+playing+(playing==='g1_rock'?'.mp3':playing.startsWith('g1_metal_')?'.ogg':'.wav'));
  score.loop=true;
 }
 score.volume=frame.volume*frame.mix[0]/10000*scoreMix*duck;
 resumeAudio(score);
}
let focused=true,neutral=false,padIndex=-1;
function pad(){
 const idle=[0,0,0,0,0];
 if(!focused||document.activeElement!==canvas)return idle;
 let all=[];
 try{all=Array.from(navigator.getGamepads?.()||[]).filter(p=>p&&p.mapping==='standard')}catch{}
 const active=p=>p.buttons.some(b=>b.pressed)||p.axes.some(v=>Math.abs(v)>.34);
 const engaged=all.filter(active);
 if(neutral){neutral=engaged.length>0;return idle}
 const input=engaged.find(p=>p.index===padIndex)||engaged[0];
 if(!input)return idle;
 padIndex=input.index;
 let mask=0;
 for(let i=0;i<16;i++)if(input.buttons[i]?.pressed)mask|=1<<i;
 return [mask,...[0,1,2,3].map(i=>input.axes[i]||0)];
}
let lastVolume=-1;
function play(state){
 if(!focused)return;
 const level=(state.volume||0)*state.mix[2]/10000;
 if(level!==lastVolume){
  lastVolume=level;
  for(const clip of Object.values(cues))clip.volume=level*(clip.baseGain??1);
 }
 music(state);
 if(state.paused||!state.volume||!state.sound)return;
 for(const [i,name] of state.sound.split(',').entries()){
  const clip=cues[name]??=new Audio('art/'+name+'.wav');
  clip.baseGain=state.levels[i][state.mix[1]>0&&voice&&!voice.paused&&!voice.ended?1:0];clip.volume=level*clip.baseGain;clip.currentTime=0;clip.play().catch(()=>{});
 }
}
function error(err){
 console.error(err);$('#loading').hidden=false;$('#status').textContent='Ошибка запуска. '+err.message;$('#retry').hidden=false
}
$('#retry').onclick=()=>location.reload();
$('#expand').hidden=!document.fullscreenEnabled;
$('#expand').onclick=async()=>{if(document.fullscreenElement)await document.exitFullscreen();else await screenBox.requestFullscreen();canvas.focus()};
document.addEventListener('fullscreenchange',()=>canvas.focus());
const progress=n=>{$('#bar span').style.width=n+'%';$('#status').textContent='Загрузка игры · '+n+'%'};
// Equivalent to Games1Linocut in sRGB. Press each source once, never during a frame.
const printed=new Set('action arms bellows bender boutprints caravan cloudpants racers workers workers_run carry courier iskriapeople newfoes newfoes_pass newfoes_step newfoes_attack enemycast enemywalk foes fungus hudfaces hudimpact ibrahim inspector maxim minitrain moldlenin moldrest moldrun moldswing medusa northcast hoodmove officer poses reactions run rushlong rushshort rushside shawarma sleep snapjaw squarecast stationcast stationwalk torso whitecoat'.split(' '));
function pressSheet(key,image){
 if(!printed.has(key))return image;
 const sheet=document.createElement('canvas'),w=sheet.width=image.naturalWidth,h=sheet.height=image.naturalHeight;
 const surface=sheet.getContext('2d');
 surface.drawImage(image,0,0);
 const frame=surface.getImageData(0,0,w,h),a=frame.data;
 for(let i=0,y=0;y<h;y++)for(let x=0;x<w;x++,i+=4){
  if(!a[i+3])continue;
  const r=a[i]/255,g=a[i+1]/255,b=a[i+2]/255,l=.27*r+.58*g+.15*b;
  const k=Math.max(0,Math.min(1,(l-.06)*1.12));
  const v=.52*k+.48*Math.round(k*9)/9-((x+2*y)%11===0&&l>.19&&l<.63?.055:0);
   a[i]=255*(.047+.953*v+.94*(r-l));a[i+1]=255*(.051+.882*v+.94*(g-l));a[i+2]=255*(.067+.698*v+.94*(b-l))
 }
 surface.putImageData(frame,0,0);
 return sheet;
}
function render(m){
 let {x=0,y=0,w=0,h=0,art:key,l=0,t=0,r,b,paper,size,ink,text,flip,angle,blendLeft}=m;
 if(w<=0||h<=0)return;
 ctx.save();ctx.translate(x,y);if(angle)ctx.rotate(angle*Math.PI/180);
 if(key){
  const a=art[key];if(!a)throw Error('Нет изображения '+key);
  ctx.globalAlpha=Math.max(0,Math.min(1,1-(m.transparency||0)));
  if(flip&&!blendLeft){ctx.translate(w,0);ctx.scale(-1,1)}
  if(!r){r=a.naturalWidth||a.width;b=a.naturalHeight||a.height}
  if(blendLeft>0){
   const cut=Math.min(w,blendLeft),ww=Math.ceil(cut),hh=Math.ceil(h);
   if(fade.width!==ww||fade.height!==hh){fade.width=ww;fade.height=hh}
   fx.clearRect(0,0,ww,hh);fx.save();if(flip){fx.translate(w,0);fx.scale(-1,1)}fx.drawImage(a,l,t,r-l,b-t,0,0,w,h);fx.restore();
   const grad=fx.createLinearGradient(0,0,cut,0);grad.addColorStop(0,'transparent');grad.addColorStop(1,'black');
   fx.globalCompositeOperation='destination-in';fx.fillStyle=grad;fx.fillRect(0,0,ww,hh);fx.globalCompositeOperation='source-over';
   ctx.drawImage(fade,0,0,cut,h,0,0,cut,h);
   const source=(r-l)*cut/w;
   if(w>cut){
    if(flip){ctx.translate(w+cut,0);ctx.scale(-1,1)}
    ctx.drawImage(a,flip?l:l+source,t,r-l-source,b-t,cut,0,w-cut,h)
   }
  }else ctx.drawImage(a,l,t,r-l,b-t,0,0,w,h)
 }else{
  if(paper){
   ctx.fillStyle='#'+paper;
   const points=m.polygon;
   if(points){
    ctx.beginPath();ctx.moveTo(points[0],points[1]);
    for(let i=2;i<points.length;i+=2)ctx.lineTo(points[i],points[i+1]);
    ctx.closePath();ctx.fill()
   }else ctx.fillRect(0,0,w,h)
  }
  if(text){
   ctx.font='700 '+size+'px PT, sans-serif';ctx.textAlign='center';ctx.textBaseline='middle';ctx.fillStyle='#'+ink;
   const lines=[];
   for(let p of text.split('\n')){
    let row='';
    for(const word of p.split(' ')){
     const next=row?row+' '+word:word;
     if(row&&ctx.measureText(next).width>w-4){lines.push(row);row=word}else row=next;
    }
    lines.push(row)
   }
   if(lines.length>1&&lines.length*size*1.13>h+3&&!text.includes('\n'))ctx.fillText(text,w/2,h/2,w-5);
   else lines.forEach((v,i)=>ctx.fillText(v,w/2,h/2+(i-(lines.length-1)/2)*size*1.13,Math.max(w-3,1)))
  }
 }
 ctx.restore();
}
function point(ev){
 const r=canvas.getBoundingClientRect();
 return {x:(ev.clientX-r.left)*1280/r.width,y:(ev.clientY-r.top)*720/r.height};
}
function hit({x,y}){
 const draw=state?.draw||[];
 for(let i=draw.length-1;i>=0;i--){
  const m=draw[i];
  if(m.action&&x>=(m.x||0)&&x<(m.x||0)+m.w&&y>=(m.y||0)&&y<(m.y||0)+m.h)return m.action;
 }
}
let aim={x:0,y:0},tracking=false,moved=false;
let mouseHeld=false;
canvas.onpointerleave=()=>{tracking=mouseHeld=false};
canvas.onpointercancel=()=>{mouseHeld=false};
addEventListener('pointerup',e=>{if(e.button===0)mouseHeld=false});
canvas.onpointerdown=e=>{
 canvas.focus({preventScroll:true});
 if(e.button!==0||pending.mouse)return;
 aim=point(e);tracking=!!state?.canAim;
 pending.mouse=hit(aim)||(state?.canAim?'aim':null);
 mouseHeld=pending.mouse==='aim';
};
canvas.onpointermove=e=>{
 if(!pending.mouse)aim=point(e);
 moved=true;
 const action=hit(aim);tracking=!action&&!!state?.canAim;
 canvas.style.cursor=action==='panel'?'default':action?'pointer':state?.canAim?'crosshair':'default';
};
addEventListener('keydown',e=>{
 if(!focused||document.activeElement!==canvas)return;
 if((state?.menu||state?.panel)&&e.code.startsWith('Arrow')&&!e.ctrlKey&&!e.altKey&&!e.metaKey){
  e.preventDefault();pending.key=e.code.slice(5).toLowerCase();pending.rank=0;return
 }
 const letter=/^Key[A-Z]$/.test(e.code)?e.code[3]:e.code.startsWith('Shift')?'!':null;
 if(!state||e.ctrlKey||e.altKey||e.metaKey||!letter&&!([...Object.keys(actions),'KeyA','KeyD','ArrowLeft','ArrowRight'].includes(e.code)))return;
 if(e.target instanceof HTMLButtonElement&&['Space','Enter'].includes(e.code))return;
 e.preventDefault();held.add(e.code);if(e.repeat)return;
 let key=actions[e.code];
 if(letter){
   const i=state.keys.indexOf(letter);
   key=state.binding?'raw'+letter:i>=2?state.commands[i]:letter===state.strikeKey?'pounce':null;
 }
 if(e.code==='Digit3'&&!['01.01','01.02','01.03'].includes(state.id))key='ammo';
 if(e.code==='Enter'&&!state.menu&&state.done)key='restart';
 if(key==='fire'){pending.mouse??='fire';if(!state.id?.startsWith('11.'))tracking=false;return}
 const rank=Object.keys(actions).indexOf(e.code);if(key&&rank<pending.rank){pending.key=key;pending.rank=rank}
});
addEventListener('keyup',e=>held.delete(e.code));
function take(){const k=[pending.key,pending.mouse];pending.key=pending.mouse=null;pending.rank=99;return k}
function releaseInput(){
 held.clear();mouseHeld=false;take();last=0;tracking=moved=false;neutral=true;
 if(state&&!state.menu)pending.key='pause';
}
function suspend(){
 focused=false;score?.pause();voice?.pause();
 for(const clip of Object.values(cues))clip.pause();
 releaseInput();
}
canvas.addEventListener('blur',releaseInput);
addEventListener('blur',suspend);
addEventListener('focus',()=>{focused=!document.hidden;last=0});
document.addEventListener('visibilitychange',()=>{
 if(document.hidden)suspend();
 else focused=document.hasFocus();
});
const legends=[...document.querySelectorAll('footer b')];
const original=legends.map(el=>el.textContent);
let lastKeys;
function keyboardLegend(keys){
 if(!keys||keys===lastKeys)return;
 lastKeys=keys;
 const name=i=>keys[i]==='!'?'Shift':keys[i];
 const labels=[name(0)+' / '+name(1),name(2),name(3),name(4),'ЛКМ',name(7),null,name(12),name(10),name(11),name(6),name(8),name(13),name(14)];
 legends.forEach((v,i)=>v.textContent=labels[i]||original[i]);
}
function update(now){
 try{
  if(!document.hidden&&focused){
   const down=c=>c==='!'?held.has('ShiftLeft')||held.has('ShiftRight'):held.has('Key'+c);
   const axis=Number(down(state?.keys[1])||held.has('ArrowRight'))-Number(down(state?.keys[0])||held.has('ArrowLeft'));
   const dt=last?Math.min(.25,(now-last)/1000):0;last=now;
   state=JSON.parse(DotNet.invokeMethod('Games1Browser','Frame',dt,axis,...take(),aim.x,aim.y,state?.menu?moved:tracking,...pad(),moved,down(state?.keys[4]),down(state?.keys[5]),mouseHeld));
   if(!state.canAim)mouseHeld=false;
   keyboardLegend(state.keys);
   moved=false;
   if(state.save)unsaved=state.save;
   flush(now);
   play(state);
   ctx.fillStyle='#171411';ctx.fillRect(0,0,1280,720);
   state.draw.forEach(render);canvas.dataset.scene=state.id;
   canvas.dataset.world=String(Math.round(state.x||0));canvas.dataset.beat=String(state.beat||0);
   canvas.dataset.active=String(!!state.active);canvas.dataset.done=String(!!state.done);
  }
  requestAnimationFrame(update)
 }catch(e){error(e)}
}
(async()=>{
 progress(1);let n=0;
 const [data]=await Promise.all([
 fetch('campaign.json').then(r=>r.text()),
 Blazor.start(),
 document.fonts.load('700 26px PT','Мавзолей'),
 Promise.all(names.map(async key=>{const a=art[key]=new Image();a.src='art/'+key+(key==='iskria'?'.jpg':'.png');await a.decode();art[key]=pressSheet(key,a);progress(2+Math.floor(++n/names.length*90))}))
 ]);
 DotNet.invokeMethod('Games1Browser','StartGame',data,stored);progress(100);$('#loading').hidden=true;canvas.focus();requestAnimationFrame(update)
})().catch(error);

// Run against the local, published browser preview. Only this temporary Chromium profile is used.
const {chromium}=require('playwright'),assert=require('node:assert/strict');
const port=Number(process.argv[2]||8181);
if(!Number.isInteger(port)||port<1||port>65535)throw Error('Expect a local port number');
(async()=>{
 const b=await chromium.launch();
 const c=await b.newContext({viewport:{width:1280,height:836}});
 const p=await c.newPage(),errors=[];
 p.on('pageerror',e=>errors.push(String(e)));
 p.on('console',m=>{if(m.type()==='error')errors.push(m.text().slice(0,200))});
 p.setDefaultTimeout(45000);
 const wait=t=>p.waitForTimeout(t),press=k=>p.keyboard.press(k);
 const step=async()=>{await press('Enter');await wait(300)};
 const menu=x=>p.waitForFunction(x=>document.querySelector('canvas[data-scene]')&&state?.menu===x,x);
 const click=async action=>{
  const pos=await p.evaluate(action=>{
   const m=state.draw.find(m=>m.action===action);
   if(!m)throw Error('missing '+action);
   const r=canvas.getBoundingClientRect();
   return [r.x+((m.x||0)+m.w/2)*r.width/1280,r.y+((m.y||0)+m.h/2)*r.height/720];
  },action);
  await p.mouse.click(...pos);await wait(300);
 };
const run=async()=> {
 const check=async (expr,label)=>{try{await p.waitForFunction(expr,null,{timeout:5600});console.log('PASS',label)}catch(e){throw Error(label+' '+e)}};
 await p.addInitScript(()=>{window.padMask=0;window.noWrites=true;window.attempts=0;
 const set=Storage.prototype.setItem;Storage.prototype.setItem=function(k,v){if(k==='games1.story.v1'){attempts++;if(noWrites)throw new DOMException('Full','QuotaExceededError')}return set.call(this,k,v)};
 const controller=(index,mask)=>({mapping:'standard',index,axes:[0,0,0,0],buttons:Array.from({length:16},(_,i)=>({pressed:!!(mask&(1<<i))}))});
 navigator.getGamepads=()=>[controller(0,0),controller(1,padMask)]});
 await p.goto('http://127.0.0.1:'+port+'/');await menu('home');
 await click('settings');await click('quieter');
 await check(()=>!warning.hidden&&attempts>0&&state.volume===50,'quota warning');
 await click('quieter');await p.evaluate(()=>{noWrites=false});
 await check(()=>warning.hidden&&localStorage.getItem(storageKey)?.startsWith('G5|40|'),'latest save retried');
 await p.locator('#expand').focus();await press('ArrowRight');await wait(300);assert.equal(await p.evaluate(()=>state.volume),40);
 await p.locator('canvas').focus();await wait(200);await press('ArrowRight');await check(()=>state.volume===50,'focus isolation');
 await click('audio');await menu('audio');
 await click('musicQuieter');await click('effectsQuieter');await click('effectsQuieter');
 await click('voiceQuieter');await press('ArrowRight');
 await check(()=>state.mix.join(',')==='90,100,80'&&state.volume===50,'independent mix');
 await p.reload();await menu('home');await p.evaluate(()=>{noWrites=false});
 await check(()=>state.mix.join(',')==='90,100,80'&&state.volume===50,'mix reload');
 await click('chapters');await click('chapter2');for(let i=0;i<10&&!await p.evaluate(()=>state.id==='02.02'&&state.active);i++)await step();
 await check(()=>state.id==='02.02'&&state.active,'lesson');
 await p.evaluate(()=>window.dispatchEvent(new Event('blur')));await p.evaluate(()=>{window.padMask=1});await wait(250);
 await p.evaluate(()=>window.dispatchEvent(new Event('focus')));await menu('pause');await wait(480);
 assert.equal(await p.evaluate(()=>state.menu),'pause');
 await p.evaluate(()=>{window.padMask=0});await wait(250);await p.evaluate(()=>{window.padMask=1});
 await check(()=>!state.menu,'second controller after neutral');
 await p.evaluate(()=>{window.padMask=0});await wait(150);
 await p.evaluate(()=>{window.padMask=1<<15});await check(()=>state.x>310&&state.draw.some(v=>v.text==='A  /  Прыжок'),'pad lesson hint');
 await p.evaluate(()=>{window.padMask=0});await press('Escape');await menu('pause');
 for(const [width,height] of [[1024,768],[1600,720],[1280,720],[960,500]]){
 await p.setViewportSize({width,height});await wait(200);
 const r=await p.locator('canvas').boundingBox();assert(r.x>=-1&&r.y>=-1&&r.width+r.x<=width+1&&r.height+r.y<=height+1&&Math.abs(r.width/r.height-16/9)<.01,JSON.stringify(r));console.log('PASS layout',width,height);
 }
 await p.reload();await menu('home');await click('continue');await check(()=>state.id==='02.02'&&state.volume===50&&!state.menu,'reload actual storage');
 // A read failure must never overwrite an existing profile with an empty slot.
 const saved=await p.evaluate(()=>localStorage.getItem(storageKey));
 await p.addInitScript(()=>{
  const get=Storage.prototype.getItem;
  Storage.prototype.getItem=function(k){
   if(k==='games1.story.v1')throw new DOMException('Denied','SecurityError');
   return get.call(this,k);
  };
 });
 await p.reload();await menu('home');
 await p.evaluate(()=>{window.noWrites=false});
 await click('settings');await click('quieter');
 await check(()=>readFailed&&!warning.hidden&&attempts===0,'no write after denied profile read');
 const actual=await p.evaluate(()=>localStorage[storageKey]);
 assert.equal(actual,saved);
 assert.deepEqual(errors,[]);console.log('PASS all');
};try{await run()}catch(e){console.error(errors);throw e}finally{await b.close()}
})().catch(err=>{console.error(err);process.exitCode=1})

// 离线对听。两版的起拍点始终来自音频时钟。页面动画只负责显示进度。
(() => {
  'use strict';
  const $ = id => document.getElementById(id);
  const tracks = [
    { region:'湖畔', name:'湖边的晨信',
      line:'竖琴拂过湖面，长笛吹出第一句。\n等到钢琴声渐轻，高弦又把旋律接了回来。',
      cues:[[48,'钢琴留白'],[64,'高弦再现']] },
    { region:'蒙德城', name:'街角乐队',
      line:'竖笛和提琴隔着街道，一问一答。\n拨弦踩着反拍，铃鼓从人群后面赶上来。',
      cues:[[16,'提琴领舞'],[32,'单簧管']] },
    { region:'低语森林', name:'树荫下的泉水',
      line:'两岸的木管轮流吹响，竖琴拨着三连音。\n水声渐缓，留下一小段钢琴与低弦的对话。',
      cues:[[16,'林间应答'],[48,'泉边小调']] },
    { region:'风龙废墟', name:'风蚀的钟楼',
      line:'圆号与管钟隔空相望，定音鼓敲出脚步。\n低弦与管风琴过后，提琴带着光穿过石拱。',
      cues:[[32,'古老管风琴'],[64,'高弦重奏']] },
  ];
  const pad = n => String(n).padStart(2, '0');
  const time = t => Math.floor(t/60) + ':' + pad(Math.floor(t%60));
  const wrap = t => (t%score.period + score.period)%score.period;
  const cache = new Map();
  const views = [...document.querySelectorAll('#vistas img')];
  const notes = [...$('notes').children];
  const versionNames = {old:'原合成版', new:'管弦乐版'};
  const other = v => v==='new'?'old':'new';
  let index=0, version='new', pausedAt=0, epoch=0, active=null, request=0;
  let ctx, bus, volume=Number($('volume').value), dragging=false, waiting=false;
  let lastNote=-1, step=0, timer, repeat, lastVolume=volume, hold=null;
  const voices=[], layers=new Set();
  let raf=0, coinGeneration=0;
  const cursor = () => active ? wrap(Math.max(active.started,ctx.currentTime) - epoch) : pausedAt;

  function paintRange(t) {
    $('current').textContent=time(t);
    $('seek').value=t;
    $('seek').setAttribute('aria-valuetext',time(t));
    $('mask').setAttribute('width',t*960/score.period);
    $('marker').parentElement.style.setProperty('--played',100*t/score.period+'%');
  }
  function display() {
    const item=tracks[index];
    $('name').textContent=item.name;
    $('number').textContent=pad(index+1);
    $('region').textContent=item.region;
    $('line').textContent=version==='new' ? item.line :
      '正在试听「'+item.name+'」原合成版。\n切回管弦乐版时，旋律会从同一拍继续。';
    views.forEach((image,i)=>image.classList.toggle('show',views.length===1 || i===index));
    for(const id of ['old','new']) $(id).setAttribute('aria-pressed',version===id);
    [...$('tracks').children].forEach((button,i)=>button.setAttribute('aria-pressed',i===index));
    const signal=score.waves[version+score.tracks[index]];
    $('signal').setAttribute('d',signal.map((h,n)=>'M'+(n*5+1)+' '+(50-h/2)+'v'+h+'h3v-'+h+'Z').join(''));
    for (const [i,[at,caption]] of item.cues.entries()) {
      const button=$('passages').children[i];
      button.firstChild.textContent=time(at);
      button.lastChild.textContent=version==='new' ? caption : '第 '+(1+at*score.bpm/240)+' 小节';
      button.title='从 '+time(at)+' 开始播放';
    }
    document.title=item.name+' · '+versionNames[version]+' ｜ 风递来一封信';
  }
  function indicator() {
    $('toggle').querySelector('use').setAttribute('href',active || waiting?'#stop':'#play');
    $('toggle').setAttribute('aria-label',active || waiting?'暂停':'播放');
    $('status').textContent=waiting?'正在载入音频…':'';
  }
  function tick() {
    if(!active) return;
    if(!dragging) paintRange(cursor());
    raf=requestAnimationFrame(tick);
  }
  function adjust() {
    if(bus) bus.gain.setTargetAtTime(volume/100,ctx.currentTime,.012);
    $('volume').value=volume;
    $('volume').style.setProperty('--volume',volume+'%');
    $('mute').setAttribute('aria-label',volume?'静音':'恢复声音');
    $('mute').querySelector('use').setAttribute('href',volume?'#loud':'#silent');
  }
  function audio() {
    if(!ctx) {
      ctx=new AudioContext({sampleRate:score.rate});
      bus=ctx.createGain();
      bus.gain.value=volume/100;
      bus.connect(ctx.destination);
    }
    return ctx.resume();
  }
  async function decode(key) {
    // 只保留最近四条完整曲目，移动设备不必同时容纳八个双声道浮点缓冲。
    if(cache.has(key)) {
      const ready=cache.get(key);
      cache.delete(key); cache.set(key,ready);
      return ready;
    }
    const task=(async()=>{
      const data=atob($('audio-'+key).textContent);
      const bytes=new Uint8Array(data.length);
      for(let i=0;i<data.length;i++)bytes[i]=data.charCodeAt(i);
      const buffer=await ctx.decodeAudioData(bytes.buffer);
      if(key!=='coin' && Math.abs(buffer.duration-score.period)>.06) throw Error('音轨长度有误');
      return buffer;
    })();
    cache.set(key,task);
    if(cache.size>4+Number(cache.has('coin')))cache.delete([...cache.keys()].find(k=>k!=='coin'));
    try { return await task; }
    catch(error) { cache.delete(key); throw error; }
  }
  function errorMessage(error) {
    $('status').textContent='声音加载失败，请用新版浏览器打开完整文件。';
    console.error(error);
  }

  // 快速换区、暂停或拖动进度时也要收回已经离场的乐器，免得它继续响半小节。
  function retire(layer) {
    const at=ctx.currentTime, gain=layer.level.gain;
    const initial=gain.value;
    gain.cancelScheduledValues(at);
    gain.setValueAtTime(initial,at);
    gain.linearRampToValueAtTime(0,at+.018);
    layer.source.stop(at+.021);
    layers.delete(layer);
  }
  // 录音对听用短淡入。三地管弦乐互切模拟匀速跑过 22 米，在交界处使用游戏的补偿量。
  function crossfade(old, next, at, jump) {
    const key=old && [old.index,next.index].sort().join('');
    const match=old && !jump && old.version==='new' && next.version==='new' && score.shared[key];
    const seconds=match && old.level.gain.value>.98 ? 1.75 : old && !jump ? .095 : .022;
    const rise=next.level.gain, fall=old?.level.gain;
    rise.setValueAtTime(0,at);
    if(fall) {
      // 上一处交接还没走完时，截住当前增益再交给最新的选择。
      const value=fall.value;
      fall.cancelScheduledValues(at);
      fall.setValueAtTime(value,at);
    }
    const begin=fall?.value || 0;
    for(let i=1;i<=56;i++) {
      const t=i/56, b=t*t*(3-2*t), a=1-b;
      const scale=match ? 1/Math.sqrt(a*a+b*b+2*match*a*b) : 1;
      rise.linearRampToValueAtTime(b*scale,at+t*seconds);
      if(fall) fall.linearRampToValueAtTime(begin*a*scale,at+t*seconds);
    }
    if(old)old.source.stop(at+seconds+.002);
  }

  // 版本切换的解码期间保留正在演奏的乐器，只有最后一次选曲可以接管播放。
  async function perform(target=index, edition=version, offset=null) {
    const task=++request;
    waiting=true; indicator();
    try {
      await audio();
      const buffer=await decode(edition+score.tracks[target]);
      if(task!==request)return;
      const started=ctx.currentTime+.012;
      const previous=active;
      if(offset!==null || !previous) epoch=started-(offset??pausedAt);
      const source=ctx.createBufferSource(), level=ctx.createGain();
      level.gain.value=0;
      source.buffer=buffer;
      source.loop=true;
      source.loopEnd=score.period;
      source.connect(level).connect(bus);
      for (const layer of layers) if(layer!==previous)retire(layer);
      const next={source,level,index:target,version:edition,started};
      source.onended=()=>{ layers.delete(next);source.disconnect();level.disconnect(); };
      source.start(started,wrap(started-epoch));
      layers.add(next);
      crossfade(previous,next,started,offset!==null);
      active=next;
      waiting=false;
      if(offset!==null) resetCoins();
      if(target!==index || edition!==version) { index=target;version=edition;display(); }
      indicator();
      if(!previous)tick();
      // 用户已经按下播放，再按需准备同一首的另一版。切换时保留正在响的拍子。
      setTimeout(()=>{
        if(active!==next || task!==request)return;
        decode('coin').catch(()=>{});
        const alternate=other(edition)+score.tracks[target];
        if(!cache.has(alternate))decode(alternate).catch(()=>{});
      },210);
    } catch(e) {
      if(task!==request)return;
      waiting=false; indicator(); errorMessage(e);
    }
  }
  function pause() {
    ++request; waiting=false;
    if(active) {
      pausedAt=cursor();
      cancelAnimationFrame(raf);
      for(const layer of layers)retire(layer);
      active=null;
    }
    resetCoins(); indicator(); paintRange(pausedAt);
  }
  function choose(n,v) {
    if(active || waiting) {
      if(n!==index || v!==version || waiting) perform(n,v);
    } else {
      index=n;version=v;display();
    }
  }

  // 与 CoinChimes 使用同一份 D6 录音、96 组音高和六步回环。长按模拟连续拾取。
  const phrase=[0,1,2,3,2,1];
  function resetCoins() {
    ++coinGeneration; lastNote=-1; step=0;
    release();
    clearTimeout(timer);
    for(const dot of notes)dot.classList.remove('lit');
    $('pick').classList.remove('ring');
    for(const voice of voices) {
      voice.out.gain.setTargetAtTime(0,ctx.currentTime,.006);
      voice.node.stop(ctx.currentTime+.03);
    }
    voices.length=0;
  }
  async function chime() {
    try {
      const generation=coinGeneration;
      await audio();
      const sound=await decode('coin');
      if(generation!==coinGeneration)return;
      const at=ctx.currentTime, gap=at-lastNote;
      if(gap<.076)return;
      if(gap>.52)step=0;
      const chord=Math.floor(cursor()*score.bpm/120)%score.notes.length;
      const shift=score.notes[chord][phrase[step]];
      const node=ctx.createBufferSource(), out=ctx.createGain();
      node.buffer=sound;
      node.playbackRate.value=2**(shift/12);
      out.gain.value=(gap>.32 ? .245 : gap>.14 ? .204 : .162)/.33;
      node.connect(out).connect(bus);
      if(voices.length===5)voices.shift().node.stop();
      const voice={node,out};
      voices.push(voice);
      node.onended=()=>{
        const found=voices.indexOf(voice);
        if(found!==-1)voices.splice(found,1);
        node.disconnect(); out.disconnect();
      };
      node.start();
      notes.forEach((dot,i)=>dot.classList.toggle('lit',i<=step));
      $('pick').classList.add('ring');
      clearTimeout(timer);
      timer=setTimeout(()=>{
        for(const dot of notes)dot.classList.remove('lit');
        $('pick').classList.remove('ring');
      },520);
      step=(step+1)%phrase.length;
      lastNote=at;
    } catch(e) { release(); errorMessage(e); }
  }
  function press(id) {
    if(hold!==null)return;
    hold=id; chime(); repeat=setInterval(chime,185);
  }
  function release() {
    hold=null; clearInterval(repeat);
  }
  const pick=$('pick');
  pick.addEventListener('pointerdown',e=>{
    if(e.button!==0)return;
    pick.setPointerCapture(e.pointerId);press(e.pointerId);
  });
  for(const type of ['lostpointercapture','pointercancel','pointerup'])pick.addEventListener(type,e=>{
    if(hold===e.pointerId) release();
  });
  pick.addEventListener('click',e=>{if(!e.detail)chime();});
  pick.addEventListener('contextmenu',e=>e.preventDefault());
  window.addEventListener('blur',release);
  document.addEventListener('visibilitychange',()=>{ if(document.hidden)release(); });

  for(const [i,track] of tracks.entries()) {
    const button=document.createElement('button');
    button.innerHTML='<b>'+pad(i+1)+'</b><span><small>'+track.region+'</small><strong>'+track.name+'</strong></span>';
    button.onclick=()=>{ if(i!==index || !active || waiting)perform(i); };
    $('tracks').appendChild(button);
  }
  for(let i=0;i<2;i++) {
    const button=document.createElement('button');
    button.append(document.createElement('time'),document.createElement('span'));
    button.onclick=()=>perform(index,version,tracks[index].cues[i][0]);
    $('passages').appendChild(button);
  }

  const toggle=()=> (active||waiting) ? pause() : perform();
  $('toggle').onclick=toggle;
  $('previous').onclick=()=>perform((index+3)%4);
  $('next').onclick=()=>perform((index+1)%4);
  for(const id of ['old','new'])$(id).onclick=()=>choose(index,id);
  $('volume').oninput=e=>{ volume=Number(e.target.value);adjust(); };
  $('mute').onclick=()=>{
    if(volume) { lastVolume=volume;volume=0; } else volume=lastVolume;
    adjust();
  };
  const seek=$('seek');
  seek.max=score.period;
  $('length').textContent=time(score.period);
  seek.oninput=()=>{ dragging=true; paintRange(Number(seek.value)); };
  seek.onchange=()=>{
    dragging=false;
    const pos=wrap(Number(seek.value));
    if(active || waiting)perform(index,version,pos);
    else { pausedAt=pos;resetCoins();paintRange(pos); }
  };
  seek.onpointercancel=()=>{ dragging=false;paintRange(cursor()); };
  window.addEventListener('keydown',e=>{
    if(e.ctrlKey||e.metaKey||e.altKey||e.isComposing)return;
    if(e.repeat) { if(e.key===' ')e.preventDefault(); return; }
    const key=e.key.toLowerCase();
    if(key===' '){
      e.preventDefault();toggle();
    } else if(/^[1-4]$/.test(key))perform(Number(key)-1);
    else if(key==='v')choose(index,other(version));
    else if(key==='c')press('key');
  });
  window.addEventListener('keyup',e=>{ if(e.key.toLowerCase()==='c'&&hold==='key')release(); });
  display(); paintRange(0); adjust();
})();

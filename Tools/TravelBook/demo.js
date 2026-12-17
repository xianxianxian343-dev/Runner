// 示范直接取自同一场实机录像。计时跟随视频，暂停、拖动或半速下均保持同步。
const cinema=$('cinema'), demo=$('screen'), scrub=$('scrub'), motion=$('instruction');
let plan=[], ticker=0;
function tick(){
  const time=demo.currentTime;
  scrub.value=time;
  let i=0;
  while(i+1<plan.length && plan[i+1][0]<=time) i++;
  if(plan.length && motion.textContent!==plan[i][1])motion.textContent=plan[i][1];
}
function live(){
  tick();
  if(cinema.open && !demo.paused) ticker=requestAnimationFrame(live);
}
function runDemo(){
  demo.play().catch(()=>{$('toggle').textContent='播放'});
}
function playDemo(i){
  const tag=jobs[i][2];
  const detail=assets.cues[tag];
  plan=detail.times;
  $('filmTitle').textContent=jobs[i][0];
  demo.src=assets[tag+'_run'];
  demo.defaultPlaybackRate=demo.playbackRate=.5;
  $('slower').setAttribute('aria-pressed',true);
  scrub.value=0;scrub.max=detail.seconds;
  motion.textContent=plan[0][1];
  cinema.showModal();
  $('toggle').focus({preventScroll:true});
  runDemo();
}
demo.onloadedmetadata=()=>{scrub.max=demo.duration;tick()};
demo.onseeking=demo.onseeked=tick;
demo.onplay=()=>{$('toggle').textContent='暂停';cancelAnimationFrame(ticker);live()};
demo.onpause=()=>{$('toggle').textContent='播放';cancelAnimationFrame(ticker);tick()};
demo.onended=()=>{$('toggle').textContent='重看';tick()};
scrub.oninput=()=>{demo.currentTime=Number(scrub.value);tick()};
$('toggle').onclick=demo.onclick=()=>demo.paused?runDemo():demo.pause();
$('slower').onclick=()=>{
  const slow=demo.playbackRate!==.5;
  demo.playbackRate=slow ? .5 : 1;
  $('slower').setAttribute('aria-pressed',slow);
};
$('replay').onclick=()=>{demo.currentTime=0;runDemo()};
$('closeFilm').onclick=()=>cinema.close();
cinema.onclick=e=>{if(e.target===cinema)cinema.close()};
cinema.onclose=()=>{
  cancelAnimationFrame(ticker);
  demo.pause();demo.removeAttribute('src');demo.load();plan=[];
};
cinema.onkeydown=e=>{
  if(e.target===scrub)return;
  if(e.key==='ArrowLeft'||e.key==='ArrowRight'){
    e.preventDefault();
    demo.currentTime=Math.max(0,Math.min(demo.duration,demo.currentTime+(e.key==='ArrowLeft'?-.25:.25)));
  }
};
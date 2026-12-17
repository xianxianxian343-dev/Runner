// 所有图像与四首音乐都在本页内。试听只在读者主动点按后开始。
const $ = id => document.getElementById(id);
for(const [name,tag] of [['lake','lake'],['stamp','Festival'],['wind','WindFolios']])
  document.documentElement.style.setProperty('--'+name,'url("'+assets[tag]+'")');
const stamps=['Mark','Market','Diary','Pin','Chime','Plume','Compass','Dusk','Lilac','Frost','Letter','Peal','Parade','Firefly','Updraft','Blossom','Fall','Gate','Crystal','Post','Breeze','Grape','Perfect','Closed','Laureate'];
function icon(name){
  const n=stamps.indexOf(name), size=512-100;
  return '<span aria-hidden="true" class="icon" style="background-position:'+((6+n%5*100)*100/size)+'% '+((6+Math.floor(n/5)*100)*100/size)+'%"></span>';
}
const tracks=[['湖畔','湖边的晨信','Morning'],['蒙德城','街角乐队','Town'],['低语森林','树荫下的泉水','Grove'],['风龙废墟','风蚀的钟楼','Belfry']];
const song=$('song');
let selection=0;
function playTrack(index,start=true){
  const change=!song.hasAttribute('src')||index!==selection;
  selection=index;
  if(change){song.src=assets[tracks[index][2]]; $('seek').value=0;$('clock').textContent='0:00'}
  $('trackName').textContent=tracks[index][1];
  $('trackNo').textContent='0'+(index+1)+' / 04';
  [...$('tracks').children].forEach((c,i)=>c.setAttribute('aria-pressed',index===i));
  if(start) song.play().catch(()=>{$('play').title='请再次点击播放'});
}
tracks.forEach(([area,title],i)=>{
  const b=document.createElement('button');
  b.title=title;b.textContent=area;b.onclick=()=>playTrack(i);
  $('tracks').appendChild(b);
});
$('play').onclick=()=>song.paused?playTrack(selection):song.pause();
$('next').onclick=()=>playTrack((selection+1)%tracks.length);
song.onended=$('next').onclick;
song.volume=.72;
song.onplay=song.onpause=()=>{
  $('play').classList.toggle('playing',!song.paused);
  $('play').setAttribute('aria-label',song.paused?'播放配乐':'暂停配乐');
};
song.ontimeupdate=()=>{
  const t=Math.floor(song.currentTime);
  $('clock').textContent=Math.floor(t/60)+':'+String(t%60).padStart(2,'0');
  $('seek').value=song.currentTime;
};
$('seek').oninput=()=>{song.currentTime=Number($('seek').value)};
playTrack(0,false);
// 每项内容对应一张游戏实拍。三地各有三项不同规则的委托。
const jobs=[
 ['风花速递','Letter','Post','收齐信，别忘了投递','从中道接第一封信，再顺着路标换道。最后一封在中道，邮筒在另一边。','至少接住两封信并经过红邮筒。送达三封获得完美。'],
 ['钟楼回响','Peal','Chimes','听到第一声后，准备翻滚','金色双箭头指向高钟，起跳敲响。蓝色双箭头指向低钟，从下方滚过。两对钟之间需要换一次道。','四座钟敲响三座，全部命中获得完美。'],
 ['酒庄巡游','Grape','Caravan','从车队侧面取走葡萄','车身上的红叉是危险标记。先站到金色葡萄路标所在的车道，等车擦肩而过再回到中间。','四串葡萄拿到三串，全部收下获得完美。'],
 ['蒲公英风场','Updraft','Updraft','跟随风环看向下一道光','进入风场会自动升空，能量完整保留。飞行中依然可以左右换道，别太早收翼。','四个风环穿过三个，全部穿过获得完美。'],
 ['萤灯引路','Firefly','Firefly','看光带的转弯，提前换道','光带每次从中间向侧边弯去，随后回到中间。跑偏后重新靠近光带，已经跟上的距离会保留。','全长 60 米。跟上 36 米即可完成，累计 51 米获得完美。'],
 ['白花迷径','Blossom','Blossom','找白色花瓣，绕开紫蝶','每排有一朵白花和两只紫蝶。对准白花下的金色光圈，先选对车道再看下一排。','四朵白花摘到三朵，全部摘下获得完美。'],
 ['碎晶突围','Crystal','Crystal','把两次破风分给两组晶体','每组开始前，能量会补到至少 12 点。对准第一颗，按 <kbd>Shift</kbd> 破风，撞碎后立即换道找第二颗。','击碎三颗即完成，四颗全中获得完美。漏掉晶体不会受伤。'],
 ['坠星封印','Fall','Descent','追上金色弧线，向下落在法阵里','沿星币弧起跳，看到法阵两侧的向下箭头时，在空中按 <kbd>S</kbd> 速降。贴地翻滚不会点亮封印。','点亮三座即完成，四座全亮获得完美。'],
 ['逐风回廊','Gate','Gates','看地面箭头判断门会停在哪里','石门会横移。朝箭头指向的车道靠拢，从拱门正中穿过。连续命中会叠加顺风，错过后从头起算。','穿过三座即完成，四座全中获得完美。']
];
const areas=['蒙德城','低语森林','风龙废墟'];
const streets=[
 ['商业街','金色的第一段弧线','半木构商铺下有水果车、遮阳篷、花摊和路灯。先在中路接住引风之羽，让它替你吸取附近的星币。','约 15 米按空格起跳，约 28 米按 S 翻滚。'],
 ['风车广场','喷泉、磨坊与风帆','路边的石柱向两侧铺开，水帘在磨坊前落下。看风车时也留意地面上连续转向的币路。','平铺的星币引导换道。追求高分时，留意另一条车道上的跳台。'],
 ['果酒湖大桥','城墙外的湖风','低矮栏杆让视线越过灯塔与栈桥。过桥时能看到成排的白帆和对岸山岭。','高低障碍上的箭头提示跳跃或翻滚。遇到红叉，优先横移绕过。'],
 ['晨曦酒庄','红瓦钟楼下的葡萄架','从压榨机旁一路跑过酿酒棚。成排藤架、酒桶与小车让街道的节奏慢下来。','星币沿坡面升高时，可以直接跑上斜坡，随后在空中换道。'],
 ['西门城墙','越过护城水道','石砌拱券、双旗和塔楼分隔出两侧水面。离开城区后，竖笛与铃鼓会让位给森林的竖琴和长笛。','每轮城内顺序有变化。看到地区名「低语森林」时，留意下一项委托。']
];
const chapters=[['出发','Breeze'],['五段城景','Market'],['三地委托','Diary'],['商店','Chime'],['竞速','Perfect']];
const state={tab:0,skin:0,street:0,area:0,job:0,goods:0,race:0};
function keys(labels,sel,prop,big=false){
  return '<div class="picker'+(big?' big':'')+'">'+labels.map((label,i)=>{
    const s=Array.isArray(label)?icon(label[1])+label[0]:label;
    return '<button data-type="'+prop+'" data-n="'+i+'" aria-pressed="'+(sel===i)+'">'+s+'</button>';
  }).join('')+'</div>';
}
function plate(image,caption,no){
  return '<figure class="plate"><button class="photo" data-photo="'+image+'" aria-label="放大查看'+caption+'"><img src="'+assets[image]+'" alt="'+caption+'"><span class="enlarge" aria-hidden="true">＋</span></button><figcaption><span>'+caption+'</span><small>'+no+'</small></figcaption></figure>';
}
function note(tag,title,body,tip){
  return '<article class="note"><div class="kicker">'+tag+'</div><h2>'+title+'</h2>'+body+(tip?'<div class="tip">'+tip+'</div>':'')+'</article>';
}
function stats(rows){
  return '<div class="stats">'+rows.map(r=>'<div><b>'+r[0]+'</b><small>'+r[1]+'</small></div>').join('')+'</div>';
}
function cards(items){
  return '<div class="grid">'+items.map(([name,title,detail,link])=>{
    const node=link==null?'div':'button';
    return '<'+node+' class="item" '+(link!=null?'data-type="tab" data-n="'+link+'"':'')+'>'+icon(name)+'<span><strong>'+title+'</strong><small>'+detail+'</small></span></'+node+'>';
  }).join('')+'</div>';
}
function spread(visual,text){return '<div class="spread"><div>'+visual+'</div>'+text+'</div>'}
function number(n){return String(n+1).padStart(2,'0')}
let photos,active;
function show(i){
  active=(i+photos.length)%photos.length;
  const [img,name]=photos[active];
  $('large').src=assets[img];$('large').alt=name;
  $('photoName').textContent=name+'　'+(active+1)+' / '+photos.length;
  if(!$('zoom').open)$('zoom').showModal();
}
function draw(){
  const {tab,skin,street,area,job,goods,race}=state;
  [...$('tabs').children].forEach((b,i)=>b.setAttribute('aria-pressed',tab===i));
  let page='';
  if(tab===0){
    photos=[['Light','初生之星'],['Amber','复地重天'],['LightFull','初生之星 · 全身'],['AmberFull','复地重天 · 全身'],['Pause','暂停'],['Result','结算']];
    page=keys(photos.map(x=>x[1]),skin,'skin')+spread(plate(...photos[skin],number(skin)+' / 06'),
      note('起点　·　湖畔观景台','第一趟，先走中路',
        '<p><kbd>Q</kbd> <kbd>E</kbd> 换装，横拖旋转，滚轮拉近。双击角色切换全身和特写。按空格出发，本局衣装随即锁定。</p>'+
        '<ol><li>跟上第一排星币。在约 15 米处按空格跳过矮栏，约 28 米处按 <kbd>S</kbd> 翻滚穿过低门。</li><li>用 <kbd>A</kbd> <kbd>D</kbd> 换道。空中按 <kbd>S</kbd> 可以快速下降，按住鼠标左键滑动也能控制方向。</li><li>按 <kbd>Esc</kbd> 暂停或继续。暂停和结算时按 <kbd>R</kbd> 重来，按 <kbd>H</kbd> 回主页。</li></ol>',
        '同一条能量槽有两种用法。12 点按 Shift 破风撞障，24 点按 F 展翼，飞行中再按 F 收翼。'));
    page+=cards([['Diary','J　委托簿','选一项单独练习，熟悉操作再出发。',2],['Market','B　风花商店','用星币换得风印，挑一件信物和一种翼色。',3],['Perfect','T　追风竞速','选固定赛程，和自己的最佳路线比速度。',4]]);
  }
  if(tab===1){
    photos=streets.map(([s],i)=>['City'+i,s]);
    const [name,caption,text,tip]=streets[street];
    page=spread(plate('City'+street,name+'　·　'+caption,number(street)+' / 05'),
      note('蒙德城　·　每段 40 米',name,'<p>'+text+'</p><div class="regionTitle">选路提示</div><p>'+tip+'</p>',
        '一圈 520 米，先后穿过蒙德城、低语森林和风龙废墟。下方五张图可以切换地标。'));
    page+='<div class="route">'+photos.map(([img,title],i)=>'<button data-type="street" data-n="'+i+'" aria-pressed="'+(street===i)+'"><img src="'+assets[img]+'" alt=""><strong>'+title+'</strong></button>').join('')+'</div>';
  }
  if(tab===2){
    const j=3*area+job,list=jobs.slice(area*3,area*3+3);
    photos=jobs.map(x=>['Quest0_'+x[2]+'_0',x[0]]);
    page=keys(areas,area,'area')+keys(list,job,'job',true)+spread(plate(...photos[j],number(j)+' / 09')+
      '<button class="demoButton" type="button" data-film="'+j+'"><i aria-hidden="true"></i> 看操作示范 <small>'+Math.ceil(assets.cues[jobs[j][2]].seconds)+' 秒　·　可慢放</small></button>',
      note(areas[area]+'　·　'+['80–160','240–320','400–480'][area]+' 米',jobs[j][3],
        '<p>'+jobs[j][4]+'</p><div class="regionTitle">盖章条件</div><p>'+jobs[j][5]+'</p>',
        '每圈每个地区遇到一项委托，按到访次数轮换。在主页按 J 选中任意一项，回车练习。练习不改变正式进度。'));
    page+=cards([['Mark','完成　+12 枚风印','漏掉可选目标也能继续前进。'],['Perfect','首次与完美　各 +6','第一次就完美完成可得 24 枚风印。'],['Laureate','九章花冠','集齐九枚不同的印章，就能免费装备新翼色。',3]]);
  }
  if(tab===3){
    photos=[['Market','信物与翼色'],['Chime','拾风铃'],['Nine','九枚印章'],['CrownEquip','九章花冠']];
    page=keys(photos.map(x=>x[1]),goods,'goods')+spread(plate(...photos[goods],number(goods)+' / 04'),
      note('风花商店　·　B','把星币带回城',
        '<p>每局每 5 枚星币折成 1 枚风印，剩余不足 5 枚的部分舍去。委托奖励单独加算。信物和翼色永久保留，选中已装备的信物可将它卸下。</p>'+
        '<div class="regionTitle">信物四选一</div><p><strong>18　守望勋章</strong>　带一面护盾出发<br><strong>28　拾风铃</strong>　吸取范围加 1.4 米，延长 2 秒<br><strong>36　启程双羽</strong>　带 12 点能量起跑<br><strong>48　逐风罗盘</strong>　破风延长 0.7 秒</p>',
        '圈末约 510 米处，跑过祈愿台就能为下一圈选祝福。飞行时也可以选。'));
    page+=cards([['Breeze','左路　逐风','每枚星币充能 2 点，更快攒满晨风翼。'],['Pin','中路　守护','进入各地区补一面护盾，已有护盾不叠加。'],['Mark','右路　丰收','下一圈每次完成委托，再加 8 枚风印。']]);
  }
  if(tab===4){
    photos=[['Trial','三条赛程'],['Goal_2','穿过终点'],['End_1','第一次完赛'],['End_2','刷新最佳'],['Medals','风燕与奖章']];
    page=keys(photos.map(x=>x[1]),race,'race')+spread(plate(...photos[race],number(race)+' / 05'),
      note('追风竞速　·　T','追上自己的风燕',
        '<p>一圈 520 米。每条赛道的障碍和道具固定，统一携带护盾、12 点能量出发。保留翼色，信物暂时收起。星币为你充能，双倍星辉改为双倍充能。</p>'+
        stats([['+2%','每个命中目标'],['12','最多命中'],['+24%','竞速加成上限']])+
        '<p style="margin-top:14px">首次完赛后，青金色风燕会飞在你跑出的最佳路线上。它不会触发碰撞，也不会抢走星币。</p>',
        '完赛获得铜章。每条赛程的铜、银、金章首次奖励为 10、15、25 枚风印。直接拿金章会一并补齐前两档。'));
    page+=cards([['Peal','风铃回廊','银章 45.00 秒　金章 41.00 秒'],['Letter','花海飞信','银章 45.50 秒　金章 41.00 秒'],['Grape','葡萄星火','银章 44.50 秒　金章 40.50 秒']]);
  }
  $('chapter').innerHTML=page;
}
chapters.forEach(([name,ico],i)=>{
  const button=document.createElement('button');
  button.innerHTML=icon(ico)+name;
  button.dataset.type='tab';button.dataset.n=i;
  $('tabs').appendChild(button);
});
document.querySelector('main').onclick=e=>{
  const b=e.target.closest('button');
  if(!b)return;
  if (b.dataset.film!==undefined){playDemo(Number(b.dataset.film));return}
  if(b.dataset.photo){show(photos.findIndex(item=>item[0]===b.dataset.photo));return}
  const {type,n}=b.dataset;if(!type)return;
  const keyboard=e.detail===0;
  state[type]=Number(n);
  if(type==='area')state.job=0;
  draw();
  if(keyboard)document.querySelector('[data-type="'+type+'"][data-n="'+n+'"]')?.focus({preventScroll:true});
  if(type==='tab'||type==='street'&&innerWidth<761)$('tabs').scrollIntoView({block:'start'});
};
$('leave').onclick=()=>$('zoom').close();
$('zoom').onclick=e=>{if(e.target===$('zoom'))$('zoom').close()};
$('nextShot').onclick=()=>show(active+1);
$('lastShot').onclick=()=>show(active-1);
document.addEventListener('keydown',e=>{
  if(!$('zoom').open)return;
  if(e.key==='ArrowRight')show(active+1);
  if(e.key==='ArrowLeft')show(active-1);
});
draw();

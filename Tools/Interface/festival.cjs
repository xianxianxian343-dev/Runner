/**
 * 风花庆典的徽章、小物与路标。每格 400 像素，图形坐标用中心为原点的 100 方格。
 * 统一在这里重绘，生成透明图集和同序枚举；游戏不解析 SVG，也不加载额外的字体。
 */
const path = require('node:path');
const fs = require('node:fs');
const sharp = require('sharp');
const base = path.resolve(__dirname,'../..');
const cells = [];
const paint={};
const gradient=(name,colors)=>{
    paint[name]='<linearGradient id="'+name+'" x1="0%" y1="0%" x2="24%" y2="100%">'+
        colors.map((color,i)=>'<stop offset="'+i*100/(colors.length-1)+'%" stop-color="#'+color+'"/>').join('')+'</linearGradient>';
    return 'url(#'+name+')';
};
const metal=gradient('a',['fff8c9','ffe196','d39348','ffe39e','f8c56e']);
const light=gradient('b',['fffff2','ffefd2','eeb765']);
const gold=gradient('c',['fff9e5','ffdc6f','fb923c','ab502e']);
const mint=gradient('d',['c9fff6','60edd2','149d9c','125371']);
const teal=gradient('e',['58969b','26656e','123d52']);
const blue=gradient('f',['cefaff','70d2ff','4d76ce','24436e']);
const ruby=gradient('g',['ffe8a2','ff9668','c94240','74253f']);
const iris=gradient('h',['eae8ff','bb9fee','6764bd','453c7c']);
const leaf=gradient('i',['eff997','84d871','379b72','155269']);
const sand=gradient('j',['ffc67f','bc6439','7d3736']);
const silk=gradient('k',['fffef6','ffeeca','efb78c']);
const brass='#bd7134', vellum='#fff5d1', water='#53dfdf',navy='#193c56',oak='#683e3f',cream='#fffcec';
const pathOf=(d,fill,edge=navy,width=1.75)=>'<path d="'+d+'" fill="'+fill+'" stroke="'+edge+'" stroke-width="'+width+'"/>';
const line=(d,ink=cream,width=1.6)=>pathOf(d,'none',ink,width);
const circle=(x,y,r,fill,edge='none',width=1.6)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+fill+'" stroke="'+edge+'" stroke-width="'+width+'"/>';
const at=(s,x=0,y=0,angle=0,r=1,h=r)=>'<g transform="translate('+x+','+y+') rotate('+angle+') scale('+r+' '+h+')">'+s+'</g>';
const pair=s=>s+at(s,0,0,0,-1,1);
const spokes=(n,s)=>Array.from({length:n},(_,i)=>at(s,0,0,360*i/n)).join('');
const glint=(x,y,s,col=cream)=>at(pathOf('M0-10 Q1-1 8 0 Q1 1 0 10 Q-1 1-8 0 Q-1-1 0-10Z',col,'none'),x,y,0,s/10);
const gem=(x,y,s,ink=mint)=>at(pathOf('M0-13 L10 0 0 13-10 0Z',ink,navy,1.5)+
    pathOf('M0-11V0L-8 0Z','#ffffff','none')+pathOf('M8 0L0 0 0 10Z','#244a72','none')+line('M-8 0L0-10 8 0',cream,1),x,y,0,s);
const dotted=(r,n)=>spokes(n,circle(0,-r,1.1,cream));
const shield=(r,tone)=>circle(0,0,r,metal,navy,2.1)+circle(0,0,r-3,tone,oak,1.4)+circle(0,0,r-5,'none',vellum,.9);
const add=(id,art)=>cells.push({id,art});
const flake=(ink=mint)=>spokes(4,pathOf('M0-29 Q4-11 12-7 L5 0 0 8-5 0-12-7 Q-4-11 0-29Z',ink,navy,1.6));
function feather(sub=mint){
    return pathOf('M-26 35 Q-23 14-21 5 L-15 9-19 0 Q-16-13-4-24 L-3-17 0-27 Q14-35 29-39 Q29-17 23-8 L11-5 20-3 Q15 7 6 11 L-3 11 2 14 Q-5 21-19 23Z',sub)+
    pathOf('M21-29 Q5-11-8 5 L-14 6-13 11-28 35-22 32 Q-17 16-3 6Z',metal,oak,1)+
    line('M-16 6L-16-2M-13-8L-8-15M8-23L20-31M12 1L5 4');
}
function lily(tone){
    return spokes(5,pathOf('M0 3 C-6-4-18-17-10-28 C-5-35 0-35 0-29 C2-37 10-33 12-25 C16-16 6-7 0 3Z',tone,oak,1.35)+
        pathOf('M0 0L-5-22 1-12 6-19Z','#fff8d9','none'))+circle(0,0,8,gold,brass)+dotted(5,7)+glint(0,0,3.5);
}
const wing=(tone=mint)=>pathOf('M0 10 Q-17 0-34-27 Q-14-27-6-15 L0-5-2-18 Q7-12 5 3Z',tone,navy,1.5)+
    pathOf('M-28-9 Q-13-4-3 8 L-15 5Z M-17 9L-3 11-7 15Z',light,navy,1.3)+line('M-28-24L-7-6',cream,1);
const flares=glint(29,-29,6)+glint(-33,20,4)+glint(33,-20,2.4);
const knot=pair(pathOf('M0 0Q-28-15-21 3 Q-17 10 0 0L-16 15-15 8-25 11Z',ruby,oak,1.3))+circle(0,0,3,metal,oak,1);
function currency(){
    return shield(35,teal)+dotted(27,16)+at(spokes(4,pathOf('M-5-2 L-13-13 Q-3-20 0-33 Q4-16 12-12 L8-5 0-9Z',metal,oak,1.1)),0,0,14,.87)+gem(0,0,1.08)+glint(-19,-25,5);
}
add('Mark',currency());
add('Market',line('M-24-22V27H24V-22',oak,7)+line('M-24-22V26H24V-22',metal,3)+
    pathOf('M-30 9H30V34H-30Z',sand)+pathOf('M-33 6H33V13H-33Z M-32 30H32V35H-32Z',metal)+
    pathOf('M-24-34H24L37-14H-37Z',mint)+[-2,-1,0,1,2].map(i=>{
    const x=i*14.8,u=i*9.6;return pathOf('M'+(u-4.8)+'-34h9.6 L'+(x+7.4)+'-14 q0 16-14.8 0Z',i%2===0?ruby:silk,navy,1.35)
    }).join('')+at(lily(light),0,21,0,.39)+glint(20,-33,6));
add('Diary',at(pathOf('M-26-34H24Q31-34 31-27V31H-24Q-32 31-32 24V-26Q-32-34-26-34Z',teal)+
    pathOf('M-27 22H30L31 32H-26Q-35 27-27 22Z',silk)+line('M-20-32V20M-13-26H25V15H-13Z',metal,1.4)+
    pathOf('M9 24H18V39L14 35 9 39Z',ruby)+at(feather(light),4,-5,0,.51)+glint(21,-20,5),0,-1,-10));
// 四件常驻信物，可带走其中一件。
add('Pin',at(pair(wing(light)),0,-6,0,.94)+pair(pathOf('M0 6 Q-9 17-16 35 L-8 32-6 39 4 13Z',mint))+
    shield(21,teal)+gem(0,0,1.17,blue)+flares);
add('Chime',pathOf('M-31 10Q-23 6-21-13Q-17-28-4-28L0-37 5-28Q23-23 22-6Q22 5 31 10L32 15H-32Z',gold)+
    pathOf('M-21-12Q0-17 21-12L23 0Q0-4-23 1Z',teal)+dotted(9,10)+gem(0,-7,.81)+
    pathOf('M-31 14Q0 8 31 14Q38 22 21 24H-21Q-37 21-31 14Z',light)+
    circle(0,24,7,ruby,oak)+at(knot,0,-23,0,.9)+glint(-21,-15,5)+glint(24,13,4));
add('Plume',at(feather(blue),-6,0,-21,.9)+at(feather(mint),4,2,9,.96)+at(knot,-20,24,-7,.82)+gem(-20,24,.52)+flares);
add('Compass',at(pair(wing(iris)),0,12,0,1.14)+shield(29,teal)+dotted(21,12)+
    at(pathOf('M0-32L8 4-3 1-8-5Z',light)+pathOf('M0 32L-8-4 4-3 8 4Z',ruby),0,0,30)+circle(0,0,6,metal,oak)+glint(0,0,5)+flares);
function pinion(tone,accent){
    return pair(pathOf('M-2-6 C-10-30-23-25-40-33 C-39-22-33-17-31-15 L-36-17 Q-30-7-24-6 L-30-6 Q-25 5-6 8Z',tone)+
        pathOf('M-34-28L-10-11-14-17 L-6-7-6-2-25-15-18-14Z',light,oak,.6)+
        pathOf('M-5 6Q-9 16-31 10 Q-22 20-13 20L-18 23Q-11 26-2 17Z',accent,navy,1.4))+
        gem(0,2,.92,tone)+at(flake(light),0,27,0,.32)+flares;
}
add('Dusk',pinion(ruby,gold));
add('Lilac',pinion(iris,mint));
add('Frost',pinion(blue,light));
// 同一套徽章在委托簿、世界路标、进度条和成就印记中使用。
add('Letter',at(pair(wing(mint)),0,-8,0,1.11)+
    pathOf('M-30-18H30V26H-30Z',light)+pathOf('M-29 25L0-1 29 25Z',silk,brass,1)+
    pathOf('M-30-18L0 10 30-18Z',silk)+line('M-27-17L0 7 27-17',cream,2)+circle(0,6,8,ruby,oak)+glint(0,6,6)+glint(32,-24,5));
add('Peal',at(cells[4].art,-3,1,14,.82)+line('M27-22Q39-15 35-3M-27-25Q-37-22-37-11',metal,3.6)+glint(27,-27,4));
add('Parade',at(pathOf('M-23-20V37H-29V-20Z',metal)+gem(-26,-27,.72,gold)+
    pathOf('M-22-26Q0-38 18-24L35-21 25-10 34 4Q18 9 4 2Q-9-4-22 3Z',ruby)+line('M-17-22Q1-29 16-20L25-19M-17-2Q-6-9 12-1Q19 3 25 1',light,2.7)+
    at(lily(light),3,-14,0,.36),2,0,10)+glint(29,10,6));
add('Firefly',pair(pathOf('M-3-1C-18-37-44-30-35-12 Q-30 0-9 2 C-44-3-27 28-16 17Q-6 10-3-1Z',mint)+
    line('M-29-20Q-19-18-8-6M-22 8L-11 4'))+pathOf('M0-15Q21 4 0 29Q-21 4 0-15Z',gold)+glint(0,6,13)+flares);
add('Updraft',spokes(3,at(pathOf('M-2-20C-28-43-41-7-13 2Q-29-16-11-20Q3-14 6-8Q-4-9-5-3Q9 1 15-7Q14-14-2-20Z',mint),0,-3,0,.94))+
    at(flake(light),0,0,0,.57)+gem(0,0,.68)+flares);
add('Blossom',at(pair(wing(leaf)),0,18,0,1.11)+at(lily(silk),0,-5,12,1)+glint(1,-7,7)+glint(20,-24,5));
add('Fall',at(shield(36,teal),0,21,0,1,.41)+at(dotted(25,12),0,21,0,1,.41)+
    pathOf('M0-35L14-15 6-14 6-1 23-11 0 20-23-11-6-1-6-14-14-15Z',metal)+gem(0,-15,.88,iris)+pair(line('M22-26L26-19V-13',water,2.9))+glint(0,22,6));
add('Gate',pair(pathOf('M-36 31L-29 22-30-21-23-34-15-22-8 24-3 31Z',teal)+
    pathOf('M-33 12L-15 8-9 22-31 23Z',metal)+line('M-24-18L-21 3',water,3)+gem(-23,-9,.5,blue))+
    pathOf('M-28-22Q0-38 28-22L20-12Q0-20-20-12Z',metal)+gem(0,-22,.71,iris)+glint(0,6,12));
add('Crystal',pair(pathOf('M-33 14L-32-18-15-7-6 19-11 27Z',blue)+
    pathOf('M-31-15L-17 2-13 23-25 8Z',light,navy,.88))+
    pathOf('M0-38L18-14 12 17 0 32-13 17-19-11Z',iris)+
    pathOf('M0-36L5-12 0 27-10-7Z',light,navy,1)+pair(line('M-32 25L-19 31-5 30',metal,4))+glint(8,-13,9));
add('Post',pathOf('M-5 12H6V35H-5Z',metal)+pathOf('M-32-11 Q-30-37-4-32 L20-30 Q32-29 32-10 V20H-32Z',ruby)+
    pathOf('M7-11Q10-31 24-29Q39-24 35-11V20H7Z',sand)+pathOf('M-28-8H3V-1H-28Z',teal)+
    line('M-27 14H2',metal,2)+glint(-12,6,5)+pathOf('M19 4L20-34 39-30 32-25 39-17 20-22',metal));
add('Breeze',pinion(mint,blue));
add('Grape',at(pair(wing(leaf)),0,-9,0,1.1)+[[-13,-6],[0,-8],[14,-6],[-7,6],[8,6],[1,19]].map(([x,y])=>circle(x,y,10,iris,navy,1.3)+glint(x-3,y-4,3)).join('')+flares);
add('Perfect',shield(34,teal)+dotted(26,15)+pathOf('M-21 0L-14-7-4 2 21-19 25-14-3 18Z',light)+flares);
add('Closed',line('M-16-4V-13 C-16-38 16-38 16-13V-4',navy,13)+line('M-16-4V-13 C-16-38 16-38 16-13V-4',metal,9)+
    pathOf('M-27-4Q0-12 27-4V23Q0 43-27 23Z',teal)+gem(0,12,1.04,gold)+flares);
// 每瓣象征一项地区委托，与游戏中九章花冠的流光、星蕊和蔷薇色羽片呼应。
const rose=gradient('rose',['fff7dd','ffbfc4','d95379','651d41']);
const wine=gradient('wine',['ca476e','782142','451f3a']);
const medal=spokes(9,pathOf('M-2 1 Q-9-10-4-18 L0-22 4-18 Q9-10 2 1Z',rose,metal,1.25)+
    line('M0-3V-13',vellum,1.05));
add('Laureate',at(pinion(rose,wine),0,-2,0,1.06)+at(shield(17,wine),0,1)+
    at(medal,0,1,0,.78)+glint(0,1,8)+glint(-31,-25,4)+glint(26,-19,3));

async function render(){
    const svg='<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512" width="2048" height="2048" stroke-linecap="round" stroke-linejoin="round"><defs>'+
        Object.values(paint).join('')+'</defs>'+cells.map((p,k)=>at(p.art,56+100*(k%5),56+100*Math.floor(k/5))).join('')+'</svg>';
    const target=path.join(base,'Assets/Art/Presentation/Resources/Festival.png');
    await sharp(Buffer.from(svg)).png({compressionLevel:9}).toFile(target);
    fs.writeFileSync(path.join(base,'Assets/Scripts/Journey/FestivalArt.cs'),
        '// 枚举顺序来自 Tools/Interface/festival.cjs，游戏内徽章及路标共用。\n'+
        'public enum FestivalArt\n{\n    '+cells.map(x=>x.id).join(',\n    ')+'\n}\n');
    console.log('已绘制 '+cells.length+' 个图章');
}
render().catch(e=>{console.error(e);process.exitCode=1;});

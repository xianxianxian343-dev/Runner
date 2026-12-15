/*
 * 风起蒙德 · 星风纹章工坊
 * 运行位置独立。使用 node windprint.cjs 和 sharp 生成 2 倍像素图集与匹配的 UGUI 坐标。
 * 字标、金线、叶片和图标全部在下方用 SVG 路径绘制，运行游戏无需安装绘图工具。
 */
const fs = require("node:fs");
const path = require("node:path");
const sharp = require("sharp");
const root = path.resolve(__dirname, "../..");
const art = path.join(root, "Assets/Art/Presentation/Resources");
const code = path.join(root, "Assets/Scripts/Presentation/WindAtlas.cs");
const parts = [];
const add = (id, w, h, content, split = [0,0,0,0]) => parts.push({id,w,h,content,split});
const g = (x,y,body,transform = "",other = "") =>
    '<g transform="translate('+ x +' '+ y +') '+ transform +'" '+other+'>'+body+'</g>';
const mirrored = (body, x=0,y=0) => g(x,y,body)+g(x,y,body,'scale(-1 1)');
const cardinal = (body,n=4) => Array.from({length:n},(_,i)=>g(0,0,body,'rotate('+ (i*360/n) +')')).join('');
const star = (x,y,s,paint="#fff",ratio=1) => g(x,y,
    '<path d="M0-10 Q1 -1 9 0 Q1 1 0 10 Q-1 1 -9 0 Q-1 -1 0-10Z" fill="'+paint+'"/>',
    'scale('+s/10+' '+s*ratio/10+')');
const spark = (x,y,s,paint="#fff",ratio=1) => g(x,y,
    '<path d="M0 -10 L8 0 L0 10 L-8 0 Z" fill="'+paint+'"/>',
    'scale('+s/10+' '+s*ratio/10+')');
const tint = (id,stops,horizontal=false) =>
    '<linearGradient id="'+id+'" x1="0%" x2="'+(horizontal?'100':'0')+'%" y1="0%" y2="'+(horizontal?'0':'100')+'%">'+
    stops.map(([p,c,o])=>'<stop offset="'+p+'%" stop-color="#'+c+'" stop-opacity="'+(o??1)+'"/>').join('')+'</linearGradient>';
const definitions =
    tint('porcelain',[[0,'ffffff'],[34,'fffdf1'],[66,'fff6d5'],[100,'ffdf96']])+
    tint('bronze',[[0,'c79b58'],[50,'ab7644'],[100,'68412d']])+
    tint('gilt',[[0,'fffce6'],[24,'ffe9a9'],[56,'e9b974'],[85,'ffd579'],[100,'fff6d2']])+
    tint('vellum',[[0,'fff8eb'],[9,'fcf6eb'],[46,'f9f2e5'],[95,'f0e7d6'],[100,'ebdfca']])+
    tint('enamel',[[0,'405a73'],[40,'2b425b'],[100,'243449']])+
    tint('moss',[[0,'469e9d'],[60,'2b807e'],[100,'245c68']])+
    tint('turquoise',[[0,'b5ffef'],[32,'85f1d8'],[80,'35bfb8'],[100,'077f99']])+
    tint('myst',[[0,'102a42',0],[18,'193450',.76],[47,'1c3752',.90],[78,'17354f',.81],[100,'15334f',0]],true)+
    tint('veil',[[0,'0f2442',0],[30,'11273c',.55],[68,'0e1f35',.70],[100,'17395e',0]],true)+
    '<radialGradient id="sun"><stop stop-color="#fffef9"/><stop offset=".20" stop-color="#fff2b9" stop-opacity=".56"/><stop offset="1" stop-color="#ffce58" stop-opacity="0"/></radialGradient>';


// 字标。四字的撇捺以同一条上扬弧线收笔，「起」的走之延伸到下一字底下。
const wind =
    "M26 26 Q37 27 48 34 C44 86 45 111 7 148 L10 141 L0 149 C27 106 33 60 26 26Z "+
    "M34 32 Q69 29 97 19 L106 12 Q119 16 129 27 L125 29 L121 35 C115 68 117 99 133 115 Q137 117 145 84 Q146 110 153 132 C156 147 149 150 137 142 Q91 114 104 29 Q76 35 46 43Z "+
    "M82 41 Q96 42 100 54 L93 60 Q77 102 37 127 L43 119 L32 124 Q71 89 82 41Z "+
    "M49 60 Q99 79 102 110 L97 109 L93 113 Q86 114 79 99 Q66 80 49 60Z";
const rise =
    "M9 37 Q23 38 53 28 L62 21 L76 30 Q74 35 58 36 L20 46 Q13 45 9 37Z "+
    "M31 10 Q41 9 53 16 L49 26 L48 56 L35 62 L36 23Z "+
    "M4 65 Q21 64 60 51 L70 45 L83 54 Q76 60 53 63 L16 74 Q8 73 4 65Z "+
    "M34 68 L50 63 Q48 88 49 109 L34 110 Q38 91 34 68Z "+
    "M41 88 L63 78 L67 74 L78 83 Q71 88 43 95Z "+
    "M13 82 Q27 81 33 90 Q22 122 0 136 Q14 107 13 82Z "+
    "M17 104 C33 96 63 122 94 123 C132 125 175 106 207 112 C167 116 141 139 100 141 C69 142 40 111 17 109Z "+
    "M77 24 L117 14 L126 7 L145 19 L137 26 L126 52 L109 56 L117 24 L87 33Z "+
    "M78 50 L93 53 L120 44 L135 52 L130 55 L95 61 L93 87 C93 97 120 90 126 86 C132 84 135 71 140 60 Q141 76 149 88 C150 102 104 110 86 103 C73 98 86 66 78 50Z";
const dream =
    "M9 20 Q31 20 118 8 L127 1 L145 12 Q126 14 88 17 L18 28Z "+
    "M32 1 Q42 -1 52 4 L54 33 L41 33 Q40 16 32 1Z "+
    "M92 0 Q104 0 111 5 L93 27 L84 27 Q92 11 92 0Z "+
    "M16 32 Q25 39 22 54 Q18 65 8 60 C0 53 14 47 16 32Z "+
    "M18 39 L124 27 L132 21 L151 34 Q137 40 120 52 L125 34 L22 47Z "+
    "M35 51 L101 42 L108 37 L119 47 L113 49 L42 57Z "+
    "M11 67 Q48 66 121 54 L131 48 L149 59 Q90 62 21 74Z "+
    "M57 66 L78 66 Q59 85 13 93 Q41 81 57 66Z "+
    "M63 74 Q92 82 89 120 Q89 146 67 152 Q62 142 43 133 Q70 138 72 128 Q80 95 58 76Z "+
    "M63 82 L72 90 Q44 108 6 114 Q44 99 63 82Z "+
    "M70 100 L78 107 Q41 134 -2 140 Q40 123 70 100Z "+
    "M112 65 L130 77 Q114 83 92 89 L82 89 Q106 75 112 65Z "+
    "M86 83 Q117 110 157 117 L142 128 Q116 132 84 89Z";
const virtue =
    "M28 3 Q39 4 44 13 Q27 31 3 40 Q21 23 28 3Z "+
    "M28 38 Q41 37 45 48 L28 63 L0 79 Q19 58 28 38Z "+
    "M19 65 L32 57 L32 124 Q31 143 24 148 Q18 145 16 131 Q22 90 19 65Z "+
    "M46 24 Q82 23 124 12 L132 6 L147 16 Q116 20 57 31Z "+
    "M78 0 L100 3 L96 12 L87 47 L74 48 Q84 22 78 0Z "+
    "M47 41 L61 43 L65 73 L53 75Z "+
    "M56 44 L122 34 L129 28 L146 38 Q138 46 132 65 L118 67 L123 41 L60 50Z "+
    "M71 47 L83 45 L85 66 L74 67Z M96 43 L108 42 L105 65 L94 66Z "+
    "M59 66 L125 58 L134 65 L58 72Z "+
    "M37 86 Q89 81 130 73 L139 66 L153 77 Q107 81 45 92Z "+
    "M57 97 C58 113 57 122 46 127 Q39 129 38 120Z "+
    "M64 101 Q75 104 78 112 Q79 130 108 122 Q115 120 116 102 Q120 122 128 124 Q135 131 119 136 Q67 149 67 120Z "+
    "M84 91 Q113 94 106 110 Q101 116 96 110Z "+
    "M121 88 Q149 93 151 109 Q145 119 137 109Z";
const signature = [wind,rise,dream,virtue].map((d,i)=>
    g(i*151,11-i*3,`<path d="${d}"/>`)).join('');
const logo = g(41,6,
    g(1,8,signature,'','fill="#132841" fill-opacity=".74" stroke="#163350" stroke-width="5" stroke-opacity=".35" stroke-linejoin="round"')+
    g(0,4,signature,'','fill="url(#bronze)"')+
    g(0,2,signature,'','fill="url(#gilt)"')+
    g(0,0,signature,'','fill="url(#porcelain)" stroke="#fffae9" stroke-width=".34" stroke-linejoin="round"'),
    'skewX(-5)');
add('Wordmark',674,190,logo+
    '<path fill="url(#gilt)" d="M85 182 C296 189 516 154 657 144 C507 165 309 199 85 182Z"/>'+
    '<path fill="url(#porcelain)" d="M329 185 Q525 160 634 154 Q479 173 329 185Z"/>'+
    star(20,69,12,'url(#gilt)',1.28)+star(32,46,4)+star(649,94,9)+star(623,149,12)+spark(604,154,3)+spark(655,142,4));


// 冠徽的三对羽片顶端弯出叶尖，内圈留出四芒星和可独立旋转的罗盘。
const plume = `<path fill="url(#gilt)" d="M6 27C25 21 18 -5 37 -19C58 -33 76 -21 98 -34
 C83 -9 48 -29 34 -3 C42 -10 54 -10 64 -10 Q43 -5 32 6 Q21 25 6 27Z"/>
 <path fill="url(#porcelain)" d="M8 18C22 -3 18 -24 48 -33 Q57 -36 70 -34 C30 -32 37 -17 24 -5Z"/>
 <path fill="url(#porcelain)" d="M16 26 Q47 -7 75 -6 C69 3 51 1 42 12 Q27 25 16 26Z"/>
 <path fill="url(#gilt)" d="M34 22 Q50 8 63 9Q55 20 34 22 M67 -14 Q82 -17 93 -24 Q85 -14 67 -14Z"/>
 <path fill="none" stroke="url(#gilt)" stroke-width="1.6" d="M4 31 Q46 25 70 8 M5 19 A20 20 0 0 0 8 -19"/>`;
const badge = mirrored(plume)+
    `<path fill="url(#gilt)" d="M0 -32 Q1 0 18 0 Q2 4 0 29 Q-2 4 -18 0 Q-1 0 0 -32Z"/>
    <path fill="white" d="M0 -12 Q2 0 8 0 Q2 0 0 12 Q-2 0 -8 0 Q-2 0 0 -12Z"/>`+
    spark(0,-40,5,'url(#gilt)')+spark(0,37,5,'url(#gilt)')+spark(8,33,2)+spark(-8,33,2);
add("Crest",208,100,g(104,49,badge));

// 英文副标同样使用自绘衬线大写，避免安装字体的差异改变字间距。
const capitals = {
 M:"M0 25V24H3V1H0V0H8L15 18L22 0H29V1H26V24H29V25H19V24H22V4L14 25H13L5 4V24H8V25Z",
 O:"M12 0C27 0 27 25 12 25C-3 25 -3 0 12 0Z M12 1.5C2 1.5 2 23.5 12 23.5C22 23.5 22 1.5 12 1.5Z",
 N:"M0 25V24H3V1H0V0H7L21 18V1H18V0H26V1H23V25H22L5 4V24H8V25Z",
 D:"M0 0H11C30 0 30 25 11 25H0V24H3V1H0Z M7 1.5V23.5H11C24 23.5 24 1.5 11 1.5Z",
 S:"M15 1V7H14Q13 1.5 8 1.5C2 1.5 0 7 9 10C22 15 16 25 8 25Q3 25 0 23V17H1Q2 23.5 8 23.5C14 23.5 16 17.5 8 14C-4 9 0 0 8 0Q12 0 15 1Z",
 T:"M0 0H21V6H20Q20 1.5 16 1.5H12.5V24H16V25H5V24H8.5V1.5H5Q1 1.5 1 6H0Z",
 A:"M0 25V24H2L12 0H13L23 24H26V25H16V24H19L16 16H7L4 24H7V25Z M8 14.5H15.5L11.5 5Z"
};
const caption = [..."MONDSTADT"].map((c,i)=>g([4,47,86,127,167,199,232,273,310][i],4,
     `<path fill-rule="evenodd" fill="url(#porcelain)" d="${capitals[c]}"/>`)).join('');
add("City",336,34,caption);


// 金属压边主按钮。中间是可伸长的素色带，卷叶和嵌玉固定在左右两端。
const shell = "M47 6H303 C302 15 309 20 318 20 Q320 37 343 48 Q320 59 318 76 C309 76 302 81 303 90 H47 C48 81 41 76 32 76 Q30 59 7 48 Q30 37 32 20 C41 20 48 15 47 6Z";
const finial = `<path fill="none" stroke="#a97538" stroke-width="1.5" d="M-38 4 H-126 Q-127 19 -139 19 Q-142 33 -159 42 Q-142 51 -139 65 Q-127 65 -126 80 H-38"/>
<path fill="#bd9556" d="M-58 4 Q-98 5 -113 21 C-114 23 -122 26 -128 23 C-119 21 -115 19 -108 14 C-93 6 -77 5 -58 4Z M-58 80 Q-98 79 -113 63 C-114 61 -122 58 -128 61 C-119 63 -115 65 -108 70 C-93 78 -77 79 -58 80Z"/>
<path fill="url(#bronze)" d="M-117 20 Q-112 37 -92 42 Q-112 47 -117 64 Q-122 47 -142 42 Q-122 37 -117 20Z"/>
<path fill="url(#turquoise)" d="M-117 26 Q-112 39 -101 42 Q-112 45 -117 58 Q-122 45 -133 42 Q-122 39 -117 26Z"/>
<path fill="#ffffff" d="M-117 27 L-117 42 L-131 42 Q-121 39 -117 27Z"/>`+
    star(-117,42,7,'white')+spark(-91,42,3,'#bd9556')+spark(-148,42,3,'#bd9556');
add("Depart",350,104,
    `<path d="${shell}" fill="#091d31" stroke="#152945" stroke-width="6" opacity=".51" transform="translate(0 6)"/>
    <path d="${shell}" fill="url(#bronze)" stroke="#7c5437" stroke-width="3" transform="translate(0 3)"/>
    <path d="${shell}" fill="url(#gilt)" stroke="#fff7dc" stroke-width="3"/>
    <path d="${shell}" fill="url(#porcelain)" transform="translate(8 3) scale(.954 .94)" />
    <path d="M136 10H214 M136 86H214" stroke="#a97538" stroke-width="1.5"/>`+mirrored(finial,175,6),[122,0,122,0]);
const capsule = 'M23 5H217Q220 18 234 22V52Q220 56 217 69H23Q20 56 6 52V22Q20 18 23 5Z';
function insetButton(base,edge,mark) {
    return `<path d="${capsule}" fill="#0f233d" opacity=".35" transform="translate(0 4)"/>
    <path d="${capsule}" fill="${base}" stroke="${edge}" stroke-width="2"/>
    <path d="${capsule}" fill="none" stroke="${mark}" opacity=".7" stroke-width="1.3" transform="translate(5 4) scale(.9583 .892)" />`+
    mirrored(spark(91,0,5,mark)+spark(81,0,2,mark),120,37);
}
add("Action",240,80,insetButton("url(#enamel)","#ffd998","url(#porcelain)"),[47,0,47,0]);
add("Confirm",240,80,insetButton("url(#moss)","#cba364","url(#porcelain)"),[47,0,47,0]);

// 旅行手记的折角、烫金书口和水印。窄窗与宽窗复用同样的拐角。
const leafCorner= `<path fill="url(#bronze)" d="M22 46 L22 24 L44 24 Q28 28 22 46Z M33 42 Q35 34 55 27 L49 34 L82 28 C74 38 49 35 43 40 L46 34 Q39 37 33 42Z M42 33 Q34 35 27 55 L34 49 L28 82 C38 74 35 49 40 43 L34 46 Q37 39 42 33Z"/>
 <path fill="#bf9b65" d="M56 54 Q54 46 63 42 Q60 47 60 54 Q60 61 52 61 Q41 60 43 50 Q46 45 51 50 Q42 46 48 55 Q55 61 56 54 M77 37Q48 40 39 76Q39 43 77 37Z"/>`+spark(25,25,8,"url(#gilt)")+
    spark(40,40,3,"#bd9758");
function corners(body,w,h) {
    return g(0,0,body)+g(w,0,body,"scale(-1 1)")+g(0,h,body,"scale(1 -1)")+g(w,h,body,"scale(-1 -1)");
}
const paper = "M36 7H184 Q184 15 192 15H205V28 Q205 36 213 36V184 Q205 184 205 192V205H192 Q184 205 184 213H36 Q36 205 28 205H15V192Q15 184 7 184V36Q15 36 15 28V15H28Q36 15 36 7Z";
add("Paper",220,220,
    `<path d="${paper}" fill="#08172a" stroke="#08172a" stroke-width="7" opacity=".4" transform="translate(0 3)"/>
     <path d="${paper}" fill="#324b61" stroke="url(#gilt)" stroke-width="2.5"/>
     <path d="${paper}" fill="url(#vellum)" stroke="#d0c0a5" stroke-width="2" transform="translate(6 6) scale(.94545)"/>
     <path d="${paper}" fill="none" stroke="#bb985b" stroke-width="1.4" transform="translate(12 12) scale(.8909)"/>
     <path d="${paper}" fill="none" stroke="#fef9ed" stroke-width="2" transform="translate(16 16) scale(.8545)"/>`+
     corners(leafCorner,220,220),[87,87,87,87]);
const inkBody = "M29 4H139Q140 27 164 29V139Q140 141 139 164H29Q28 141 4 139V29Q28 27 29 4Z";
add("Insert",168,168,
 `<path d="${inkBody}" fill="url(#enamel)" stroke="#142738" stroke-width="2"/>
  <path d="${inkBody}" fill="none" stroke="url(#gilt)" stroke-width="2.3" transform="translate(3 3) scale(.9643)"/>
  <path d="${inkBody}" fill="none" stroke="#f6dfb3" stroke-width="1.25" opacity=".48" transform="translate(8 8) scale(.90476)"/>`+
  corners(`<path fill="url(#gilt)" d="M43 12 Q41 39 12 43L26 44L22 50Q39 41 50 22L44 26Z M14 47L20 52L14 65Z M47 14L52 20L65 14Z"/>`+
    star(31,31,7,"#fff5d8"),168,168), [70,70,70,70]);
add('Key',58,52,
  `<rect x="2" y="4" width="54" height="46" rx="8" fill="#141d34" opacity=".57"/>
   <rect x="2" y="2" width="54" height="46" rx="8" fill="#c7bba2" stroke="#493e39" stroke-width=".8"/>
   <rect x="2" y="2" width="54" height="42" rx="8" fill="url(#vellum)" stroke="white" stroke-width="1.7"/>
   <rect x="5" y="5" width="48" height="36" rx="6" stroke="#d5c2a1" fill="none" stroke-width="1.4"/>`,[13,13,13,13]);
add('InsetField',112,68,
  `<rect x="2" y="2" width="108" height="64" rx="6" fill="#fffefa" stroke="#c3aa83" stroke-width="1.75"/>
   <path d="M7 60V7H105" fill="none" stroke="#f6f0e5" stroke-width="6" stroke-linejoin="round"/>`+
  corners(spark(10,10,3,"#cfb387"),112,68),[16,16,16,16]);


// 蓝绸折角书签。光源来自左上，顶端部分延伸到屏幕之外。
add("Ribbon",86,148,
  `<path fill="#142838" opacity=".42" d="M4 1H82V119L43 147L4 119Z"/>
   <path fill="url(#enamel)" stroke="url(#gilt)" stroke-width="2.5" d="M5 -1H81V115L43 141L5 115Z"/>
   <path fill="#51c2bd" opacity=".16" d="M8 7H78V111L43 135L8 111Z"/>
   <path fill="none" stroke="#ffeca9" stroke-width="1.1" opacity=".72" d="M10 0V112L43 134L76 112V0"/>
   <path fill="#89fff3" d="M17 106L31 114L43 111L55 114L69 106L43 127Z" opacity=".27"/>
   <path fill="#9ee6df" opacity=".11" d="M12 0H74V24L12 78Z"/>`+
   spark(43,120,7,"url(#gilt)")+spark(43,120,3,"#aae5d9")+
   spark(33,119,2,"#efc36c")+spark(53,119,2,"#efc36c"));
const nameTab = "M33 9H375L400 38L375 67H33L8 38Z";
add("Silk",408,78,
    `<path d="${nameTab}" fill="url(#myst)" transform="translate(0 3)" />
     <path d="${nameTab}" fill="url(#enamel)" opacity=".83"/>
     <path fill="url(#gilt)" d="M41 6H367L373 10H35Z M41 70H367L373 66H35Z"/>`+
    mirrored(`<path fill="#fff4ce" d="M-160 7H-186L-203 38L-186 69H-160L-181 65L-198 38L-181 11Z"/>
      <path fill="#e5c487" d="M-160 13L-179 15L-191 38L-179 61L-160 63L-176 57L-186 38L-176 19Z"/>
      <path fill="#70cbbb" d="M-170 20L-155 38L-170 56L-179 38Z"/>`+star(-169,38,10,"url(#porcelain)",1.4),204,0),
    [80,0,80,0]);
// 水平饰条留给 HUD 区域名和短提示，宽度变化时中心文字不会压住两端金饰。
add("RibbonGlow",260,68,`<rect width="260" height="68" fill="url(#myst)"/>
  <path fill="url(#gilt)" opacity=".7" d="M4 3L58 1H202L256 3L202 4H58Z M4 65L58 67H202L256 65L202 64H58Z"/>`+
  star(25,34,8,"url(#gilt)")+star(235,34,8,"url(#gilt)"), [50,0,50,0]);
add("Shade",160,72,`<rect width="160" height="72" fill="url(#veil)"/>`,[54,0,54,0]);
add("Stream",228,84,
  `<defs>${tint("river",[[0,"15314b",.86],[54,"10263c",.79],[100,"071922",0]],true)}</defs>
   <path fill="url(#river)" d="M2 4H222L214 19L204 25L214 28L171 80H2Z"/>
   <path fill="url(#gilt)" opacity=".79" d="M2 2H150L220 4L150 5H2Z M2 79H138L188 80L138 82H2Z"/>`,[28,0,116,0]);

// 菱形花窗和平面罗盘，分别用作换装箭头、设置关闭按钮与飞行按键。
add("Floret",94,94,
   `<path fill="#0c213b" opacity=".43" d="M47 6Q57 30 91 50Q57 70 47 94Q37 70 3 50Q37 30 47 6Z"/>
    <path fill="url(#enamel)" stroke="url(#gilt)" stroke-width="2.5" d="M47 3Q57 27 91 47Q57 67 47 91Q37 67 3 47Q37 27 47 3Z"/>
    <path fill="none" stroke="#ade4db" opacity=".62" stroke-width="1.3" d="M47 14Q59 32 80 47Q59 62 47 80Q35 62 14 47Q35 32 47 14Z"/>`+
    spark(47,13,5,"#fff4c9")+spark(47,81,5,"#fff4c9"));
add("Jewel",96,96,
   `<circle cx="48" cy="50" r="44" fill="#10253e" opacity=".49"/>
    <circle cx="48" cy="47" r="43" fill="url(#enamel)" stroke="url(#gilt)" stroke-width="2.5"/>
    <circle cx="48" cy="47" r="37.5" fill="none" stroke="#ffdfac" stroke-width="1.2" opacity=".62"/>
    <path opacity=".09" fill="#b8f4e6" d="M11 56A38 38 0 0 1 75 21L19 71Z"/>`+
    g(48,47,cardinal(spark(0,39,5,"url(#gilt)"))));
add("Halo",148,148,
   `<circle cx="74" cy="76" r="63" fill="#122039" opacity=".51"/>
    <circle cx="74" cy="74" r="62" fill="url(#enamel)" stroke="url(#gilt)" stroke-width="2"/>
    <circle cx="74" cy="74" r="58" fill="none" stroke="#fff8e6" stroke-width="1" opacity=".46"/>
    <circle cx="74" cy="74" r="46" fill="none" stroke="#efdda7" stroke-width="1.6"/>
    <circle cx="74" cy="74" r="44" fill="#2f5467"/>`+
    g(74,74,cardinal(`<path fill="url(#gilt)" d="M-45 -45 Q-16 -65 0 -65 Q16 -65 45 -45 Q20 -61 0 -60 Q-20 -61 -45 -45Z M-13 -68 Q0 -64 13 -68 L0 -60Z"/>`+
    spark(0,-64,9,"url(#gilt)")+spark(0,-64,4,"#2c6576")+star(0,-64,2))));
add("Sunbeam",84,84,'<circle cx="42" cy="42" r="42" fill="url(#sun)"/>'+star(42,42,25)+star(42,42,39,"#fff6d7",.08));
add("Fleur",20,26,star(10,13,10,"white",1.25));
const ruleEnd = `<path fill="white" d="M0 -1H125L149 0L125 1H0Z M47 8Q95 7 104 0Q95 7 82 8Z M62 -6Q107 -1 122 -8Q104 2 62 -6Z"/>`+
    spark(139,0,5)+spark(150,0,3);
add("Rule",312,30,mirrored(ruleEnd,156,15));
add("Fold",160,30,`<path fill="white" d="M8 15H85L157 13L132 16L151 18L72 17H8Z"/>`+spark(7,16,6)+spark(18,16,3)+
    star(43,16,7)+spark(34,16,2)+spark(52,16,2));


// 双层星图，摆在旅行者肖像背后。旋转外圈时保留中心开孔，避免与五官争夺注意力。
const direction = `<path fill="white" d="M0 -149L-10 -112L0 -118L10 -112Z M0 -99L-6 -82L0 -85L6 -82Z"/>
    <path fill="none" stroke="white" stroke-width="1.1" d="M0 -137L-35 -92L0 -78L35 -92Z"/>`;
const quadrant = `<path fill="none" stroke="white" stroke-width="1.2" d="M8 -127 A129 129 0 0 1 127 -8 M19 -120 Q35 -74 86 -87 Q74 -35 120 -19 M10 -109 Q54 -134 84 -84 Q134 -54 109 -10 M23 -103 Q75 -117 80 -80 Q117 -75 103 -23"/>
    <path fill="white" d="M29 -96 Q78 -94 80 -80 Q94 -78 96 -29Q90 -72 70 -70Q72 -90 29 -96Z"/>`+
    star(92,-92,7)+spark(42,-114,4)+spark(114,-42,4);
const stars = Array.from({length:64},(_,i)=>g(0,0,
    `<path d="M0 -133 V${i%4===0?-125:-130}" stroke="white" stroke-width="1.1"/>`,
    'rotate('+(i*360/64)+')')).join('');
add("Chart",304,304,g(152,152,
    `<circle r="136" stroke="white" stroke-width="1.3" fill="none"/>
     <circle r="114" stroke="white" stroke-width="2" fill="none"/>
     <circle r="104" stroke="white" stroke-width="1" fill="none"/>
     <circle r="88" stroke="white" stroke-width="2" fill="none"/>`+
     stars+cardinal(direction+quadrant)+g(0,0,cardinal(direction),'rotate(45) scale(.81)')));

// 小图章均以 64 单位为画板。纯白剪影可由控件染色；宝物本身保留金属高光。
const emblem = (name,body)=>add(name,64,64,g(32,32,body,'','fill="white"'));
emblem("Back",`<path d="M-17 -26 Q-6 -9 16 0 Q-6 9 -17 26 L1 0Z"/>
  <path d="M-4 -26 Q19 -12 24 0 Q19 12 -4 26 Q8 13 18 0 Q8 -13 -4 -26Z"/>`);
emblem("Close",`<path d="M-25 -19L-19 -25Q0 -3 0 -7Q2 -4 19 -25L25 -19Q3 -2 7 0Q3 2 25 19L19 25Q1 3 0 7Q-1 3 -19 25L-25 19Q-3 1 -7 0Q-3 -1 -25 -19Z"/>`);
emblem("Pause",mirrored(`<path d="M5 -23L16 -19V19L5 23Z"/>`)+spark(0,-24,4)+spark(0,24,4));
emblem("Gear",cardinal(`<path d="M-4 -26L-3 -30H3L4 -26L8 -20H-8Z"/>`,8)+
    `<circle r="19" stroke="white" stroke-width="6" fill="none"/>
     <circle r="11.5" stroke="white" stroke-width="1.6" fill="none"/>`+star(0,0,9,"white",1.12));
emblem("Guide",mirrored(`<path d="M3 -17Q11 -22 22 -22V13Q11 13 3 18Z"/>
    <path d="M2 22Q17 15 26 18V-16H30V22Q15 20 0 27Z"/>`)+spark(0,22,5));
emblem("Profile",`<path d="M-2 5A14 14 0 0 1 -14 -12 Q-10 -26 1 -25 Q13 -25 15 -12 Q14 3 -2 5Z"/>
    <path d="M-24 18 Q-17 9 -8 8 Q12 3 22 18 Q5 26 -11 22 Q-18 21 -24 18Z"/>
    <path d="M21 -13Q29 -4 19 10Q26 1 21 -13Z M-23 9 Q-30 -4 -19 -14 Q-26 -4 -23 9Z"/>`+star(17,17,8));
emblem("Quit",`<path fill="none" stroke="white" d="M-11 -20 A23 23 0 1 0 11 -20" stroke-width="6.5" stroke-linecap="round"/>
    <path d="M-4 -21H4V2L0 10L-4 2Z"/>`+spark(0,-24,7));
emblem("Mouse",`<rect x="-18" y="-26" width="36" height="52" rx="17" stroke="white" stroke-width="4.8" fill="none"/>
    <rect x="-2.5" y="-19" width="5" height="17" rx="2.5"/>`+
    mirrored(`<path d="M23 -8L31 0L23 8Z"/>`));
emblem("Wheel",`<rect x="-14" y="-19" width="28" height="38" rx="12" stroke="white" stroke-width="4.5" fill="none"/>
    <rect x="-3.5" y="-12" width="7" height="16" rx="3.5"/><path d="M-9 -24L0 -31L9 -24Z M-9 24L0 31L9 24Z"/>`);
emblem("Crown",`<path d="M-28 -15L-13 -6L0 -20L13 -6L28 -15L19 11H-19Z"/>
    <path d="M-18 15H18L19 20Q0 16 -19 20Z"/>`+spark(0,-25,5)+spark(-26,-21,4)+spark(26,-21,4));
emblem("Compass",`<circle r="23" stroke="white" stroke-width="3" fill="none"/>
    <path d="M-13 16L-5 -3L13 -16L5 3ZM-6 8L3 2L-3 -2Z" fill-rule="evenodd"/>`+
    cardinal(spark(0,-25,6)));
emblem("Player",`<path d="M-17 -21L22 0L-17 21L-10 0Z"/>`+spark(-18,0,4));
emblem("Music",`<path fill-rule="evenodd" d="M-26 -8L-15 -8L1 -24V24L-15 8H-26Z M-20 -3V3H-14L-4 11V-11L-14 -3Z"/>
   <path fill="none" stroke="white" stroke-width="4" stroke-linecap="round" d="M9 -10Q18 0 9 10 M16 -17Q33 0 16 17"/>`);
emblem("Lock",`<rect x="-18" y="-5" rx="5" width="36" height="28" fill="none" stroke="white" stroke-width="5"/>
   <path d="M-12 -7V-14 A12 12 0 0 1 12 -14 V-7" stroke="white" stroke-width="5" fill="none"/>`+spark(0,8,9));
emblem("Shield",`<path d="M0 -27 Q11 -21 25 -21 Q26 12 0 28 Q-26 12 -25 -21 Q-11 -21 0 -27Z M0 -21 Q-7 -16 -19 -16Q-18 7 0 21Q18 7 19 -16 Q7 -16 0 -21Z" fill-rule="evenodd"/>
    <path d="M-13 -11Q-4 -18 0 -16 L0 16Q-12 2 -13 -11Z" opacity=".33"/>`+star(0,-2,10,"white",1.4));
emblem("Twins",`<path d="M-12 -17L-22 5L-12 24L-2 5Z" opacity=".68"/>
    <path d="M9 -27L-5 -1L9 22L23 -1Z M9 -17L17 -1L9 12L1 -1Z" fill-rule="evenodd"/>`+star(19,17,8)+star(-17,-20,5));
emblem("Feather",`<path d="M22 -27 Q-11 -25 -16 -2 Q-11 -8 -3 -9 Q-20 -3 -17 16 L12 -14L-14 19Q7 17 10 4 Q5 7 0 6 Q23 -5 22 -27Z"/>
    <path d="M-26 27L-19 15L-15 19L-19 25Z"/>`+star(19,9,6));
emblem("Glide",mirrored(`<path d="M3 9Q9 -14 30 -21 Q29 -14 16 -8 Q25 -11 28 -12Q23 -5 14 -1 Q21 -2 24 -5Q20 5 11 7Q16 7 18 6Q11 15 6 15Z"/>
   <path d="M3 -3Q8 -15 23 -21 Q8 -20 3 -3Z"/>`)+star(0,8,7,"white",2.08));
emblem("Coin",`<circle r="29" fill="url(#bronze)"/>
  <circle cy="-1" r="28" fill="url(#gilt)" stroke="#fff5cd" stroke-width="1"/>
  <circle cy="-1" r="22.5" fill="#e9a53f" stroke="url(#bronze)" stroke-width="2"/>
  <path d="M0 -22A21 21 0 0 1 21 -1L-21 -1A21 21 0 0 1 0 -22Z" fill="#ffbf5c"/>
  <path d="M0 -23L5 -7L22 -1L5 5L0 21L-5 5L-22 -1L-5 -7Z" fill="#b87722"/>
  <path d="M0 -23L6 -7L22 -1L6 5L0 21L-6 5L-22 -1L-6 -7Z" fill="url(#porcelain)"/>
  <path d="M0 -23L0 -1L6 -7Z M22 -1L0 -1L6 5Z M0 -1L0 21L-6 5Z M-22 -1L0 -1L-6 -7Z" fill="#ffdc82"/>`+star(17,-20,7)+star(-15,18,4));
emblem("Gem",`<path d="M0 -29L24 0L0 29L-24 0Z" fill="url(#gilt)" stroke="#88662a" stroke-width="1.3"/>
  <path d="M0 -21L17 0L0 21L-17 0Z" fill="url(#moss)"/> <path d="M0 -21V0L17 0Z M0 0V21L-17 0Z" fill="#4ac5b8"/>`+star(0,0,9,"#fff8e0",1.68));



// 对局专用。记分饰带以金币为装订点；增益只保留织锦的收边，避开路中央。
const scoreEdge = `<path fill="url(#enamel)" fill-opacity=".91"
 d="M43 8H278 Q286 20 302 19 L334 48 L302 77 Q286 76 278 88H43 Q5 84 5 48 Q5 12 43 8Z"/>
 <path fill="none" stroke="url(#gilt)" stroke-width="2" opacity=".94"
 d="M43 8H278Q286 20 302 19L334 48L302 77Q286 76 278 88H43"/>
 <path fill="none" stroke="#ffeece" opacity=".32"
 d="M46 13H276Q283 23 300 24L327 48L300 72Q283 73 276 83H46"/>
 <path fill="#f0cd8e" opacity=".52"
 d="M248 13L290 29L304 28L311 39L297 33L269 29L288 29L248 13 M248 83L290 67L304 68L311 57L297 63L269 67L288 67Z"/>
 <circle cx="49" cy="48" r="44" fill="url(#enamel)" stroke="url(#gilt)" stroke-width="2.4"/>
 <circle cx="49" cy="48" r="39" fill="none" stroke="#b59e7a" stroke-width="1.4"/>
 <path fill="url(#gilt)" d="M67 1Q82 2 95 15L106 19L91 20L100 32Q91 26 87 27Q82 10 67 1Z M67 95Q82 94 95 81L106 77L91 76L100 64Q91 70 87 69Q82 86 67 95Z"/>`;
add("ScoreSash",340,98,scoreEdge+star(310,48,9,"url(#porcelain)")+
    spark(320,48,3,"#ffe3a2")+spark(300,48,3,"#ffe3a2"),[112,0,97,0]);
add("BlessingBar",244,76,
    `<defs>${tint("blessing",[[0,"1f3852",.72],[38,"0e273e",.91],[81,"10233d",.87],[100,"122a43",.09]],true)}</defs>
    <path fill="url(#blessing)" d="M26 8H220L242 31L235 41L239 44L214 68H26Z"/>
    <path fill="#f9db9c" opacity=".63" d="M26 7H197L223 9L193 10H26Z"/>
    <path fill="#ffe3ad" d="M210 57L221 41L229 37L225 44Z M213 14L216 23L230 33Z"/>`+
    star(232,36,6,"url(#gilt)"),[42,0,72,0]);
add("FlightTag",240,94,
    `<path fill="url(#enamel)" fill-opacity=".9" d="M3 47 L19 38 Q34 35 44 11H234 V83H44Q34 59 19 56Z"/>
    <path fill="none" stroke="url(#gilt)" stroke-width="2.3" d="M234 11H44Q34 35 19 38L3 47L19 56Q34 59 44 83H234"/>
    <path fill="none" stroke="#ffe7bd" stroke-width="1.2" opacity=".52" d="M232 16H47 Q37 34 28 38 M232 78H47Q37 60 28 56"/>
    <path fill="#ffe7bd" opacity=".7" d="M36 14L26 32L11 36Z M36 80L26 62L11 58Z"/>`+
    star(28,47,11,"url(#gilt)")+spark(13,47,3,"#fff2cb"),[56,0,18,0]);
add("Mist",218,94,
    `<defs><radialGradient id="mist" cx="50%" cy="50%" r="50%">
    <stop offset="0" stop-color="#0b233f" stop-opacity=".82"/>
    <stop offset=".54" stop-color="#112940" stop-opacity=".64"/>
    <stop offset="1" stop-color="#0d2539" stop-opacity="0"/></radialGradient></defs>
    <rect width="218" height="94" fill="url(#mist)"/>`);
add("Notice",282,68,
    `<defs>${tint("notice",[[0,"324c62",0],[12,"12283f",.86],[50,"102944",.94],[87,"142a47",.88],[100,"283f4f",0]],true)}</defs>
    <path fill="url(#notice)" d="M0 0H282L264 34L282 68H0L18 34Z"/>
    <path fill="url(#gilt)" opacity=".65" d="M12 3L49 1H233L270 3L233 4H49Z M12 65L49 67H233L270 65L233 64H49Z"/>`+
     mirrored(star(110,0,7,"url(#gilt)",1.28)+spark(120,0,3,"#ffeece"),141,34),[49,0,49,0]);

// 以 1080 高度为设计基准，4K 仍能用到完整像素。每个图块四周留出透明安全区，
// 避免降采样时光晕溢到相邻图案中。每次新增图块同时生成 UGUI 的切片参数。
async function bake() {
    const side = 1024, pad = 4;
    let free = [{x:0,y:0,w:side,h:side}];
    const order = [...parts].sort((a,b)=>b.w*b.h - a.w*a.h);
    for (const tile of order) {
        const w = tile.w + pad*2, h = tile.h + pad*2;
        const slot = free.filter(p=>p.w>=w && p.h>=h).sort((a,b) =>
            Math.min(a.w-w,a.h-h)-Math.min(b.w-w,b.h-h) || a.y-b.y || a.x-b.x)[0];
        if (!slot) throw Error("图集空间不足，未放入 "+tile.id);
        const {x,y} = slot;
        tile.x = x+pad; tile.y = y+pad;
        const regions=[];
        for (const p of free) {
            const r=p.x+p.w,b=p.y+p.h;
            if (x+w<=p.x || y+h<=p.y || x>=r || y>=b) { regions.push(p);continue; }
            if (x>p.x) regions.push({...p,w:x-p.x});
            if (x+w<r) regions.push({...p,x:x+w,w:r-x-w});
            if (y>p.y) regions.push({...p,h:y-p.y});
            if (y+h<b) regions.push({...p,y:y+h,h:b-y-h});
        }
        free = regions.filter((p,i)=>!regions.some((q,j)=>i!==j && p.x>=q.x && p.y>=q.y &&
            p.x+p.w<=q.x+q.w && p.y+p.h<=q.y+q.h && (p.w<q.w || p.h<q.h || i>j)));
    }
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${side*2}" height="${side*2}" viewBox="0 0 ${side} ${side}">
        <defs>${definitions}</defs>${parts.map(p=>g(p.x,p.y,p.content)).join('')}</svg>`;
    const source = `// 此文件由 Tools/Interface/windprint.cjs 生成，图案与九宫边界请在原稿中修改。
using UnityEngine;
using UnityEngine.UI;

public enum WindPrint
{
    ${parts.map(p=>p.id).join(',\n    ')}
}

public static class WindAtlas
{
    private readonly struct Sheet
    {
        public readonly Rect uv;
        public readonly Vector4 border;
        public Sheet(int x,int y,int w,int h,int l=0,int b=0,int r=0,int t=0)
        {
            // SVG 从左上角计数，Unity 从左下角计数。
            uv = new Rect(x*2,(${side}-y-h)*2,w*2,h*2);
            border = new Vector4(l,b,r,t)*2;
        }
    }

    private static readonly Sheet[] Data =
    {
        ${parts.map(p=>'new Sheet('+[p.x,p.y,p.w,p.h,...(p.split.some(n=>n)? p.split:[])].join(',')+'), // '+p.id).join('\n        ')}
    };
    private static readonly Sprite[] Frames = new Sprite[Data.Length];
    private static Texture2D texture;

    // 仅为当前页面使用的图形建立精灵，主页、指南和跑酷共用同一张纹理。
    public static void Apply(Image image, WindPrint id)
    {
        int i=(int)id;
        Sheet frame=Data[i];
        if (!Frames[i])
        {
            if (!texture) texture=Resources.Load<Texture2D>("WindFolios");
            Frames[i]=Sprite.Create(texture,frame.uv,Vector2.one*.5f,100,0,SpriteMeshType.FullRect,frame.border,false);
            Frames[i].name=id.ToString();
        }
        image.sprite=Frames[i];
        image.type=frame.border==Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
        image.pixelsPerUnitMultiplier=2;
    }
}
`;
    fs.mkdirSync(art,{recursive:true});
    const png=await sharp(Buffer.from(svg)).png({compressionLevel:9}).toBuffer();
    fs.writeFileSync(path.join(art,"WindFolios.png"),png);
    fs.writeFileSync(code,source);
    console.log(parts.length+" 枚图案，面积利用率 "+Math.round(100*parts.reduce((s,p)=>s+p.w*p.h,0)/(side*side))+"%");
}
bake().catch(e=>{console.error(e);process.exitCode=1;});


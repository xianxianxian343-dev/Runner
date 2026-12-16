"""风车城的白石双钟楼、湖畔水门与长桥。右手坐标，窗与门朝向本地 -Y。"""
from roofs import *

# 白色石灰岩的亮边、背光面与深蓝玻璃分开调色。塔尖使用天然板岩的偏紫蓝灰。
LIME='f6e8ce'
MARBLE='fff4db'
BAND='d7b783'
REVEAL='926f58'
SLATE='30466c'
BLUE='24375c'
COPPER='d89545'
AQUA='4fb9be'


def pointed(m,x,y,z,wide,high,edge,frame=LIME,pane=BLUE,split=False):
    """尖拱玻璃由两道弧线相接。内芯、石框和分隔线分别前后错开，留下窗洞暗边。"""
    r=wide*.5
    shoulder=high-min(high*.48,wide*.84)
    def path(w,tip):
        pts=[V((x-w,y,z)),V((x+w,y,z))]
        for k in range(13):
            t=(k-6)/6
            # 两侧根部垂直，尖顶两边保留坡角。
            pts.append(V((x-w*sin(t*pi/2),y,z+shoulder+(tip-shoulder)*
                          (.74*cos(t*pi/2)+.26*(1-abs(t))))))
        return pts
    outer=path(r,high)
    inner=path(r-edge,high-edge*1.6)
    inner[0].z+=edge
    inner[1].z+=edge
    # 拱顶、侧楣和洞口内壁连成石框，窗玻璃嵌入内框。最后一道内棱负责压暗边缘。
    pts=[]
    colors=[]
    for pathpoints,depth,tone in ((outer,.167,ROCK),(outer,-.081,frame),
                                  (inner,-.063,frame),(inner,.066,REVEAL)):
        pts.extend(p+Y*depth for p in pathpoints)
        colors.extend([tone]*15)
    quads=[(i*15+k,i*15+(k+1)%15,15+i*15+(k+1)%15,15+i*15+k) for i in range(3) for k in range(15)]
    m.patch(pts,quads,colors)
    m.panel([p-Y*.013 for p in inner],pane,GLASS)
    if split:
        m.box((x,y-.11,z+shoulder*.58),(.085,.11,shoulder*1.14),BAND)
        for s in (-1,1):
            m.beam((x,y-.11,z+shoulder*.83),(x+s*r*.73,y-.11,z+shoulder*1.05),.084,CHALK)
        m.box((x,y-.095,z+shoulder*.56),(wide-edge*2,.09,.075),BAND)


def spire(m,x,y,z,r,h,big=False):
    """八脊尖塔。低位铺一圈小山花，尖顶以细长铜锥收口。"""
    shape=((0,r),(.076*h,r*.95),(.266*h,r*.56),(.735*h,r*.18),(h,.037))
    m.lathe((x,y,z),shape,SLATE,TILE,8,pi/8)
    m.trim((x,y,z+.016),r*1.074,.18 if big else .12,MARBLE,SOLID,8)
    if big:
        m.trim((x,y,z+.78),r*.991,.18,COPPER,GOLD,8)
        for j in range(8):
            a=pi/8+j*pi/4
            edges=[V((x,y,z))+circle(a,radius+.013)+Z*height for height,radius in shape]
            for p,q in zip(edges,edges[1:]):
                m.beam(p,q,.091,BRASS,GOLD)
            with m.at((x,y,z),j*45):
                # 屋檐上的小尖窗打破纯色大坡面。
                if j%2==0:
                    top=V((0,-r*.47,h*.32))
                    u,v=(V((s*.69,-r*.924,.87)) for s in (-1,1))
                    m.panel([u,v,top],BAND)
                    m.panel([u*.88-Y*.41+Z*.35,v*.88-Y*.41+Z*.35,top-Y*.28-Z*.09],BLUE)
                    m.beam(u-Y*.21,top-Y*.36,.135,MARBLE)
                    m.beam(v-Y*.21,top-Y*.36,.135,MARBLE)
        m.trim((x,y,z+h*.27),r*.589,.105,BRASS,GOLD,8)
        peak(m,x,y,z+h-.068,1.79,.84)
    else:
        m.ball((x,y,z+h),.116,BRASS,GOLD,7,3)


def bell(m):
    """钟口的下翻唇边、钟舌与箍带，在镂空钟楼内也能从两侧看见。"""
    m.beam((-1.36,0,18.57),(1.36,0,18.57),.19,DARK,OAK)
    m.tube((0,0,17.94),(0,0,18.62),.115,BROWN,OAK,n=8)
    m.lathe((0,0,16.93),[(0,.94),(.14,.94),(.29,.72),(.84,.55),(1.10,.48),(1.23,.17)],
            COPPER,GOLD,16)
    m.ball((0,0,16.82),.184,DARK,OAK,10,4)
    for h,r in ((17.12,.92),(17.64,.62)):
        m.trim((0,0,h),r,.079,SUNNY,GOLD)


def belfry(m):
    """钟房底板以上四面敞开，短拱板沿圆弧填至檐下，四角束柱支撑尖顶。"""
    m.box((0,0,7.51),(4.51,4.56,16.8),LIME,BRICK)
    for height in (1.2,5.51,10.88,14.36,15.91,19.41):
        m.box((0,0,height-.12),(4.71,4.76,.34),BAND)
        m.box((0,0,height+.085),(4.92,4.94,.19),MARBLE)
    for j in range(4):
        with m.at((0,0,0),j*90):
            for x in (-.709,.709):
                if j!=2:
                    pointed(m,x,-2.326,5.87,1.41,4.46,.128,ROCK,'306489',True)
                    pointed(m,x,-2.326,11.18,1.31,2.98,.13,ROCK,'273d6d',True)
            if j!=2:
                pointed(m,0,-2.326,1.52,1.87,3.56,.15,ROCK,BLUE,True)
            for k in range(-2,3):
                x=k*.56
                m.box((x,-2.32,15.06),(.385,.18,.59),BLUE,GLASS)
                m.box((x,-2.37,14.718),(.44,.285,.124),MARBLE)
            # 双柱与边带围出钟房。尖顶下的空隙用拱券封口，钟本身保留轮廓。
            for s in (-1,1):
                m.box((s*1.582,-2.04,17.66),(.57,.42,3.46),LIME,BRICK)
                m.box((s*1.322,-2.326,17.03),(.239,.285,2.22),MARBLE)
                m.box((s*1.321,-2.34,18.17),(.48,.38,.214),BAND)
            for k in range(12):
                a,b=(pi*i/12 for i in (k,k+1))
                def arc(t):
                    return V((1.21*cos(t),-2.187,18.16+.864*sin(t)))
                p,q=arc(a),arc(b)
                m.panel([p,p+Z*(19.27-p.z),q+Z*(19.27-q.z),q],LIME)
                m.beam(p-Y*.172,q-Y*.172,.16,BAND)
            with m.at((2.17,-2.07,0)):
                m.box((0,0,7.94),(.76,.95,17.14),ROCK,BRICK)
                m.box((.055,-.29,8.23),(.376,.718,17.46),MARBLE)
                for level in (5.798,11.15,16.17,19.07):
                    m.box((0,-.04,level),(.915,1.103,.25),MARBLE)
                    m.box((0,-.03,level-.19),(.865,1.06,.121),BAND)
                m.lathe((0,-.07,0),[(16.23,.42),(19.02,.398),(19.51,.474)],MARBLE,BRICK,8)
                spire(m,0,-.07,19.49,.53,3.71)
    bell(m)
    m.lathe((0,0,19.49),[(0,2.41),(.40,2.56),(.73,2.56)],BAND,BRICK,8,pi/8)
    spire(m,0,0,20.19,2.68,9.42,True)


def rosette(m,x,y,z,r):
    """十二瓣玫瑰窗。主放射线与小花瓣分组，前后层按石框、铅条、彩玻璃错开。"""
    o=V((x,y,z))
    m.tube(o,o+Y*.319,r+.09,BLUE,GLASS,n=48)
    for j in range(48):
        a,b=TAU*j/48,TAU*(j+1)/48
        for radius,depth,wide,col in ((r+.18,.094,.294,BAND),(r-.016,.186,.148,MARBLE),
                                     (r-.327,.154,.107,COPPER),(r*.245,.191,.132,CHALK)):
            m.beam(o+ring(a,radius)-Y*depth,o+ring(b,radius)-Y*depth,wide,col)
        if j%4:continue
        t=a+pi/12
        # 窗芯色块由下向上过渡。内圈的明亮叶片勾出风轮图案。
        p=o-Y*.068
        color=(AQUA,'527fbd','d89447','458eb4')[(j//4)%4]
        shadow=('255771','244471','9f5256','2a4675')[(j//4)%4]
        petal=[p+ring(t,.205*r),p+ring(t-.223,.607*r),p+ring(t-.169,.736*r),
               p+ring(t,.856*r),p+ring(t+.169,.736*r),p+ring(t+.223,.607*r)]
        m.patch(petal+[q+Y*.092 for q in petal],[(0,1,2,3,4,5)]+
                [(k,k+6,(k+1)%6+6,(k+1)%6) for k in range(6)],
                [GLINT,color,shadow,color,shadow,color]+[BLUE]*6,GLASS)
        m.panel([p+ring(t,.26*r)-Y*.08,p+ring(t-.118,.55*r)-Y*.08,p+ring(t,.707*r)-Y*.08,
                 p+ring(t+.118,.55*r)-Y*.08],[SUNNY,GLINT,CHALK,GLINT],GLASS)
        u=o-Y*.214
        joint=u+ring(a,.657*r)
        m.beam(u+ring(a,.249*r),joint,.117,MARBLE)
        for s in (-1,1):
            m.beam(joint,u+ring(a+s*.258,.869*r),.101,MARBLE)
        m.ball(o+ring(a,r-.187)-Y*.167,.112,SUNNY,GOLD,6,3)
    m.ball(o-Y*.25,(.496,.211,.496),BRASS,GOLD,12,4)
    m.tube(o-Y*.432,o-Y*.51,.235,IVORY,GOLD,n=8)


def nave(m):
    """前墙在 Y=-6.17。中殿屋架沿柱列向后延伸，绝不伸入正面的玫瑰窗。"""
    depth0,depth1=-5.94,18.64
    mid=(depth0+depth1)*.5
    depth=depth1-depth0
    a,h,apex=4.21,12.49,17.16
    m.box((0,mid,6.01),(2*a,depth,12.96),LIME,BRICK)
    m.box((0,8.31,3.42),(18.57,20.22,7.73),ROCK,BRICK)
    m.box((0,6.95,.32),(22.13,27.51,1.76),BAND,BRICK)
    # 屋顶只有两条长坡和一根正脊。端墙完全由山花封闭，山花正面没有木构檩条。
    for s in (-1,1):
        x=s*(a+.12)
        m.panel([(x,depth0,h),(x,depth1,h),(0,depth1,apex),(0,depth0,apex)],
                SLATE,TILE)
        m.box((x,mid,h-.12),(.312,depth,.31),BAND)
        m.panel([(s*a,-1.73,9.77),(s*a,18.37,9.77),(s*9.56,18.37,7.24),
                 (s*9.56,-1.73,7.24)],SLATE,TILE)
        for k in range(7):
            y=-1.44+3.23*k
            m.beam((x,y,h+.055),(0,y,apex+.055),.14,'8497af')
            m.beam((s*4.18,y,11.8),(s*9.81,y,7.713),.386,MARBLE)
            m.beam((s*4.18,y,10.48),(s*9.66,y,7.423),.272,BAND)
            m.box((9.91*s,y,3.96),(1.36,1.16,8.67),LIME,BRICK)
            m.box((9.91*s,y,8.37),(1.466,1.38,.24),MARBLE)
            spire(m,9.91*s,y,8.41,.659,3.48)
            if k<6:
                with m.at((s*4.296,y+1.61,9.77),s*90):
                    pointed(m,0,0,.12,1.7,2.44,.142,IVORY,BLUE,True)
                with m.at((s*9.361,y+1.61,1.41),s*90):
                    pointed(m,0,0,.12,1.87,5.345,.176,LIME,'4982a3',True)
    m.panel([(a,depth1,h),(-a,depth1,h),(0,depth1,apex)],LIME,BRICK)
    m.box((0,mid,apex+.08),(.28,depth+.15,.19),COPPER,GOLD)


def facade(m):
    y=-6.17
    # 一整面山花从正门向上收尖，墙后才是屋架。正面保留完整的彩窗圆周。
    m.box((0,y+.16,6.07),(8.49,.32,12.79),LIME,BRICK)
    m.patch([V((x,yy,z))for yy in (y,y+.56)for x,z in ((-4.245,12.45),(4.245,12.45),(0,17.28))],
            ((0,1,2),(5,4,3),(0,2,5,3),(2,1,4,5),(1,0,3,4)),LIME,BRICK)
    for s in (-1,1):
        m.beam((s*4.42,y-.18,12.27),(0,y-.18,17.42),.325,MARBLE)
        m.beam((s*4.05,y-.24,12.16),(0,y-.24,16.82),.148,BAND)
        x=s*3.83
        m.box((x,y-.28,6.44),(.632,.816,13.17),LIME,BRICK)
        m.box((x,y-.56,7.08),(.331,.613,11.84),MARBLE)
        m.box((x,y-.35,12.96),(.834,.936,.363),BAND)
        spire(m,x,y-.37,13.21,.455,2.52)
        pointed(m,s*2.91,y-.056,1.18,1.3,4.92,.146,BAND,'345270',True)
    for k in range(-2,3):
        pointed(m,k*.644,y-.079,13.79,.514,2.211-.433*abs(k),.083,MARBLE,BLUE)
    for k in range(4):
        m.box((0,y-.651-k*.408,.874-k*.246),(5.616+k*.612,1.97,.3),MARBLE,BRICK)
    pointed(m,0,y-.105,.925,4.66,6.32,.404,BAND,BLUE)
    pointed(m,0,y-.289,.998,3.57,5.132,.238,LIME,'513436',True)
    m.box((0,y-.705,7.154),(6.94,.637,.15),BAND)
    m.box((0,y-.714,7.292),(7.12,.738,.168),MARBLE)
    rosette(m,0,y-.254,10.62,2.794)
    peak(m,0,y,17.34,1.97,1.12)


def cathedral(point=(-28.8,126,12.85),yaw=-7,scale=.979):
    m=Form('Basilica')
    with m.at(point,yaw,scale):
        nave(m)
        facade(m)
        for s in (-1,1):
            with m.at((s*6.58,-4.37,0)):belfry(m)
    return m


def archway(m,rise,r,wide,deep,stone=ROCK,detail=True,continuous=False):
    """长方形拱跨的洞口与内壁按同一圈采样，镜头可从任一面看穿拱门。"""
    steps=18
    for i in range(steps):
        a,b=(pi*k/steps for k in (i,i+1))
        p,q=ring(a,r)+Z*rise,ring(b,r)+Z*rise
        top=rise+r+.59
        for s in (-1,1):
            off=Y*(deep*.5*s)
            m.panel([off+p,off+V((p.x,0,top)),off+V((q.x,0,top)),off+q],stone,BRICK)
            if s<0 or detail:
                f=off+Y*.012*s
                m.panel([f+p,f+ring(a,.51)+p,f+ring(b,.51)+q,f+q],
                        CHALK if i%2 else IVORY)
        m.panel([p-Y*deep*.5,q-Y*deep*.5,q+Y*deep*.5,p+Y*deep*.5],'b69e8f',BRICK)
    for s in (-1,1):
        m.box((s*(r+wide*.5),0,(top-.9)*.5),(wide,deep,top+.9),stone,BRICK)
        # 连拱的外沿在桥身处统一收口，避免两道石箍重合。
        if continuous:continue
        m.box((s*(r+wide*.5),0,rise-.09),(wide+.36,deep+.54,.36),IVORY,BRICK)
        m.box((s*(r+wide*.5),0,-.17),(wide+.57,deep+.65,1.72),ROCK,BRICK)
    if not continuous:m.box((0,0,top+.13),(2*(r+wide),deep+.51,.34),IVORY,BRICK)


def bastion(m,x,y,z,r,h,roof,flags=False):
    m.lathe((x,y,z),[(-.6,r*1.12),(.92,r*1.12),(1.29,r),(h-1.04,r),
                 (h-.66,1.12*r),(h,1.12*r)],CREAM,BRICK,16)
    for height,rad,col in ((1.24,1.09,ROCK),(h*.54,1.027,IVORY),(h-.64,1.16,ROCK),(h,1.16,IVORY)):
        m.trim((x,y,z+height),r*rad,.25,col,BRICK)
    for k in range(10):
        with m.at((x,y,z),36*k):
            m.box((0,-r*1.054,h-.44),(r*.077,.53,.91),ROCK,BRICK)
            if not roof:
                m.box((0,-r*1.03,h+.44),(.98,.65,.87),IVORY,BRICK)
            if k%2==0:
                arch(m,(0,-r-.033,h*.61),.62,1.13,.12,TAN,DEEP,False,0)
    if roof:
        m.lathe((x,y,z+h+.03),[(0,r*1.25),(.42,r*1.04),(1.25,r*.81),(r*2.02,.05)],CARMINE,TILE,16)
        m.trim((x,y,z+h+.08),r*1.26,.16,BEAM,OAK)
        peak(m,x,y,z+h+2*r,1.68,.84,flags)


def ramparts():
    a=Form('Lakeside_Stone')
    with a.at((-28.7,56.7,0),25):
        # 水门主体放在风车前方的低处，石拱下仍能看见一线水光。
        archway(a,1.18,1.94,1.96,3.15,CREAM)
        arch(a,(0,-1.38,-.24),4.18,3.59,.21,'8a7165','193649',False,0)
        for i in range(-3,4):
            a.tube((i*.47,-1.42,-.12),(i*.47,-1.42,3.12-.1*i*i),.046,'493839',n=5)
        a.box((0,0,5.43),(7.83,3.21,3.10),CREAM,BRICK)
        a.box((0,0,7.05),(7.97,3.44,.42),IVORY)
        for i in range(-2,3):
            a.box((i*1.28,-1.24,7.59),(.76,.74,.94),IVORY,BRICK)
        for s in (-1,1):
            bastion(a,5.33*s,.28,0,2.20,8.64,s>0,True)
            for j in range(2 if s>0 else 5):
                with a.at(((10.67+j*7.22)*s,1.84+j*2.05,.02),s*16):
                    a.box((0,0,2.92),(7.66,2.44,6.79),WALL,BRICK)
                    a.box((0,0,4.96),(7.9,2.83,.33),ROCK)
                    a.box((0,0,6.45),(7.98,2.88,.28),IVORY)
                    for k in range(5):
                        a.box(((k-2)*1.52,-.95,6.89),(.76,.68,.88),IVORY,BRICK)
                    if j%2==1: bastion(a,s*2.6,0,.15,1.81,7.46,True)
    with a.at((-10.5,87,0),30):
        # 一整块桥面跨过六个拱，桥墩共用完整的基石与压顶。
        spans=6
        length=11.94*spans
        center=11.94*(spans-1)*.5
        a.box((center,0,6.82),(length,4.52,.34),IVORY,BRICK)
        for s in (-1,1):
            a.box((center,2*s,7.59),(length,.38,1.23),WALL,BRICK)
            a.box((center,2*s,8.17),(length+.07,.56,.14),IVORY)
        for j in range(spans+1):
            x=11.94*(j-.5)
            if j==0:x+=.585
            if j==spans:x-=.585
            width=1.17 if j in (0,spans) else 2.34
            a.box((x,0,1.21),(width+.36,4.55,.36),IVORY,BRICK)
            a.box((x,0,-.17),(width+.57,4.66,1.72),ROCK,BRICK)
        for j in range(spans):
            with a.at((j*11.94,0,0)):
                archway(a,1.3,4.8,1.17,4.01,CREAM,False,True)
                a.box((-5.94,-2.07,7.82),(.85,.93,1.82),IVORY,BRICK)
                a.ball((-5.94,-2.09,9.04),.36,TAN,GOLD)
                if j%3==1:peak(a,-5.94,-2.09,9.16,3.12,1.11,True)
    return a

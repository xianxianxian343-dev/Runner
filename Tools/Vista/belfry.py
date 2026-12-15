"""双钟楼和湖畔城墙。实际镂空的桥拱在低机位也能透出对岸和水面。"""
from roofs import *


def spire(m,x,y,z,r,h,big=False):
    m.lathe((x,y,z),[(0,r),(h*.09,r*.93),(h*.38,r*.51),(h,.038)],'385885',TILE,8,pi/8)
    m.trim((x,y,z+.11),r+.035,.27,IVORY,SOLID,8)
    if big:
        for j in range(8):
            a=pi/8+j*pi/4
            pts=[V((x,y,z))+circle(a,k*r+.03)+Z*h*t for k,t in ((.97,.02),(.52,.38),(0,1))]
            for p,q in zip(pts,pts[1:]):
                m.beam(p,q,.111,CREAM)
        m.trim((x,y,z+h*.37),r*.53,.132,BRASS,GOLD,8)
        peak(m,x,y,z+h-.06,1.71,.82)
    else:
        m.ball((x,y,z+h),.115,SUNNY,GOLD,5,2)


def belfry(m):
    """带露台、尖窗、束柱和四个角塔的钟楼。"""
    m.box((0,0,7.35),(4.04,4.25,16.88),CREAM,BRICK)
    for h in (2.41,6.13,10.37,12.52,15.71):
        m.box((0,0,h),(4.49,4.61,.25),IVORY,BRICK)
        m.box((0,0,h+.18),(4.43,4.55,.126),TAN,BRICK)
    for k in range(4):
        with m.at((0,0,0),k*90):
            for x in (-.7,.7):
                arch(m,(x,-2.18,6.46),1.21,3.83,.149,ROCK,NAVY,True,1,.46)
                arch(m,(x,-2.18,12.83),1.17,2.61,.125,IVORY,DEEP,True,1,.38)
            if k!=2:
                arch(m,(0,-2.18,2.81),1.62,3.05,.21,ROCK,'47768e',True,1,.55)
            m.box((0,-2.2,11.54),(2.74,.23,.89),IVORY,BRICK)
            for i in range(4):
                m.box((i*.65-1,-2.36,11.54),(.33,.12,.48),STONE_BLUE,GLASS)
            with m.at((1.86,-2.15,0)):
                m.box((0,0,6.75),(.78,1.19,15.6),ROCK,BRICK)
                m.box((0,-.39,6.92),(.42,.61,15.97),CHALK)
                m.box((0,-.21,13.10),(.87,1.14,.43),IVORY)
                m.lathe((0,0,0),[(13.14,.41),(16.33,.39),(16.68,.48)],CHALK,BRICK,6)
                spire(m,0,0,16.62,.5,3.12)
    m.lathe((0,0,15.81),[(0,2.43),(2.03,2.09),(2.20,2.47)],IVORY,BRICK,8,pi/8)
    for j in range(8):
        with m.at((0,0,0),45*j):
            arch(m,(0,-2.14,16.04),1.03,1.62,.14,ROCK,DEEP,False,0,.2)
    spire(m,0,0,17.98,2.46,8.45,True)


STONE_BLUE='6086a2'


def cathedral(point=(-28.8,126,12.65),yaw=-7,scale=.93):
    m=Form('Basilica')
    with m.at(point,yaw,scale):
        m.box((0,7.3,4.44),(17.4,22.5,9.6),CREAM,BRICK)
        m.box((0,7.3,2.93),(21.6,17,6.76),ROCK,BRICK)
        m.box((0,7.12,.37),(23,24.4,1.96),IVORY,BRICK)
        # 高耸的深青屋脊，立面配置对称的窗花和飞扶壁。
        pitched(m,13.36,22.26,9.16,6.16,IVORY,TAN,NAVY,False)
        for j in range(7):
            y=-3+j*3.39
            for s in (-1,1):
                m.beam((6.81*s,y,9.24),(0,y,15.45),.135,'8796ad')
                if j>0:
                    m.beam((8.16*s,y,9.47),(11.27*s,y,6.14),.47,IVORY)
                    m.box((10.65*s,y,3.75),(.96,1.12,7.61),CREAM,BRICK)
                    m.box((10.66*s,y,7.36),(1.16,1.3,.45),IVORY)
                    spire(m,10.65*s,y,7.51,.52,2.72)
        for x in (-6.03,6.03):
            with m.at((x,-4.06,0)): belfry(m)
        # 正面玫瑰窗由两重石环和十二片蓝绿花瓣拼成。
        with m.at((0,-5.28,0)):
            m.panel([(-4.45,0,6),(4.45,0,6),(0,0,15.14)],IVORY,BRICK)
            for s in (-1,1):
                m.beam((s*4.17,-.22,7.93),(0,-.22,15.17),.36,CHALK)
                m.beam((s*4.17,-.26,6.74),(0,-.26,14.18),.137,TAN)
                arch(m,(s*2.91,-.11,2.37),1.31,4.23,.14,TAN,STONE_BLUE,True,1,.74)
            m.box((0,0,3.93),(9.01,.69,8.16),IVORY,BRICK)
            arch(m,(0,-.39,.73),3.87,6,.37,TAN,DEEP,False,1,1.32)
            arch(m,(0,-.55,1.01),2.58,4.13,.25,CREAM,BROWN,False,1,.55)
            rosette=V((0,-.43,8.96))
            m.tube(rosette,rosette+Y*.35,2.38,'406488',GLASS,n=32)
            for j in range(24):
                a,b=j*TAU/24,(j+1)*TAU/24
                for r in (1.99,2.38):
                    m.beam(rosette+ring(a,r),rosette+ring(b,r),.156,ROCK)
                if not j%2:
                    p=rosette-Y*.085
                    m.beam(p+ring(a,.25),p+ring(a,2.12),.11,CHALK)
                    m.panel([p+ring(a+.26,.42),p+ring(a+.11,1.43),p+ring(a+.26,1.95),p+ring(a+.41,1.43)],
                            (GLINT,MINT,SUNNY)[(j//2)%3],GLASS)
            m.ball(rosette-Y*.14,.47,BRASS,GOLD,12,4)
            arch(m,(0,-.26,11.83),.61,1.28,.08,ROCK,DEEP,False,0,.26)
            peak(m,0,0,15.02,2.03,.86)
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

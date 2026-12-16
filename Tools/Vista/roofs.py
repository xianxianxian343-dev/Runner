"""城市建筑。以窗楣、木梁、拱券和陶瓦为共同语汇，使用不同屋顶与色板打破重复。"""
from math import sin,cos,radians,pi
from forms import *

CREAM='fff1ce'
CHALK='fff4dc'
WALL='f7ddae'
ROCK='dcc8a8'
IVORY='ffeabc'
EDGE='fff7d8'
BROWN='794b38'
DARK='4d3441'
BEAM='88513a'
TAN='be8355'
WOOD='cf8550'
CARMINE='df633d'
CLAY='fb8048'
NAVY='36527b'
DEEP='213958'
GLINT='9fe7fa'
SUNNY='ffde87'
BRASS='f1ae46'
MINT='32c3ae'
VINE='68a643'


def arch(m,center,w,h,frame,stone=CHALK,face=NAVY,glass=True,detail=1,point=0):
    """完整的圆拱窗或尖拱窗。由独立内壁、窗芯、券顶与斜压条构成。"""
    x,y,z=center
    r=w*.5
    base=h-r-point
    sides=10 if detail else 6
    def top(t,radius):
        return V((x+radius*cos(t),y,z+base+radius*sin(t)+point*(1-abs(cos(t)))))
    inner=[top(pi*i/sides, r-frame) for i in range(sides+1)]
    outer=[top(pi*i/sides, r) for i in range(sides+1)]
    m.panel([V((x-r+frame,y,z)), V((x+r-frame,y,z)), *inner],face,GLASS if glass else SOLID)
    a=Y*(.02 if detail else .012)
    for sign in (-1,1):
        m.box((x+sign*(r-frame*.5),y-.025,z+base*.5),(frame,.09,base),stone)
    for j in range(sides):
        m.panel([inner[j]-a,outer[j]-a,outer[j+1]-a,inner[j+1]-a],
                tint(stone,1 if j%2 else .94))
    if detail:
        m.box((x,y-.055,z),(w+.12,frame+.16,frame*1.25),stone)
        m.box((x,y-.07,z+base),(w-frame,.075,frame*.60),stone)
        m.box((x,y-.064,z+h*.49),(frame*.65,.08,h*.92),stone)
        if glass:
            m.box((x,y-.075,z+base*.52),(w-frame,.05,frame*.38),TAN)
            for sign in (-1,1):
                m.panel([(x+sign*.14*w,y-.01,z+base*.57),
                         (x+sign*.30*w,y-.01,z+base*.78),
                         (x+sign*.30*w,y-.01,z+base*.97),
                         (x+sign*.14*w,y-.01,z+base*.97)], GLINT,GLASS)


def peak(m,x,y,z,h,scale=1,flag=False):
    """塔顶风向标，叶形铜片与开口燕尾分开建模。"""
    m.tube((x,y,z),(x,y,z+h),.055*scale,DARK,OAK,n=6)
    m.ball((x,y,z+h*.25),.18*scale,BRASS,GOLD,8,4)
    m.ball((x,y,z+h*.56),.095*scale,SUNNY,GOLD,7,3)
    m.ball((x,y,z+h*.88),(.083*scale,.083*scale,.23*scale),SUNNY,GOLD,6,3)
    if flag:
        c=V((x,y,z+h*.71))
        p=[c+V((a*.84*scale,.08*sin(a*4),b*.84*scale)) for a,b in
           ((0,.11),(1.1,.24),(1.87,.12),(1.45,-.15),(1.91,-.45),(1.14,-.32),(0,-.53))]
        m.panel(p,MINT,SILK,[0,.61,1,.82,1,.59,0])
        m.beam(c-X*.35*scale,c+X*scale,.048*scale,BRASS,GOLD)
        m.panel([c+V((a,-.076,b))*scale for a,b in ((.25,-.1),(.40,.07),(.55,-.11),(.4,-.32))],
                IVORY,SILK,[.14,.2,.31,.2])


def cornice(m,w,d,z,wall,raised):
    m.box((0,0,z),(w+.28,d+.28,.17),wall,OAK)
    if raised:
        m.box((0,0,z-.14),(w+.11,d+.11,.105),TAN,OAK)


def window(m,x,y,z,wide,high,show,trim,shutters=True):
    """小镇窗户的深色洞口、反光窗格和花箱。"""
    m.box((x,y-.018,z),(wide+.16,.11,high+.13),trim,OAK)
    glass=R.choice(('659cc2','467396','487094','5a84a2','34638b','f7c76f'))
    m.box((x,y-.08,z),(wide,.058,high),glass,GLASS)
    m.box((x,y-.125,z-high*.53),(wide+.264,.23,.115),WOOD,OAK)
    if not show:return
    m.box((x,y-.124,z),(.075,.058,high+.045),IVORY)
    m.box((x,y-.13,z+high*.12),(wide+.044,.063,.078),IVORY)
    m.box((x,y-.09,z+high*.54),(wide+.24,.21,.09),trim,OAK)
    if shutters:
        paint=R.choice(('6c896d','518583','a84e40','306c7a'))
        for s in (-1,1):
            a=x+s*(wide*.74+.077)
            m.box((a,y-.104,z),(wide*.36,.08,high*.94),paint,OAK)
            for ratio in (-.3,.3):
                m.box((a,y-.158,z+high*ratio),(wide*.4,.055,.071),trim,OAK)
    if R.random()<.37:
        m.box((x,y-.27,z-high*.55),(wide+.21,.39,.21),WOOD,OAK)
        m.ball((x,y-.29,z-high*.44),(wide*.61,.25,.21),'629439',LEAF,5,2,.15)
        tint1=R.choice(('ff89b2','ef4b67','ffd857','bbe9ff'))
        for i in range(5):
            m.ball((x+(i-2)*.22,y-.43,z-high*.36+R.random()*.07),.09,tint1,FLOWER,4,2)


def pitched(m,w,d,z,h,wall,trim,roof,detail,side=False):
    # 橘红双坡屋顶向墙外探出檐口，脊线上另有一整条形体高光。
    a=w/2
    b=d/2
    for s in (-1,1):
        m.panel([(-a,s*b,z),(a,s*b,z),(0,s*b,z+h-.14)],wall,PLASTER)
        m.box((s*(a+.34),0,z-.018),(.16,d+.98,.24),trim,OAK)
        for j in (-1,1):
            m.beam((s*(a+.41),j*(b+.365),z-.138),(0,j*(b+.365),z+h-.078),.19,trim,OAK)
        m.panel([(s*(a+.41),-b-.46,z+.06),(s*(a+.41),b+.46,z+.06),
                 (0,b+.46,z+h+.14),(0,-b-.46,z+h+.14)],tint(roof,(.84,1.07)[s>0]),TILE)
        m.beam((s*(a+.45),-b-.475,z+.04),(0,-b-.475,z+h+.12),.119,CLAY if roof!=NAVY else '7287a9',TILE)
        if detail:
            m.beam((s*(a+.22),-b-.31,z-.063),(0,-b-.31,z+h-.39),.14,IVORY)
    m.box((0,0,z+h+.113),(.21,d+1.05,.21),roof,TILE)
    if h>.9:
        m.box((0,-b-.052,z+.5*h),(.15,.14,h-.25),trim,OAK)
        m.box((0,-b-.06,z+.41*h),(w*.55,.14,.142),trim,OAK)
        for s in (-1,1):
            m.beam((s*a*.7,-b-.086,z+.02),(0,-b-.086,z+.53*h),.138,trim,OAK)
    if detail and h>2.3:
        arch(m,(0,-b-.17,z+.32),1.12,1.74,.14,trim)


def dwelling(m,loc,yaw,w=5.6,d=6.3,floors=2,detail=True,slate=False):
    wall=R.choice((WALL,CREAM,CHALK,'ffe1b5','fcdeb0','f8e5be'))
    trim=R.choice((BROWN,BEAM,'704338','6e4b45'))
    roof=R.choice((CARMINE,'ca5437','e16138','f58044','c55040')) if not slate else NAVY
    step=2.82
    top=floors*step
    h=min(4.4,w*.64)*R.uniform(.85,1.22)
    with m.at(loc,yaw):
        m.box((0,0,top*.5-.42),(w,d,top+.84),wall,PLASTER)
        m.box((0,0,.23),(w+.23,d+.23,1.15),ROCK,BRICK)
        for s in (-1,1):
            for j in (-1,1):
                m.box((s*w*.5,j*d*.5,top*.5),(.22,.22,top-.043),trim,OAK)
        for level in range(floors):
            z=step*level
            cornice(m,w,d,z+step-.04,trim,detail)
            for sign in (-1,1):
                x=w*.27*sign
                window(m,x,-d*.5,z+1.4,1.05,1.51,detail,trim,w>=5.5)
                if level and detail:
                    m.beam((sign*(w*.5-.1),-d*.5-.05,z+.1),
                           (sign*w*.41,-d*.5-.05,z+step-.12),.142,trim,OAK)
            if level==0 and detail:
                arch(m,(0,-d*.5-.14,z+.025),1.5,2.34,.125,TAN,trim,False)
            else:
                m.box((0,-d*.5-.06,z+step*.5),(.16,.125,step),trim,OAK)
            for s in (-1,1):
                with m.at((s*w*.5,0,z),s*90):
                    for j in (-1,1):
                        if detail or s==(1 if yaw<21 else -1):
                            window(m,j*d*.25,0,1.44,1.03,1.45,False,trim)
        pitched(m,w,d,top,h,wall,trim,roof,detail)
        if R.random()>.16:
            chimney=(R.choice((-1,1))*w*.26,R.uniform(-.12,.35)*d,top+h*.68)
            x,y,z=chimney
            m.box(chimney,(.76,.85,h*.93),ROCK,BRICK)
            for dz,col in ((0,trim),(.22,CREAM)):
                m.box((x,y,z+h*.465+dz),(.92,.98,.20),col)
        if detail:
            # 小老虎窗朝着可见的坡面。
            for side in (-1,1):
                with m.at((side*w*.305,d*.02,top+h*.35),side*90):
                    m.box((0,0,.43),(1.56,1.58,1.1),wall,PLASTER)
                    window(m,0,-.795,.44,.73,.84,False,trim)
                    pitched(m,1.6,1.55,1.03,1.12,wall,trim,roof,False)


def rails(m,x1,x2,y,z,splits,paint=BROWN):
    m.beam((x1,y,z+.12),(x2,y,z+.12),.11,paint,OAK)
    m.beam((x1,y,z+.9),(x2,y,z+.9),.11,paint,OAK)
    # 圆形阳台相邻的两段共用一根立柱，末端由下一段补上。
    for i in range(splits):
        x=x1+(x2-x1)*i/splits
        m.box((x,y,z+.54),(.115,.12,1.025),paint,OAK)
        m.beam((x,y,z+.2),(x+(x2-x1)*.5/splits,y,z+.84),.075,paint,OAK)
        m.beam((x+(x2-x1)/splits,y,z+.2),(x+(x2-x1)*.5/splits,y,z+.84),.075,paint,OAK)


def mill(loc,yaw=16,scale=1.0,name='Dawn',detail=True):
    m=Form('Mill_'+name)
    with m.at(loc,yaw,scale):
        m.lathe((0,0,0),[(-.9,5.1),(.58,5.12),(.72,4.93),(7.12,4.1),
                         (8,4.01),(12,3.54),(16.18,3.25)],CREAM,BRICK,32)
        for h,r,col in ((.72,5.06,TAN),(7.5,4.53,DARK),(8.2,4.26,BROWN),
                         (11.49,3.83,BEAM),(14.9,3.62,BROWN),(16.05,3.82,DARK)):
            m.trim((0,0,h),r,.29,col,OAK,32)
        m.lathe((0,0,16.12),[(0,4.44),(.31,4.02),(2.17,2.39),(4.73,.83),(6,.16)],CARMINE,TILE,32)
        m.trim((0,0,16.19),4.48,.27,CLAY,TILE,32)
        m.trim((0,0,20.81),.84,.19,BRASS,GOLD)
        peak(m,0,0,21.83,2.1,1.3,True)
        # 上层木骨架由相邻斜撑连成菱形。
        for i in range(12):
            with m.at((0,0,0),i*30):
                m.beam((0,-4.00,8.1),(0,-3.37,16.03),.20,BEAM,OAK)
                m.beam((0,-3.74,11.58),(.94,-3.34,14.86),.182,BROWN,OAK)
                m.beam((0,-3.74,11.58),(-.94,-3.34,14.86),.182,BROWN,OAK)
            if i<5 or i>7:
                with m.at((0,0,0),i*30+15):
                    arch(m,(0,-3.98,9.01),1.04,1.89,.132,BROWN)
                    arch(m,(0,-3.7,12.15),.81,1.76,.125,TAN)
        # 阳台上的护栏、支撑、吊兰及紫藤。
        m.lathe((0,0,0),[(7.43,5.65),(7.67,5.79),(7.79,5.74)],TAN,OAK,32)
        for i in range(20):
            with m.at((0,0,0),i*18):
                rails(m,-.88,.88,-5.54,7.80,1)
                m.beam((0,-4.35,5.53),(0,-5.47,7.53),.195,DARK,OAK)
                if i%2==0:
                    arch(m,(0,-4.71,2.59),1.05,1.68,.146,WOOD)
                if detail and (i<7 or i>13) and i%3!=1:
                    m.box((0,-5.7,7.98),(1.7,.42,.5),BEAM,OAK)
                    for j in range(7):
                        x=(j-3)*.26
                        m.ball((x,-5.82,8.28+R.random()*.14),(.43,.31,.34),
                               R.choice(('58914b','94be52','65af58')),LEAF,5,3,.16)
                        length=R.randint(2,7)
                        for t in range(length):
                            r=.17*(1-.59*t/length)
                            m.ball((x+.05*sin(t),-6.02,8.14-.215*t),(r,r,r*1.4),
                                   R.choice(('c69af8','b892e6','9764d7','e5b8ff')),
                                   FLOWER,5,2,.1,.044*t)
        # 垂藤最远探到约 6.2 米。把整套翼面移到花架前方，而非仅缩短最下端的木条。
        # 轴套从塔身延伸到轮毂，附加三角承力臂，末端比旋转的铜盘略细。
        hub=6.94
        h=15.14
        # 收细靠近轮毂的轴顶。保留各截面，精确界定梁与轴之间的扫掠净空。
        n=16
        sections=((.16,.36),(.93,.4),(2.12,.48),(hub-3.11,.59))
        pts=[V((0,d-hub,h))+ring(k*TAU/n,r) for d,r in sections for k in range(n)]
        sides=[(k+j*n,k+(j+1)*n,(k+1)%n+(j+1)*n,(k+1)%n+j*n)
               for j in range(len(sections)-1) for k in range(n)]
        sides.extend((tuple(range(n)),tuple(reversed(range(len(pts)-n,len(pts))))))
        m.patch(pts,sides,DARK,OAK)
        for d,r,w,paint in ((3.98,.63,.36,BEAM),(4.54,.66,.19,BRASS),(5.74,.48,.22,BEAM),(6.25,.46,.135,BRASS)):
            m.tube((0,-d+w*.5,h),(0,-d-w*.5,h),r,paint,GOLD if paint==BRASS else OAK,n=16)
        for s in (-1,1):
            m.beam((s*1.01,-3.18,h-.94),(s*.24,-5.28,h-.23),.255,BEAM,OAK)
            m.beam((s*1.38,-3.28,h+.21),(s*.35,-5.56,h+.09),.19,TAN,OAK)
        m.trim((0,0,5.49),4.62,.19,WOOD,OAK,32)
        pivot=m.mx @ V((0,-hub,h))

    sails=Form('Sails_'+name,pivot=pivot,sun=False)
    with sails.at(pivot,yaw,scale):
        # 四片布帆围绕横轴旋转。布面在木条间略有鼓起，并带有浅金色的补强缝。
        for k in range(4):
            angle=radians(43+90*k)
            along,edge=ring(angle),ring(angle-pi/2)
            def pt(u,v,d=0):
                return along*u+edge*v+Y*d
            sails.beam(pt(.68,0),pt(9.52,0),.25,BROWN,OAK)
            sails.beam(pt(1.61,-.38),pt(9.33,-1.73),.13,TAN,OAK)
            sails.beam(pt(1.61,.28),pt(9.33,.77),.13,TAN,OAK)
            # 共用缝边顶点，按两根边骨之间的面片鼓出帆布。木条下的顶点固定。
            dye=[R.choice((CHALK,EDGE,'fff6e5')) for _ in range(12)]
            rows,cols=12,6
            pts,paint,hinge,quads=[],[],[],[]
            for j in range(rows+1):
                t=j/rows
                u=1.73+7.49*t
                w=.37+1.36*t
                r=.27+.49*t
                if not j%2:
                    sails.beam(pt(u,-w-.18,-.115),pt(u,r+.14,-.115),.108,TAN,OAK)
                    if detail:
                        for v in (-w,r):
                            sails.ball(pt(u,v,-.186),.073,BRASS,GOLD,6,2)
                for k1 in range(cols+1):
                    f=k1/cols
                    v=-w+(w+r)*f
                    bow=sin(pi*f)**.72*(j%2)
                    pts.append(pt(u,v,-.012+.166*bow))
                    # 织带沿两条斜边和帆尖收口。
                    col=dye[min(j,11)]
                    if k1==0 or k1==cols:col='d5a567'
                    elif j==11:col='ffe198'
                    paint.append(col)
                    hinge.append(.21*bow)
                    if k1 and j:
                        n=len(pts)-1
                        quads.append((n-cols-2,n-cols-1,n,n-1))
            sails.patch(pts,quads,paint,SAIL,hinge)
            sails.ball(pt(9.5,0),.156,BRASS,GOLD,6,3)
            # 承力木梁顶端覆铜，根部用两层榫箍夹持。
            for u in (1.11,1.42,9.4):
                sails.beam(pt(u-.06,0,-.02),pt(u+.06,0,-.02),.31,BRASS,GOLD)
            sails.beam(pt(.68,.092,-.04),pt(1.63,.25,-.04),.115,WOOD,OAK)
            sails.beam(pt(.68,-.095,-.04),pt(1.63,-.365,-.04),.115,WOOD,OAK)
        sails.tube((0,-.36,0),(0,.32,0),.78,BEAM,OAK,n=16)
        sails.tube((0,-.52,0),(0,-.34,0),.59,BRASS,GOLD,n=24)
        sails.tube((0,-.59,0),(0,-.51,0),.466,'303f52',OAK,n=24)
        seal=[V((0,-.63,0))]
        for seg in range(8):
            sails.ball(ring(seg*pi/4,.67)-Y*.36,.066,BRASS,GOLD,6,2)
            a=seg*pi/4
            seal.extend((ring(a,.428 if seg%2==0 else .286)-Y*.63,ring(a+pi/8,.127)-Y*.63))
        sails.patch(seal,[(0,j+1,1+(j+1)%16) for j in range(16)],SUNNY,GOLD)
        sails.ball((0,-.64,0),(.156,.11,.156),EDGE,GOLD,10,4)
    return m,sails

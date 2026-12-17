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
    """一整圈连通的拱框。玻璃嵌在内槽，亮斑的一角也进入玻璃，避免空悬的高光片。"""
    x,y,z=center
    r=w*.5
    base=h-r-point
    sides=10 if detail else 6
    def path(radius):
        points=[V((x+radius,y,z))]
        for i in range(sides+1):
            t=i*pi/sides
            points.append(V((x+radius*cos(t),y,z+base+radius*sin(t)+point*(1-abs(cos(t))))))
        return [*points,V((x-radius,y,z))]
    inner,outer=path(r-frame),path(r)
    m.panel(inner,face,GLASS if glass else SOLID)
    pts,colors,faces=[],[],[(3,2,1,0)]
    for j,(u,v) in enumerate(zip(outer,inner)):
        pts.extend((u+Y*.048,v+Y*.048,v-Y*.064,u-Y*.086))
        colors.extend((tint(stone,.67),tint(stone,.72),tint(stone,.876),tint(stone,1.107)))
        if j:
            for t in range(4):
                a,b=4*(j-1)+t,4*(j-1)+(t+1)%4
                faces.append((a,b,b+4,a+4))
    faces.append(tuple(range(len(pts)-4,len(pts))))
    m.patch(pts,faces,colors)
    if detail:
        m.box((x,y-.038,z),(w+.12,frame+.21,frame*1.25),stone)
        m.box((x,y-.074,z+base),(w-frame,.089,frame*.60),stone)
        m.box((x,y-.071,z+h*.49),(frame*.65,.104,h*.923),stone)
        if glass:
            m.box((x,y-.063,z+base*.54),(w-frame,.085,frame*.42),TAN)
            for sign in (-1,1):
                m.panel([(x+sign*.106*w,y+.004,z+base*.564),
                         (x+sign*.31*w,y-.017,z+base*.78),
                         (x+sign*.31*w,y-.027,z+base*.974),
                         (x+sign*.106*w,y-.011,z+base*.974)],
                         [face,GLINT,'b1eeff','649fc5'],GLASS)


def peak(m,x,y,z,h,scale=1,flag=False):
    """塔顶风向标，叶形铜片与开口燕尾分开建模。"""
    m.tube((x,y,z),(x,y,z+h),.055*scale,DARK,OAK,n=6)
    m.ball((x,y,z+h*.25),.18*scale,BRASS,GOLD,8,4)
    m.ball((x,y,z+h*.56),.095*scale,SUNNY,GOLD,7,3)
    m.ball((x,y,z+h*.88),(.083*scale,.083*scale,.23*scale),SUNNY,GOLD,6,3)
    if flag:
        c=V((x,y,z+h*.71))
        # 旗面由同一排顶点描述折痕、金色经线和旗尾缺口，风动时不会把纹样拉离底布。
        pts,cols,faces,free=[],[],[],[]
        for i in range(9):
            u=i/8
            for j in range(5):
                v=j/4
                cut=u**5*(1-abs(2*v-1))*.433
                x=1.69*u-cut
                z=.159-.581*v+.077*sin(u*5.91)+.087*u
                pts.append(c+V((x,.071*sin(u*7.74),z))*scale)
                weight=abs(i-2)+abs(j-2)
                cols.append((EDGE if weight<1 else SUNNY) if weight<2 else blend('199e92',MINT,v))
                free.append(u**.87)
                if i and j:
                    k=len(pts)-1
                    faces.append((k-6,k-5,k,k-1))
        m.patch(pts,faces,cols,SILK,free)
        m.beam(c-X*.35*scale,c+X*scale,.048*scale,BRASS,GOLD)


def cornice(m,w,d,z,wall,raised):
    m.box((0,0,z),(w+.28,d+.28,.17),wall,OAK)
    if raised:
        m.box((0,0,z-.14),(w+.11,d+.11,.105),TAN,OAK)


def window(m,x,y,z,wide,high,show,trim,shutters=True):
    """内侧暖色窗灯和蓝色反射面共用同一圈木框，压条、窗扇和花箱向外逐层挑出。"""
    m.box((x,y-.018,z),(wide+.172,.11,high+.151),trim,OAK)
    glass=R.choice(('689ec2','326188','387290','5184a3','31577e','ffc774'))
    # 窗顶映蓝天，最下面一排映着屋檐阴影。
    half=wide*.5
    h=high*.5
    verts=[(x+i,y+j,z+k) for k in (-h,h) for i,j in
           ((-half,-.111),(half,-.111),(half,-.043),(-half,-.043))]
    m.patch(verts,BOX,[tint(glass,.759),tint(glass,.866),glass,glass,
                       tint(glass,1.209),glass,glass,glass],GLASS)
    m.box((x,y-.125,z-high*.53),(wide+.264,.231,.115),WOOD,OAK)
    m.box((x,y-.121,z),(.067,.06,high+.039),IVORY)
    m.box((x,y-.123,z+high*.153),(wide+.044,.069,.082),IVORY)
    if not show:return
    m.box((x,y-.102,z+high*.536),(wide+.256,.227,.112),trim,OAK)
    m.box((x,y-.106,z+high*.579),(wide+.327,.286,.076),CREAM)
    m.box((x,y-.135,z-high*.574),(wide+.131,.196,.076),trim,OAK)
    if shutters:
        paint=R.choice(('687e43','42877b','a84434','247188'))
        for s in (-1,1):
            a=x+s*(wide*.665+.042)
            m.box((a,y-.122,z),(wide*.297,.094,high*.941),paint,OAK)
            for ratio in (-.317,0,.317):
                m.box((a,y-.17,z+high*ratio),(wide*.326,.052,.065),trim if ratio else tint(paint,.76),OAK)
    if R.random()<.37:
        m.box((x,y-.27,z-high*.581),(wide+.21,.39,.221),trim,OAK)
        m.box((x,y-.323,z-high*.536),(wide+.261,.374,.091),TAN,OAK)
        m.ball((x,y-.29,z-high*.44),(wide*.61,.25,.21),'629439',LEAF,5,2,.15)
        m.box((x,y-.339,z-high*.439),(wide*.94,.218,.162),VINE,LEAF)
        tint1=R.choice(('ff89b2','ef4b67','ffd857','bbe9ff'))
        for i in range(5):
            m.ball((x+(i-2)*.22,y-.43,z-high*.36+R.random()*.07),.103,tint1,FLOWER,4,2)


def rose_light(m,y,z,r,trim):
    """阁楼的小圆窗。斜十字压条与方形外箍的暗边让它在远景仍有清晰轮廓。"""
    center=V((0,y,z))
    for depth,rad,shade,kind in ((.086,r*1.21,trim,OAK),(.136,r,TAN,OAK),
                                 (.166,r*.825,'337394',GLASS)):
        m.tube(center+Y*(.178-depth),center-Y*depth,rad,shade,kind,n=12)
    for j in (1,3):
        v=ring(j*pi*.25,r*.883)
        m.beam(center-v-Y*.187,center+v-Y*.187,.083,IVORY)
    m.ball(center-Y*.207,.106,BRASS,GOLD,6,2)


def gable(m,a,b,z,h,trim,level,style):
    """在梁架内留出完整采光口。住宅分月窗、双联窗、尖顶窗与彩木山花。"""
    y=-b-.066
    # 主木撑只在窗侧受力；屋脊垂柱在窗楣上截止，避免木梁穿过窗芯。
    if h<=1.61:
        m.box((0,y,z+.437*h),(.102,.16,h*.851),trim,OAK)
        return
    slot=style%4
    crown=z+h*.625
    if slot==1:
        crown=z+.714*h
        rose_light(m,y-.036,z+h*.398,min(h*.188,.659),trim)
    elif slot==2:
        crown=z+min(h*.593,2.106)
        for s in (-1,1):
            arch(m,(s*.413,y-.115,z+.287),.757,crown-z-.389,.11,trim,
                 '327294' if level else '36719c',True,level,.103)
    else:
        crown=z+min(h*.607,2.353)
        arch(m,(0,y-.106,z+.347),1.176,crown-z-.425,.139,trim,
             '2e527b' if slot==0 else 'f5bc63',True,level,.186)
    # 横梁顺着两侧坡度收短，使迎光面的浅木刻边有完整的收头。
    rail=2*a*(1-(crown-z)/h)+.157
    m.box((0,y,crown),(rail,.181,.15),trim,OAK)
    m.box((0,y+.008,(crown+z+h)*.5),(.147,.189,z+h-crown+.058),trim,OAK)
    if slot==3:
        m.box((0,y-.046,z+.227),(a*1.57,.164,.116),TAN,OAK)
    for s in (-1,1):
        u=min(a*.364,1.085)
        upper=z+h*(1-u/(a+.164))
        m.box((s*u,y-.019,(z+upper)*.5),(.117,.238,upper-z),trim,OAK)
        p1,p2=(s*(a-.393),y-.043,z+.067),(s*u,y-.043,z+.405*h)
        if slot==1 or slot==3:
            p1=(s*a*.706,y-.044,z+.326*h)
            p2=(s*u,y-.044,z+.046)
        m.beam(p1,p2,.147,trim,OAK)
    if level:
        m.box((0,y-.173,crown-.102),(rail*.893,.275,.076),TAN,OAK)
        m.box((0,y-.166,crown+(z+h-crown)*.192),(.262,.166,.262),BRASS,GOLD,slope=45)
        for s in (-1,1):
            m.box((s*u,y-.106,z+.211),(.272,.196,.386),WOOD,OAK)
            m.ball((s*u,y-.228,z+.266),.074,BRASS,GOLD,5,2)


def pitched(m,w,d,z,h,wall,trim,roof,detail,style=0):
    """斜坡面下方的山墙按瓦片斜率封顶。屋檐向外挑，背面也有完整的收边。"""
    a,b=w*.5,d*.5
    small=h<1.61
    edge=.246 if small else .428
    height=z+.043+(h+.08)*edge/(a+edge)
    for s in (-1,1):
        m.panel([(-a,s*b,z),(a,s*b,z),(a,s*b,height),(0,s*b,z+h+.131),(-a,s*b,height)],
                wall,PLASTER)
        m.panel([(s*a,-b,z),(s*a,b,z),(s*a,b,height),(s*a,-b,height)],wall,PLASTER)
        m.box((s*(a+edge-.057),0,z-.018),(.158,d+.986,.219),trim,OAK)
        for j in (-1,1):
            m.beam((s*(a+edge-.01),j*(b+.357),z-.165),(0,j*(b+.357),z+h-.085),.199,trim,OAK)
        m.panel([(s*(a+edge),-b-.46,z+.06),(s*(a+edge),b+.46,z+.06),
                 (0,b+.46,z+h+.14),(0,-b-.46,z+h+.14)],tint(roof,(.87,1.057)[s>0]),TILE)
        m.beam((s*(a+edge+.033),-b-.542,z+.064),(0,-b-.542,z+h+.137),
               .144,tint(roof,1.217),TILE)
        if detail:
            m.beam((s*(a+edge-.265),-b-.317,z-.038),(0,-b-.317,z+h-.316),.149,IVORY)
            for j in (-1,0,1):
                yy=j*(b-.431)
                m.beam((s*(a-.051),yy,z-.468),(s*(a+edge-.072),yy,z-.036),.119,trim,OAK)
            # 近屋加一排檐底阴影和横向铜饰。
            m.box((s*(a+edge-.184),0,z+.018),(.389,d+.511,.128),DARK,OAK)
            m.box((s*(a+edge+.026),0,z+.061),(.083,d+.999,.098),TAN,OAK)
            m.ball((s*(a+edge-.105),-b-.45,z-.051),.139,BRASS,GOLD,6,3)
    m.box((0,0,z+h+.112),(.222,d+1.04,.214),roof,TILE)
    if detail and style%2!=0:
        m.ball((0,-b-.537,z+h+.223),.183,BRASS,GOLD,8,3)
        for s in (-1,1):
            m.beam((0,-b-.517,z+h+.066),(s*.351,-b-.517,z+h+.581),.114,trim,OAK)
    gable(m,a,b,z,h,trim,detail,style)


def lintel(m,w,d,style,trim):
    """临街窗下的挑台和短遮阳篷只给前排店铺，二层保留视线。"""
    y=-d*.5
    color=('30867c','ba483c','397ca2','ce6c30')[style%4]
    if style%3!=1:
        # 手工分色的八片帆布，外沿垂下圆弧状裙边。
        r=w*.413
        for i in range(9):
            x=-r+2*r*i/9
            x1=x+2*r/9
            dye=color if i%2==0 else EDGE
            out=V((0,y-.879,2.329))
            a,b=out+X*x,out+X*x1
            m.panel([(x,y-.019,2.674),a,b,(x1,y-.019,2.674)],
                    [tint(dye,.81),dye,dye,tint(dye,.81)],SILK)
            m.panel([a,a-Z*.079,(a+b)*.5-Z*.221,b-Z*.079,b],
                    [dye,dye,tint(dye,.835),dye,dye],SILK)
        m.beam((-r-.089,y-.828,2.318),(r+.089,y-.828,2.318),.099,trim,OAK)
        for s in (-1,1):
            m.beam((s*(r-.127),y-.027,1.954),(s*(r-.127),y-.821,2.325),.081,trim,OAK)
    if style%2==0:
        r=w*.46
        z=3.252
        m.box((0,y-.399,z),(2*r,.843,.16),trim,OAK)
        m.box((0,y-.46,z+.087),(r*2+.058,.75,.102),TAN,OAK)
        m.beam((-r,y-.768,z+.679),(r,y-.768,z+.679),.071,trim,OAK)
        for i in range(11):
            x=r*(i-5)*.195
            m.box((x,y-.757,z+.348),(.086,.109,.654),BROWN,OAK)
            if i%5==0:m.ball((x,y-.753,z+.702),.102,BRASS,GOLD,5,2)
        for s in (-1,1):
            m.beam((s*r*.81,y-.048,2.744),(s*r*.81,y-.743,3.221),.133,trim,OAK)


def chimney_stack(m,p,h,style,trim):
    """青石烟囱从后坡穿出，避开前半坡的老虎窗。压檐和烟管都坐落在实际承台上。"""
    x,y,z=p
    top=z+h*.465
    m.box(p,(.743,.867,h*.93),ROCK,BRICK)
    m.box((x,y,top-.273),(.779,.883,.164),TAN,OAK)
    m.box((x,y,top-.037),(.924,.984,.18),trim)
    m.box((x,y,top+.115),(.969,1.056,.177),CREAM)
    for j in range(1+style%2):
        dx=.218*(2*j-style%2)
        height=.334+.171*(j==0)
        m.lathe((x+dx,y,top+.16),[(0,.143),(height-.107,.142),(height-.09,.179),(height,.181)],
                CARMINE,TILE,6)


def dwelling(m,loc,yaw,w=5.6,d=6.3,floors=2,detail=True,slate=False,style=None):
    # 从宅基地选择立面样式，而不额外消耗花田、树木与飞燕共用的随机序列。
    if style is None:style=abs(round(2.31*loc[0]+loc[1]*1.71))%12
    wall=R.choice((WALL,CREAM,CHALK,'f8c993','f0d0a5','f8e5be'))
    trim=R.choice((BROWN,BEAM,'704338','633e38'))
    roof=R.choice((CARMINE,'b74c31','d96136','ed763f','b85443')) if not slate else NAVY
    step=2.82
    top=floors*step
    h=min(4.4,w*.64)*R.uniform(.85,1.22)
    with m.at(loc,yaw):
        m.box((0,0,top*.5-.42),(w,d,top+.84),wall,PLASTER)
        # 梯田建筑的承台一直埋入山坡，背光侧的墙脚单独着色。
        depth=min(5.1,loc[2]-.36)
        m.box((0,0,.373-.5*depth),(w+.23,d+.23,.746+depth),ROCK,BRICK)
        for s in (-1,1):
            for j in (-1,1):
                m.box((s*w*.5,j*d*.5,top*.5),(.22,.22,top-.043),trim,OAK)
        for level in range(floors):
            z=step*level
            cornice(m,w,d,z+step-.04,trim,detail)
            for sign in (-1,1):
                x=sign*min(w*.5-1.11,max(w*.279,1.668))
                window(m,x,-d*.5,z+1.4,1.05,1.51,detail,trim,w>=5.5)
                if level and detail:
                    m.beam((sign*(w*.5-.137),-d*.5-.023,z+.119),
                           (sign*w*.393,-d*.5-.023,z+step-.138),.126,trim,OAK)
            if level==0 and detail:
                arch(m,(0,-d*.5-.14,z+.025),1.5,2.34,.125,TAN,trim,False)
                for s in (-1,1):
                    m.ball((s*.139,-d*.5-.185,.985),.085,BRASS,GOLD,7,3)
                    m.box((s*.437,-d*.5-.166,.48),(.39,.122,.073),DARK,OAK)
                m.box((0,-d*.5-.136,.011),(1.861,.811,.188),CREAM)
                lintel(m,w,d,style,trim)
            else:
                m.box((0,-d*.5-.06,z+step*.5),(.16,.125,step-.067),trim,OAK)
            for s in (-1,1):
                with m.at((s*w*.5,0,z),s*90):
                    if detail or s==(1 if yaw<21 else -1):
                        for j in (-1,1):
                            window(m,j*d*.25,0,1.44,1.03,1.45,False,trim)
                        m.box((0,-.054,step*.491),(.131,.127,step-.122),trim,OAK)
        pitched(m,w,d,top,h,wall,trim,roof,detail,style)
        if R.random()>.16:
            chimney=(R.choice((-1,1))*w*.26,R.uniform(.269,.352)*d,top+h*.68)
            chimney_stack(m,chimney,h,style,trim)
        if detail:
            for side in (-1,1):
                with m.at((side*w*.328,-d*.171,top+h*.314),side*90,.86 if h<3.18 else 1):
                    m.box((0,.077,.141),(1.556,1.792,1.891),wall,PLASTER)
                    window(m,0,-.826,.472,.73,.814,False,trim)
                    pitched(m,1.6,1.55,1.036,.945,wall,trim,roof,False)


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
    # 湖岸仰视时也要看清帆尖和花架之间的天空。三座磨坊共用新的塔身比例，
    # 上移顶层和主轴、降低花廊，再收短帆骨。轴承尺寸与扇面的轴向净空不变。
    m=Form('Mill_'+name)
    with m.at(loc,yaw,scale):
        m.lathe((0,0,0),[(-.9,5.1),(.58,5.12),(.72,4.93),(6.02,4.1),
                         (6.90,4.01),(12.25,3.54),(18.18,3.25)],CREAM,BRICK,32)
        for h,r,col in ((.72,5.06,TAN),(6.4,4.53,DARK),(7.1,4.26,BROWN),
                         (11.86,3.83,BEAM),(16.42,3.62,BROWN),(18.05,3.82,DARK)):
            m.trim((0,0,h),r,.29,col,OAK,32)
        m.lathe((0,0,18.12),[(0,4.44),(.31,4.02),(2.17,2.39),(4.73,.83),(6,.16)],CARMINE,TILE,32)
        m.trim((0,0,18.19),4.48,.27,CLAY,TILE,32)
        m.trim((0,0,22.81),.84,.19,BRASS,GOLD)
        peak(m,0,0,23.83,2.1,1.3,True)
        # 上层木骨架由相邻斜撑连成菱形。
        for i in range(12):
            with m.at((0,0,0),i*30):
                m.beam((0,-4.05,7.0),(0,-3.32,18.03),.20,BEAM,OAK)
                m.beam((0,-3.74,11.94),(.94,-3.34,16.4),.182,BROWN,OAK)
                m.beam((0,-3.74,11.94),(-.94,-3.34,16.4),.182,BROWN,OAK)
            if i<5 or i>7:
                with m.at((0,0,0),i*30+15):
                    arch(m,(0,-3.98,8.32),1.04,2.38,.132,BROWN)
                    arch(m,(0,-3.7,12.84),.89,2.41,.125,TAN)
        # 阳台上的护栏、支撑、吊兰及紫藤。
        m.lathe((0,0,-1.1),[(7.43,5.65),(7.67,5.79),(7.79,5.74)],TAN,OAK,32)
        for i in range(20):
            with m.at((0,0,-1.1),i*18):
                rails(m,-.88,.88,-5.54,7.80,1)
                m.beam((0,-4.35,5.53),(0,-5.47,7.53),.195,DARK,OAK)
                if i%2==0:
                    arch(m,(0,-4.71,3.19),1.05,1.68,.146,WOOD)
                if detail and (i<7 or i>13) and i%3!=1:
                    m.box((0,-5.7,7.98),(1.7,.42,.5),BEAM,OAK)
                    for j in range(7):
                        x=(j-3)*.26
                        m.ball((x,-5.82,8.28+R.random()*.14),(.43,.31,.34),
                               R.choice(('58914b','94be52','65af58')),LEAF,5,3,.16)
                        length=R.randint(2,7)
                        end=8.14-.215*(length-1)
                        m.tube((x,-6.013,8.193),(x,-6.013,end-.02),.023,'6c953a',LEAF,n=5)
                        for t in range(length):
                            r=.17*(1-.59*t/length)
                            m.ball((x+.05*sin(t),-6.02,8.14-.215*t),(r,r,r*1.4),
                                   R.choice(('c69af8','b892e6','9764d7','e5b8ff')),
                                   FLOWER,5,2,.1,.044*t)
        # 垂藤最远探到约 6.2 米。把整套翼面移到花架前方，而非仅缩短最下端的木条。
        # 轴套从塔身延伸到轮毂，附加三角承力臂，末端比旋转的铜盘略细。
        hub=6.94
        h=17.14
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
        m.trim((0,0,4.44),4.62,.19,WOOD,OAK,32)
        pivot=m.mx @ V((0,-hub,h))

    sails=Form('Sails_'+name,pivot=pivot,sun=False)
    with sails.at(pivot,yaw,scale):
        # 四片布帆围绕横轴旋转。布面在木条间略有鼓起，并带有浅金色的补强缝。
        for k in range(4):
            angle=radians(43+90*k)
            along,edge=ring(angle),ring(angle-pi/2)
            def pt(u,v,d=0):
                # 保持根部与铜轴咬合，沿展长压缩外框和横肋，帆尖仍保留醒目的宽边。
                return along*(.68+(u-.68)*.85)+edge*(v*.94)+Y*d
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

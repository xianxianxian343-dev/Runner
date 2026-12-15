"""观景台前景。弧形草叶、花丛和伸到镜头上方的枝叶全为几何体，风权重沿茎传递。"""
from forms import *
from math import exp

LAND='01 · 观景台'


def ground(x,d):
    dip=exp(-((x+2.67)**2)*.59)
    # 右侧为全身衣装的落脚区。缓坡略高，保证后脚在宽屏和窄屏上都有草地衬底。
    bank=.405*exp(-.36*(x-.06)**2-.148*(d-7.81)**2)
    return (11.16+bank-.133*d-.034*(d-5.98)**2+.074*sin(.87*x+1.1*d)+.039*cos(2*x-.87*d)
            +.131*cos(.6*x-.3)-.26*dip+.13*max(0,-x-3))


def foliage(m,foot,tip,side,width,root,bright,amount=.7,vein=False):
    """四折的叶面包含中央叶脉和透光边缘。叶基固定，叶尖处的随风摆幅最大。"""
    d=tip-foot
    up=d.normalized().cross(side).normalized()
    p=foot+d*.49
    left,right=p-side*width,p+side*width
    back=p+up*width*.34
    tail=.39*width*side
    # 叶脉嵌在叶片分界中，风动时与两侧共享顶点，不再需要一张悬在面上的薄片。
    vein_width=.036*width if vein else 0
    right_edge=7 if vein else 3
    points=[foot,left-d*.13,right-d*.13,back-side*vein_width,p+d*.23-tail,p+d*.23+tail,tip]
    faces=[(0,3,1),(0,2,right_edge),(1,3,4),(2,5,right_edge),(3,6,4),(right_edge,5,6)]
    colors=[root,root,blend(root,bright,.53),blend(root,bright,.39),bright,bright,bright]
    weights=[.12,.39,.39,.53,.63,.63,1]
    if vein:
        points.append(back+side*vein_width)
        faces.extend(((0,7,3),(3,7,6)))
        colors.append(tint(bright,1.09))
        weights.append(.53)
    m.patch(points,faces,colors,LEAF,[w*amount for w in weights])


def blade(m,pos,h,slope,shade,pigment):
    angle=R.uniform(-1.27,1.31)
    side=V((cos(angle),sin(angle),0))*R.uniform(.045,.101)*h
    middle=pos+V((slope*.36,.015,h*.56))
    top=pos+V((slope,R.uniform(-.16,.16)*h,h))
    wind=.63*h
    m.patch([pos-side,pos+side,middle+side*.71,middle-side*.71,top],
            [(0,1,2,3),(3,2,4)],
            [shade,shade,pigment,pigment,tint(pigment,1.11)],GRASS,
            [0,0,.36*wind,.36*wind,wind])


def aster(m,p,h,tone,orange=False):
    """向着水面抬起的风车形花冠。近处用双层面表现花瓣回卷，远处只保留色块。"""
    top=p+V((R.uniform(-.38,.26)*h,-.057*h,h))
    w=.45*h
    m.tube(p,top,.007,'83aa38',GRASS,.004,4,False,[0]*4+[w]*4)
    for i in range(3):
        q=p.lerp(top,.2*i+.09)
        dir=circle(i*2.44+.71*sin(p.x*15+p.y*8),.28*h)
        foliage(m,q,q+dir+Z*h*.22,dir.cross(Z).normalized(),h*.076,'478746','9ac832',w)
    r=h*R.uniform(.152,.258)
    a=V((R.uniform(-.62,.44),R.uniform(-1,-.48),R.uniform(.44,.78))).normalized()
    x,y=orthogonal(a)
    if orange:
        count=5
        for i in range(count):
            t=TAU*i/count
            u,v=(x*cos(t)+y*sin(t))*r,(y*cos(t)-x*sin(t))*r
            m.patch([top-a*.011,top+u*.45-v*.36,top+u*1.03-v*.09+a*.24*r,
                     top+u*.93+v*.43+a*.31*r,top+u*.64+v*.56+a*.16*r,top+u*.5+v*.07],
                    [(0,1,5),(1,2,5),(2,3,5),(3,4,5),(4,0,5)],
                    ['941e43','ed392d','ff8045',tone,tint(tone,1.11),'ff542d'],FLOWER,w)
    else:
        m.flower(top,r,a,tone,'f4b83d',R.choice((7,8,9)),R.random()*TAU,w)
    m.ball(top+a*r*.058,r*(.28 if orange else .21),'ffcb44',FLOWER,8,3,.11,w)


def lavender(m,p,h):
    d=V((R.uniform(-.26,.24)*h,R.uniform(-.08,.08),h))
    m.tube(p,p+d,.009,'538543',GRASS,.004,4,False,[0]*4+[.41*h]*4)
    for i in range(12):
        t=i/12.
        size=h*(.067-.036*t)
        pt=p+d*(.43+t*.6)+circle(i*2.513,size*.88)
        col=blend(R.choice(('5b56c6','8650c8','4a71c7')),'f8caf9',t*.87)
        m.ball(pt,(size,size,1.32*size),col,FLOWER,4,2,.16,(.16+t*.28)*h)


def hillside():
    turf=Form('Field_Turf',LAND,smooth=True,sun=False)
    blades=Form('Field_Grass',LAND,sun=False)
    spring=Form('Buds_Windwheel',LAND,sun=False)
    rocks=Form('Field_Moss',LAND,sun=False)
    pts,faces,colors=[],[],[]
    for i in range(66):
        x=-16+i*.39
        for j in range(41):
            d=2.8+j*.35
            a=len(pts)
            pts.append((x,d,ground(x,d)))
            light=.53+.39*sin(x*.81+d*.58)+.11*sin(d*1.53-x*1.21)+R.uniform(-.092,.092)
            if x<-5:light-=.31
            colors.append(blend('529140','bee04b',light))
            if i and j:
                faces.extend(((a-42,a-1,a),(a-42,a,a-41)))
    turf.patch(pts,faces,colors,GRASS)
    for i in range(15):
        x=R.choice((R.uniform(-9,-3.61),R.uniform(1.78,4.7)))
        d=R.uniform(4.8,8.42)
        s=R.uniform(.19,.67)
        p=V((x,d,ground(x,d)-s*.32))
        rocks.ball(p,(1.39*s,s,s*.82),'ece0c4',RIDGE,8,4,.19,0,-14,'7e9388')
        rocks.ball(p+Z*(s*.47),(s,.84*s,s*.43),'b0d852',GRASS,7,3,.18,0,-14,'5da047')
    # 三角形草叶按丛生长。过近、不在取景框里的草不浪费顶点。
    for j in range(1660):
        d=R.uniform(3.12,9.97)
        x=R.uniform(-1.31,.55)*d
        if x<-13:continue
        t=.51+.34*sin(x*.81+d*.58)+.15*sin(d*2.53-x*.42)
        base=blend('316e45','8bb42c',t)
        leaf=blend('68a13c','d4ec51',t+R.uniform(-.21,.28))
        h0=R.uniform(.053,.26)
        if abs(x)<.94:h0*=.53
        for k in range(R.randint(3,6)):
            px=x+R.uniform(-.14,.14)
            py=d+R.uniform(-.086,.086)
            h=h0*R.uniform(.62,1.27)
            blade(blades,V((px,py,ground(px,py)-.018)),h,R.uniform(-.46,.68)*h,base,leaf)
    # 小花沿岸线平铺，画面下缘和两侧另外种植有完整枝叶的大花。
    for i in range(435):
        d=R.uniform(4.32,9.2)
        x=R.uniform(-1.24,.54)*d
        p=V((x,d,ground(x,d)+R.uniform(.041,.14)))
        size=R.uniform(.017,.059)
        spring.flower(p,size,(0,-1,1),R.choice(('fff7e0','ffdf70','fff9e9','ffe85e','b0cbfc')),
                      'f0ae3c',5,R.random()*TAU,.08)
    for x,d,h in ((-5.17,4.72,.55),(-3.86,4.81,.44),(-2.46,5.1,.41),(-1.22,5.52,.21),
                  (-.58,5.13,.17),(1.06,4.16,.28),(1.91,4.15,.54),(2.17,5.05,.47),(3.17,7.37,.62),
                  (-6.53,7.57,.57),(-3.24,6.43,.36),(-4.59,6.52,.29)):
        for i in range(16):
            xx=x+R.uniform(-.66,.69)
            dd=d+R.uniform(-.48,.47)
            p=V((xx,dd,ground(xx,dd)-.021))
            scale=h*R.uniform(.56,1.26)
            if i<4 and abs(x)>1.65:
                lavender(spring,p,scale*1.19)
            elif i<9 and i>5:
                aster(spring,p,scale,'ff653c',True)
            else:
                aster(spring,p,scale,R.choice(('fffbe9','fffdef','ffefc6','ffde51')))


def arbor():
    """左侧树干弯出画面，用平行的两根枝条框住天空。枝叶投下的明暗由远近色温区分。"""
    bark=Form('Field_Boughs',LAND,sun=False)
    leaves=Form('Buds_Leaves',LAND,sun=False)
    def branch(start,span,width,angle,level):
        a=radians(angle)
        way=V((cos(a),.23+R.uniform(-.34,.31),sin(a)))
        end=start+span*way
        bark.tube(start,end,width,'765439',OAK,width*.71,7)
        if level>0:
            branch(end,span*.73,width*.71,angle+R.uniform(-26,17),level-1)
            branch(start.lerp(end,.74),span*.58,width*.48,angle+R.uniform(-51,-26),level-1)
        if level<=2:
            for i in range(4):
                root=start.lerp(end,i/4)
                for s in (-1,1):
                    close=1 if s==1 else .82
                    time=a+R.uniform(-2.32,.56)
                    h=R.uniform(.16,.31)*close
                    tip=root+V((cos(time),(.59+.165*cos(time*4+root.x*3+i))*s,sin(time)))*h
                    side=V((-sin(time),R.uniform(-.17,.31),cos(time))).normalized()
                    b=R.random()+.18*(root.x+2.1)
                    lower=blend('155450','8eae2d',b)
                    lighter=blend('38814c','f2ec47',b+.14)
                    foliage(leaves,root,tip,side,h*.34,lower,lighter,R.uniform(.31,.73),True)
    bark.tube((-5.57,3.94,9.65),(-5.05,4,14.36),.52,'61493b',OAK,.37,13)
    for i in range(6):
        branch(V((-5.45,4.0+.26*i,14.18+.145*i)),1.19+.03*i,.083+R.uniform(0,.077),
               (49,32,24,17,21,41)[i],4)
    for i in range(4):
        branch(V((-5.03,3.89+.17*i,13.74+.079*i)),.70,.085,(30,-8,2,14)[i],3)

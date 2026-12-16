"""湖岸、阶地和旧城街区。留出风车与钟楼之间的天空，沿崖缘安排矮屋和树群。"""
from itertools import combinations
from roofs import *
from belfry import ramparts, cathedral, bastion


CANOPIES=(
    ('407f52','91bf44','cef071'),
    ('346c57','469a51','aad643'),
    ('3d7c57','7dac3f','cddd53'),
    ('5a9050','9ec34f','ffe375'),
    ('406f51','609d54','bcd957'),
)


def tree(m,point,height,slim=False,detail=False,pink=False):
    scale=height/5.8
    low,leaf,tip=R.choice(CANOPIES)
    if pink:
        low,leaf,tip='ac5e70','f89aba','ffc5bd'
    with m.at(point,R.uniform(-175,175),scale):
        m.tube((0,0,-.42),(.12,.15,4.82),.34,BROWN,OAK,.11,6)
        if slim:
            m.ball((.05,.03,3),(.89,.82,2.32),leaf,LEAF,6,5,.10,.17,3,low)
            m.ball((.07,.04,4.46),(.66,.73,1.78),tip,LEAF,6,4,.08,.23,4,leaf)
            return
        m.ball((0,0,3.61),(2.37,2.07,1.82),leaf,LEAF,7,4,.17,.15,0,low)
        for j in range(7 if detail else 4):
            a=TAU*j/6+.15
            dest=circle(a,1.21+R.uniform(-.46,.37))+Z*(R.uniform(3.17,4.44))
            if j==0: dest = V((.12,.26,4.9))
            if detail:
                m.tube((0,0,1.68),dest,.16,BEAM,OAK,.075,5)
            size=R.uniform(.94,1.46)
            col=blend(leaf,tip,R.uniform(.12,.98))
            m.ball(dest,(1.18*size,size,.95*size),col,LEAF,6,3,.16,.29,-9,low)
            if detail:
                # 一圈有真实轮廓的碎叶打散树冠边缘。
                for k in range(9):
                    radial=circle(k*2.4,size*R.uniform(.75,1.07))
                    up=Z*R.uniform(-.21,.86)*size
                    pos=dest+radial+up
                    drift=radial.normalized()*.19
                    m.panel([pos-drift-Z*.24,pos+Y*.21+drift,pos+Z*.22,pos-Y*.21-drift],col,LEAF,[.32,.44,.53,.47])


def ledge(m,c,rx,ry,top,base=-2.,n=32,grass='93bd42',rock='abb092',roughness=.085):
    """用不同斜率的岩层包住岛侧，下宽上窄。起伏只影响崖面，不让房屋悬空。"""
    verts=[]
    cols=[]
    wobble=[R.uniform(-roughness,roughness) for i in range(n)]
    for k,(height,size,color) in enumerate(((base,1.085,'72847c'),(.2*top,1.03,rock),
            (.68*top,.98,'d2c5a5'),(top-.61,.94,rock),(top,.94,grass))):
        for i in range(n):
            a=TAU*i/n
            r=(size+wobble[i])*(1+R.uniform(-.018,.018))
            verts.append(V(c)+V((rx*r*cos(a),ry*r*sin(a),height+R.uniform(-.13,.13))))
            cols.append(tint(color,R.uniform(.88,1.10)))
    faces=[]
    for j in range(4):
        for i in range(n):
            p=j*n+i
            q=j*n+(i+1)%n
            faces.extend(((p,q,q+n),(p,q+n,p+n)))
    verts.append(V(c)+Z*top)
    cols.append(grass)
    for i in range(n):
        faces.append((4*n+i,4*n+(i+1)%n,len(verts)-1))
    m.patch(verts,faces,cols,RIDGE)


def plot(build,m,*args):
    """静态合批前记录独立宅基，留给交叉检查。城墙本体和连体角楼仍是同一组。"""
    first,face=len(m.v),len(m.f)
    build(m,*args)
    m.plots.append((first,len(m.v),face,len(m.f)))


def check_plots():
    """按实际面片建立包围盒层次结构。风车的转动部分另用连续扫掠体核验。"""
    sites=[]
    for m in FORMS:
        ranges=m.plots
        if m.name.startswith('Mill_') or m.name in ('Basilica','Lakeside_Stone'):
            ranges=[(0,len(m.v),0,len(m.f))]
        for index,(first,end,face,last) in enumerate(ranges):
            panels=[tuple(k-first for k in f) for f in m.f[face:last]]
            tree=BVHTree.FromPolygons(m.v[first:end],panels,epsilon=.01)
            sites.append((m.name+' #'+str(index+1),tree))
    tests=0
    for (a,tree),(b,other) in combinations(sites,2):
        if tree.overlap(other):
            raise RuntimeError(f'检查 {a} 与 {b} 的檐口、地基或角楼，有两组面片相交。')
        tests+=1
    print(f'独立建筑 {len(sites)} 组，完成 {tests} 次交叉检查。',flush=True)


def shore():
    land=Form('Cliffs_Rosebank','03 · 湖岸')
    plants=Form('Orchards','03 · 湖岸',smooth=True)
    rocks=Form('Tumbled_Stone','03 · 湖岸')
    ledge(land,(-49,105,0),42.2,42,6.42,roughness=.038)
    ledge(land,(-48.8,118,0),35.9,33.2,10.32,4)
    ledge(land,(-30,132,0),21,26,13.2,6)
    ledge(land,(-66,114,0),22,17,14.75,6)
    ledge(land,(-18,87,0),15,23.2,5.14,roughness=.061)
    ledge(land,(-12.6,95,0),9.21,16.3,6.11,roughness=.03)
    ledge(land,(-38,74,0),17.65,16,6.51,roughness=.034)
    ledge(land,(-70,69,0),19.56,27,6.89)
    ledge(land,(49,121,0),21.21,16.92,7.45)
    ledge(land,(64,131,0),24,35.6,14.63)
    # 把直墙藏在成组的礁石、苔与花木内。正中水门需要保留视线。
    for i in range(143):
        if i<60:
            x=R.uniform(-72,-22)
            d=54.32+.456*(x+27.9)+.008*(x+27.9)**2
            if -33.2<x<-25.92:continue
        else:
            a=R.uniform(-1.61,.19)
            x=-19+16.24*cos(a)
            d=84+23.4*sin(a)
        p=V((x,d+R.uniform(-1.1,1.31),-.39))
        size=R.uniform(.61,2.4)
        if i%4==0:size*=1.34
        rocks.ball(p,(size*1.18,size,1.4*size),R.choice(('bcb5a3','8f9b8a','a29e93','cfba9c')),
                   RIDGE,6,3,.26,R.uniform(-.04,.04),R.uniform(-25,23),'6d8875')
        if i%2==0:
            thicket(plants,p+Z*size*.98,size*.76,i%5==0)
    # 由小到大衔接的树列，挡住建筑群底部的规则分界。
    for row in range(3):
        for i in range(28):
            x=-84+2.76*i+R.uniform(-.65,.65)
            depth=69+row*18.7+R.uniform(-4,6)
            if row==0 and (x>-40 or x<-62):
                continue
            tree(plants,(x,depth,(5.2,6.35,9.71)[row]),R.uniform(2.8,7.5),i%3==0,False,i%12==4)
    for x,d,z,h in ((-42,61,3,5),(-23,66,3.55,4.27),(-10.1,75.6,3.8,5.43),
                    (-6.3,80.3,3.54,8),(-4.3,90,4,5.2),(-38.3,69.2,6,5.61),
                    (-26.6,72.2,4.34,5.19),(-20.6,71.5,5.1,4.29),(-41.7,79.1,5.8,10.8)):
        tree(plants,(x,d,z),h,h>6,True,h==5.19 or h==5)
    for i in range(53):
        a=R.uniform(-pi,pi)
        tree(plants,(49+R.uniform(6,18)*cos(a),121+R.uniform(4,15)*sin(a),6.79),
             R.uniform(4.27,9.68),i%4==0)
    # 爬墙花和吊藤从城垛延伸到水面。
    with plants.at((-28.7,56.7,0),25):
        for x in (-36,-23,-21,-18,-17,-13,-9,-7,-3.38,3.39,7.49,9.51,14.23,15.12,22):
            d=max(0,abs(x)-5.46)*.285-1.87
            for k in range(3):
                p=V((x+R.uniform(-.66,.76),d+R.uniform(-.11,.65),R.uniform(5.81,6.74)))
                # 门边花枝托在铜灯上方，灯罩要能从湖对岸完整读出。
                size=R.uniform(.72,1.41)
                if abs(x)<4:
                    p.z+=.316
                    size*=.797
                thicket(plants,p,size,k==1)
                if k==1:
                    vine(plants,p,R.uniform(1,4.6),x>0)
            if abs(x)>6:
                thicket(plants,V((x,d-.81,.37)),R.uniform(.86,1.65),True)
    for pt in ((-39,62,6.37),(-35.4,63,6.7),(-24.53,65.14,5.56),(-21.8,68,4.47),(-13.52,68,4.48),
               (-11.14,73.81,5.12),(-5.98,81.4,5.18),(-4.45,84.24,4.12)):
        thicket(plants,V(pt),2.68,True)
        tree(plants,pt,R.uniform(4.49,6.21),False,True)

    # 宽屏能看到桥尾背后的高岸。分两层石台、庄园、垂藤和浅水礁石打散平整的悬崖。
    # 使用独立随机状态，不影响旧城、云层和近景花田。
    previous=R.getstate()
    R.seed(872)
    ledge(land,(60,114,0),16.72,21.31,5.81,roughness=.065)
    ledge(land,(51,111,0),12.31,12.07,4.21,roughness=.061)
    for i in range(42):
        x=39+i*1.067+R.uniform(-.6,.6)
        d=92.61+.0128*(x-67)**2 + R.uniform(-1.09,1.53)
        size=R.uniform(.67,2.93)
        p=V((x,d,-.39))
        rocks.ball(p,(1.38*size,size,1.52*size),'a6aba2',RIDGE,7,4,.17,0,0,'608273')
        if i%2==0:thicket(plants,p+Z*size*1.02,size*.88, i%4==0)
        if i%3==0:
            height=R.uniform(4.36,7.68)
            p2=V((x,d+4.83,height))
            rocks.ball(p2-Z*height*.56,(2.84,4.32,height*.77),'b7b396',RIDGE,7,4,.16,0,0,'7c9784')
            thicket(plants,p2,2.12,False)
            tree(plants,p2,R.uniform(3.4,7.71),i%2==0,True,i%11==0)
    for i in range(34):
        x=48.1+i*.91
        d=107.35+.036*(x-64)**2+R.uniform(-1.1,4.92)
        tree(plants,(x,d,14.02),R.uniform(3.47,9.21),i%3==1,False,i%9==0)
        if i%3==0:
            thicket(plants,V((x,d-5.13,12.61)),R.uniform(1.91,3.72),i%2==0)
    for i in range(20):
        x=-82.71+1.79*i
        d=52.13+R.uniform(-.96,3.18)
        if x< -64:
            thicket(plants,V((x,d,5.94)),R.uniform(1.37,2.56),i%2==1)
            tree(plants,(x,d,6.26),R.uniform(3.81,7.36),False,i%2==0,i%5==0)
    for x,d,h,yaw in ((54.24,118.08,14.56,19),(64.89,113.23,14.47,-17),(70.34,120.53,14.51,-33)):
        plot(dwelling,land,(x,d,h),yaw,6.74,6.66,2,True,False)
    plot(bastion,land,73.5,112.53,14.21,2.17,12.78,True,True)
    R.setstate(previous)
    skiff('Lark',(-15.65,47.71,.05),-12,.74)
    skiff('Mallow',(33,82,.02),24,.86)


def skiff(label,pos,yaw,size):
    """小帆船的局部原点放在吃水线上，挂在湖面视差范围内。"""
    boat=Form('Skiff_'+label,'03 · 湖岸',pivot=pos,sun=False)
    with boat.at(pos,yaw,size):
        for s in (-1,1):
            for i in range(8):
                def hull(j,wide,high):
                    f=j*.25-1
                    return V((f*2.75,s*wide*(.23+.77*(1-f*f)),high+.44*f*f))
                low,high=hull(i,.42,-.31),hull(i,.86,.47)
                low2,high2=hull(i+1,.42,-.31),hull(i+1,.86,.47)
                boat.panel([low,low2,high2,high],['613c33','71422c','ac5b30','7a5036'],OAK)
                boat.beam(high,high2,.104,IVORY,OAK)
                boat.panel([high,high2,high2-Y*s*.865,high-Y*s*.865],TAN,OAK)
        boat.tube((0,0,.28),(0,0,5.49),.103,BROWN,OAK,.061,7)
        boat.beam((-2.07,0,.92),(1.55,0,.92),.082,WOOD,OAK)
        for s in (-1,1):
            for i in range(6):
                def canvas(u,v):
                    t=u/6
                    return V((s*(.084+v*(.79+t*1.47)*(1-.68*t*t)),.21*sin(v*pi)-.49*sin(t*pi),
                              1.08+t*(3.78 if s==1 else 3.24)-.25*v-.56*v*t))
                for j in range(3):
                    boat.panel([canvas(i,j/3),canvas(i,(j+1)/3),canvas(i+1,(j+1)/3),canvas(i+1,j/3)],
                               '26adaa' if i==1 or i==5 else 'fff7ce',SILK,[.23,.68,.71,.29])
        boat.panel([(0,0,5.39),(-1.26,.06,5.29),(-.13,0,4.95)],'fe8b4e',SILK,[0,1,.1])


def thicket(m,point,r,pink=False):
    low,sprout,tip=R.choice(CANOPIES)
    m.ball(point,(1.22*r,.87*r,.91*r),sprout,LEAF,7,4,.15,.15,0,low)
    for i in range(5):
        a=R.uniform(-.69,.65)
        c=point+V((R.uniform(-1,1),R.uniform(-.73,.26),a))*r
        b=.49*r
        color=blend(sprout,tip,R.uniform(.07,.91))
        m.ball(c,(b,b,b*.86),color,LEAF,6,3,.16,.18,0,low)
        for j in range(7):
            pos=c+circle(j*1.64,.85*b)+Z*b*R.uniform(-.4,.56)
            up=V((R.uniform(-.77,.77),-.1,R.uniform(.31,.86)))*b*.47
            side=V((up.z,b*.063*sin(i*4+j*.75),-up.x))*.47
            m.panel([pos-up,pos+side,pos+up,pos-side],
                    [sprout,color,tip,color],LEAF,[.1,.17,.26,.16])
            if pink and j%3==0:
                col=R.choice(('f4658b','ffe1c7','ff9eb6','ee91c5'))
                m.ball(c+V((R.uniform(-.4,.77),-.92,R.uniform(-.26,.68)))*b,
                       .25*b,col,FLOWER,4,2,slope=32*sin(i+j*.75+c.x*2.3))


def vine(m,p,length,purple):
    for i in range(4):
        q=p+V((.38*i-.72,-.58,0))
        drop=length*R.uniform(.49,1)
        for j in range(int(drop/.21)):
            c=q+V((sin(i+.51*j)*.119,.04*sin(j),-.22*j))
            col=R.choice(('4d8742','7fa636','4c9343','aac94d'))
            if purple and i==1: col=R.choice(('cf94f4','b581f1','9674d8'))
            m.ball(c,.32*(1-j*.129/drop),col,LEAF,4,2,.08,.17)


def neighborhood():
    mill((-31.3,70,6.3),22,1.01)
    # 将两架远景风车移至有完整支承面的台地，留出整圈帆叶和邻屋檐口的净空。
    mill((-68,111,14.61),43,.71,'Orchard',False)
    mill((57,135,14.53),-27,.72,'FarShore',False)
    cathedral()
    ramparts()
    # 近景的建筑保留窗框、花箱、瓦片和檐下细节。越过山脊后只保留外形。
    town=Form('Houses_Rosemarket')
    for i,(x,d,z,yaw,w,f) in enumerate((
        (-51.2,64.4,6.5,27,6.8,2),(-46.17,73.06,6.5,37,5.7,2),
        (-41.83,65.23,6.4,10,5.9,2),(-34.81,79.29,6.3,28,5.8,2),
        (-24.26,78.18,5.86,34,5.7,2),(-15.63,74.6,5,33,6.2,2),
        (-8.59,80.62,5.11,36,5.8,2),(-14.88,93.31,5.7,30,5.46,2),
        (-22.67,87.19,6.02,0,5.75,2),(-27.22,94.45,6.82,11,5.84,2),
        (-39.58,85.98,6.35,13,5.78,3),(-47.46,83.42,6,16,6.41,3))):
        # 依街景层次手选山花、窗型和雨篷颜色，移动宅基时仍保留各家立面。
        style=(8,6,3,1,8,1,10,3,9,1,5,9)[i]
        plot(dwelling,town,(x,d,z-.1),yaw,w,R.uniform(5.45,6.3),f,True,False,style)
    roofs=Form('Houses_Hill')
    # 经过檐口投影检查的台地修正量（横向、纵深、指定主立面朝向）。
    # 在旧街布局的基础上错开屋角，保留沿街自然起伏，也保留后续湖岸与花田的随机流。
    setback=(
        ((-1.07,.47,None),(-.25,.55,None),(-1.89,-2,None),(-1.32,-.4,17),(-.99,-1.89,None)),
        ((-.37,.01,-1),(-.17,-1.22,14),(.45,-.06,-7),(-.75,.08,15),(.30,5.16,None),
         (.05,1.25,None),(.01,6.56,None)),
        ((-.26,2.07,4),(.73,-4.91,85),(0,0,48),(0,0,5),(0,0,-7),(0,0,None)),
        ((-.27,-.1,19),(-.21,.8,81),(-.31,2.5,18),(-.3,-.05,79),(-.56,.24,76),(-2.04,-.53,7)))
    for tier in range(4):
        for i in range(9 if tier<3 else 11):
            x=-88+8.95*i+R.uniform(-.63,.63)
            y=78+tier*15.48+R.uniform(-3.45,4.6)
            if tier==0 and x>-52:continue
            if tier>1 and x>-42:continue
            if tier==1 and x>-27:continue
            z=6.28 if tier==0 else (9.88 if tier==1 else (13.96 if x<-49 else 10.12))
            if tier==2 and i in (2,3):
                x,y=((-72.89,117.89),(-60.49,117.26))[i-2]
            # 顺坡布置相邻宅基，错开远景每家檐口和窗台的高度。
            dx,dy,face=setback[tier][i]
            yaw=R.uniform(-33,91)
            plot(dwelling,roofs,(x+dx,y+dy,z-.319+.216*sin(i*1.62+tier*.71)),face if face is not None else yaw,
                     R.uniform(5.5,7.42),6.78,R.choice((2,2,3)),False,(i+tier)%7==0)
    for x,y in ((34.46,121.21),(47.73,110.88),(57.08,107.46),(39.12,130.11),(48.75,127),(60.97,126.64)):
        yaw=R.uniform(-68,22)
        plot(dwelling,roofs,(x,y,7.1),24 if x<36 else yaw,6.19,5.61,2,False)
    for x,d,z,sz in ((-52,91,7.32,1.9),(-81,112,10.37,2.73),(-6.5,95.83,5.55,1.9)):
        plot(bastion,roofs,x,d,z,sz,11.64,True,True)

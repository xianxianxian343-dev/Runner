"""湖岸、阶地和旧城街区。留出风车与钟楼之间的天空，沿崖缘安排矮屋和树群。"""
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
        for x in (-36,-23,-21,-18,-17,-13,-9,-7,-3.12,3,7.49,9.51,14.23,15.12,22):
            d=max(0,abs(x)-5.46)*.285-1.87
            for k in range(3):
                p=V((x+R.uniform(-.66,.76),d+R.uniform(-.11,.65),R.uniform(5.81,6.74)))
                thicket(plants,p,R.uniform(.72,1.41),k==1)
                if k==1:
                    vine(plants,p,R.uniform(1,4.6),x>0)
            if abs(x)>6:
                thicket(plants,V((x,d-.81,.37)),R.uniform(.86,1.65),True)
    for pt in ((-39,62,6.37),(-35.4,63,6.7),(-24.53,65.14,5.56),(-21.8,68,4.47),(-13.52,68,4.48),
               (-11.14,73.81,5.12),(-5.98,81.4,5.18),(-4.45,84.24,4.12)):
        thicket(plants,V(pt),2.68,True)
        tree(plants,pt,R.uniform(4.49,6.21),False,True)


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
            side=V((up.z,0,-up.x))*.47
            m.panel([pos-up,pos+side,pos+up,pos-side],
                    [sprout,color,tip,color],LEAF,[.1,.17,.26,.16])
            if pink and j%3==0:
                col=R.choice(('f4658b','ffe1c7','ff9eb6','ee91c5'))
                m.ball(c+V((R.uniform(-.4,.77),-.92,R.uniform(-.26,.68)))*b,
                       .25*b,col,FLOWER,4,2)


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
    mill((-66,103,12.68),43,.71,'Orchard',False)
    mill((51,119,7.07),-27,.72,'FarShore',False)
    cathedral()
    ramparts()
    # 近景的建筑保留窗框、花箱、瓦片和檐下细节。越过山脊后只保留外形。
    town=Form('Houses_Rosemarket')
    for i,(x,d,z,yaw,w,f) in enumerate((
        (-51,64.5,6.5,27,6.8,2),(-46.4,70.5,6.5,64,5.7,2),
        (-42.3,65.7,6.4,10,5.9,2),(-36.7,76,6.3,41,5.8,2),
        (-23.1,74.6,5.86,27,5.7,2),(-15.4,73,5,34,6.2,2),
        (-8.8,79,5.11,46,5.8,2),(-13.2,87.28,5.7,3,5.46,2),
        (-23,83.5,6.02,0,5.75,2),(-32.2,93.3,6.82,53,5.84,2),
        (-40.52,84.32,6.35,13,5.78,3),(-47.7,82.46,6,16,6.41,3))):
        dwelling(town,(x,d,z-.1),yaw,w,R.uniform(5.45,6.3),f,True,False)
    roofs=Form('Houses_Hill')
    for tier in range(4):
        for i in range(9 if tier<3 else 11):
            x=-86+8.48*i+R.uniform(-.63,.63)
            y=79+tier*15.48+R.uniform(-3.45,4.6)
            if tier==0 and x>-52:continue
            if tier>1 and x>-42:continue
            if tier==1 and x>-27:continue
            z=6.28 if tier==0 else (9.88 if tier==1 else (13.96 if x<-49 else 10.12))
            dwelling(roofs,(x,y,z-.35),R.uniform(-33,91),R.uniform(5.5,7.42),6.78,
                     R.choice((2,2,3)),False,(i+tier)%7==0)
    for i in range(6):
        x=38+(i%3)*10.75
        dwelling(roofs,(x,113+14*(i//3),7.1),R.uniform(-68,22),6.19,5.61,2,False)
    for x,d,z,sz in ((-52,91,7.32,1.9),(-81,112,10.37,2.73),(-6.5,93.72,5.55,1.9)):
        bastion(roofs,x,d,z,sz,11.64,True,True)

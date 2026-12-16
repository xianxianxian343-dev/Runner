"""晨光远山与晴空。先造形，再从实际云体向阳光方向积分透光量。
亮面取暖白、云腹取蓝紫，风从湖面吹向山口，每片积云有不同的凝结高度。"""
from forms import *


# 单位为米。先安排连贯平底，再放上升气流托起的云塔。前后错位的云肩留下蓝天的缝。
BANKS=(
    ((-27,2,15,40,18,7), (27,4,14,43,16,6), (-6,1,22,39,21,14),
     (-42,-4,23,18,11,11),(-38,2,34,13,12,13),(-30,-3,34,14,13,10),
     (-13,-2,39,21,17,21),(-6,6,52,19,14,16),(9,5,58,14,12,14),
     (23,8,49,10,12,13),(15,-3,43,14,14,15),(32,0,32,14,12,15),
     (47,3,23,15,11,10),(19,-16,26,17,11,10),
     (-14,-13,27,10,12,13),(-5,-14,21,20,11,8),(-52,-3,18,15,7,6)),
    ((-36,0,11,31,13,6),(-8,0,17,39,18,9),(25,5,15,43,14,9),
     (-14,-2,29,19,13,11),(-3,-1,32,12,11,14),(7,3,41,16,13,16),
     (17,1,35,14,15,11),(24,-5,28,19,11,8),(42,-3,25,13,12,9),
     (-23,-10,20,11,10,9),(2,-11,16,15,11,8),(54,1,20,11,10,6)),
    ((-31,1,15,36,13,8),(29,1,16,38,14,9),(-10,-4,23,35,12,13),
     (-45,-2,23,12,12,9),(-22,6,36,17,15,15),(-7,-3,32,15,13,9),
     (15,-3,30,12,12,11),(28,3,33,13,13,11),(38,3,28,15,11,10),
     (-32,-12,18,16,9,8),(32,-11,24,14,9,10)),
)


def billow(m,center,scale,layer,detail,seed):
    """每个体素只生成一个表面网顶点。云身有真实前后体积和厚度，不需要朝向相机。"""
    rng=Random(seed)
    cells=np.ceil(np.array((160,87,91))/detail).astype(np.int32)
    origin=np.array((-80,-43,-8),dtype=np.float32)
    shape=tuple(cells+1)
    x,y,z=np.ogrid[tuple(slice(int(n)) for n in shape)]
    x,y,z=[q.astype(np.float32)*detail+b for q,b in zip((x,y,z),origin)]
    density=np.full(shape,-42,dtype=np.float32)
    def orb(cx,cy,cz,a,b,c):
        lo=np.asarray((cx-a-4,cy-b-4,cz-c-4))
        hi=np.asarray((cx+a+4,cy+b+4,cz+c+4))
        rx,ry,rz=[slice(max(0,int(u)),max(0,int(v)+1)) for u,v in
                  zip((lo-origin)/detail,(hi-origin)/detail)]
        part=density[rx,ry,rz]
        field=(1.-np.sqrt(((x[rx,:,:]-cx)/a)**2+((y[:,ry,:]-cy)/b)**2+
                          ((z[:,:,rz]-cz)/c)**2))*min(a,b,c)
        s=.91
        part[:]=np.maximum(field,part)+np.maximum(0,s-np.abs(field-part))**2/(4*s)

    for cx,cy,cz,a,b,c in BANKS[layer]:
        orb(cx,cy,cz,a,b,c)
        # 轮廓迎风侧有分层小云絮，背风侧让出平缓的长边。云腹不堆很多等大的白球。
        for i in range(7):
            t=rng.uniform(-.2,pi+.2)
            size=rng.uniform(.12,.41)*c
            if size<1.37:continue
            px=cx+cos(t)*a*.912
            py=cy-rng.uniform(.01,.52)*b
            pz=cz+sin(t)*c*.912
            orb(px,py,pz,size*1.31,size*1.06,size)
            for j in range(3):
                a2=rng.uniform(-.27,pi+.27)
                r=size*rng.uniform(.23,.52)
                orb(px+size*1.08*cos(a2),py-.31*size,pz+.83*size*sin(a2),1.29*r,.95*r,r)
    # 凝结高度接近水平。少量多尺度扰动只破坏轮廓，避免把整片云体打散成颗粒。
    phase=layer*5.181
    density+=1.18*np.sin(.263*x+.15*y+np.sin(.153*z))*np.cos(.302*z-.149*y+phase)
    density+=.53*np.sin(.827*x+.297*y+np.cos(.47*z+phase))*np.sin(.591*z-.622*y)
    density+=.27*np.cos(1.392*x+1.18*z+.443*y+np.sin(.678*x-.52*y))
    ceiling=10.81+1.21*np.sin(.128*x+phase)+.65*np.sin(.22*x-.13*y)+.52*np.cos(.31*x+.512*y)
    density=np.minimum(density,z-ceiling)
    # 平衡云冠表面曲率，让大片明暗按上升气流成组，避免一层层尖锥。
    density=.47*density+.53/6*sum(np.roll(density,k,axis=a) for a in range(3) for k in (-1,1))
    for dim in range(3):
        for idx in (0,-1):
            index=[slice(None)]*3
            index[dim]=idx
            density[tuple(index)]=-2
    # 先移除内部小气腔，再处理表面网遇到的棋盘状四交点。每次只填一个
    # 负密度角，保持云团的凹凸，同时避免四个面错误共用一条网格边。
    reachable=np.zeros(shape,dtype=bool)
    reachable[0]=True
    outside=density<=0
    for _ in range(max(shape)):
        grown=reachable.copy()
        for axis in range(3):
            grown|=np.roll(reachable,1,axis=axis)|np.roll(reachable,-1,axis=axis)
        grown&=outside
        if np.array_equal(grown,reachable):break
        reachable=grown
    density[outside&~reachable]=.5
    for iteration in range(24):
        changes=0
        for k in range(3):
            field=np.moveaxis(density,k,2)
            a,b,c,d=field[:-1,:-1],field[1:,:-1],field[1:,1:],field[:-1,1:]
            mask=((a>0)==(c>0))&((b>0)==(d>0))&((a>0)!=(b>0))
            changes+=int(np.sum(mask))
            near=np.maximum(np.minimum(a,b),np.minimum(c,d))
            for corner in (a,b,c,d):
                corner[mask&(corner==near)]=.15
        if not changes:break
    # 以云心和外部空气分别做六向连通检查，既避免孤立小三角，也填掉封闭在内部的反向表面。
    def connected(region,seed):
        reach=np.zeros_like(region)
        reach[seed]=True
        for _ in range(sum(cells)):
            count=np.count_nonzero(reach)
            for axis in range(3):
                reach|=(np.roll(reach,1,axis=axis)|np.roll(reach,-1,axis=axis))&region
            if np.count_nonzero(reach)==count:break
        return reach
    inside=density>0
    largest=connected(inside,np.unravel_index(np.argmax(density),density.shape))
    density[inside&~largest]=-.43
    air=density<=0
    density[air&~connected(air,0)]=.31
    offsets=np.array([(i,j,k) for i in (0,1) for j in (0,1) for k in (0,1)])
    field=np.stack([density[tuple(slice(start,start+n) for start,n in zip(o,cells))] for o in offsets],axis=-1)
    keys=np.argwhere((field.max(axis=-1)>0)&(field.min(axis=-1)<=0))
    mapping=np.zeros(cells,dtype=np.int32)
    mapping[tuple(keys.T)]=np.arange(len(keys))
    values=field[tuple(keys.T)]
    points=np.zeros((len(keys),3),dtype=np.float32)
    weights=np.zeros((len(keys),1),dtype=np.float32)
    faces=[]
    for axis,step in enumerate((4,2,1)):
        for idx in range(8):
            if idx & step:continue
            p,q=values[:,idx],values[:,idx+step]
            cross=(p>0)!=(q>0)
            weights[cross]+=1
            points[cross]+=offsets[idx]
            points[cross,axis]+=p[cross]/(p[cross]-q[cross])
        shift=np.eye(3,dtype=int)
        positive=values[:,0]>0
        mask=positive!=(values[:,step]>0)
        i=keys[mask]
        a,b=shift[(axis+1)%3],shift[(axis+2)%3]
        quads=np.stack([mapping[tuple(v.T)] for v in (i,i-a,i-a-b,i-b)],axis=1)
        quads[~positive[mask]]=quads[~positive[mask],::-1]
        faces.extend(map(tuple,quads.tolist()))
    points=origin+(keys+points/weights)*detail
    # 相邻面平均两遍将体素折角放圆，不改变轮廓的前后关系。
    links=np.array(faces,dtype=np.int32)
    left=links.ravel()
    right=np.roll(links,-1,axis=1).ravel()
    degree=np.bincount(left,minlength=len(points))
    for _ in range(2):
        nearby=np.column_stack([np.bincount(left,weights=points[right,j],minlength=len(points))
                                for j in range(3)])/np.maximum(degree[:,None],1)
        points+=.35*(nearby-points)
    # 以三个不同斜率的采样方向模拟多次散射。光程穿过前一片云时，下层得到连贯的蓝色投影。
    # 保留阳光勾出的薄边，但将阴影压成宽色块；明暗取决于穿透距离，而非表面法线的碎变化。
    def optical(direction):
        ray=np.asarray(direction,dtype=np.float32)
        tau=np.zeros(len(keys))
        prev=0.
        for d in (1.1,2.5,4.0,6.3,9.4,13.8,19.6,26.4,36.6,52.,72.):
            spot=np.clip((points-origin+ray*d)/detail,0,cells-.01)
            base=np.floor(spot).astype(np.int32)
            local=spot-base
            medium=np.zeros(len(spot))
            for offset in offsets:
                weight=np.prod(np.where(offset,local,1-local),axis=1)
                medium+=weight*density[tuple((base+offset).T)]
            tau+=np.clip(.54+medium*.47,0,1)*(d-prev)
            prev=d
        return tau
    sun=optical((.69,.42,.64))
    sky=optical((.05,.26,.94))
    front=optical((.25,-.54,.86))
    thickness=optical((-.24,.956,.12))
    altitude=points[:,2]
    beam=np.exp(-.116*sun)
    diffuse=.55*np.exp(-.068*sky)+.45*np.exp(-.076*front)
    value=np.clip(.025+.59*beam+.27*diffuse+.15*np.clip((altitude-10)/46,0,1),0,1)
    # 近邻色阶仅在迎光转折处变窄，让大范围蓝色投影具有赛璐璐的分层。
    stops=(0,.18,.36,.46,.51,.72,.88,1)
    palette=np.array([rgb(c)for c in ('6694df','8cb4f9','b1cbff','bfd6ff','e4eeff','fff8f7','fffefd','fffaeb')])
    colors=np.column_stack([np.interp(value,stops,c)for c in palette.T])
    # Pigment.y 保存透气度。来风让高处碎絮的边缘有独立起伏，远处云底更透亮。
    mass=np.clip(.53+.38*np.clip(thickness*.19,0,1)+.09*np.clip((altitude-9)/21,0,1),.48,1)
    xyz=points*np.asarray(scale)+np.asarray(center)
    m.patch(xyz.tolist(),faces,list(map(tuple,colors.tolist())),CLOUD,mass.tolist())


def feather(m,center,width,height,bend,col,slope,depth=1.37):
    """一捺羽状卷云。弧线两头收尖，弯曲的前后缘在掠过山口时也保留薄厚。"""
    pts=[]
    weights=[]
    faces=[]
    for j in range(17):
        u=j/16
        x=(u-.5)*width
        h=height*(.034+sin(pi*u)**1.7)
        z=slope*x+bend*(u-.5)**2+.17*sin(9*u)
        for side in (-1,0,1):
            pts.append(V(center)+V((x,depth*(u*u+.09*side),z+h*side*(.5 if side<0 else 1))))
            weights.append(-.016-.61*(sin(pi*u)**1.35)*(1-.93*abs(side)))
            if j and side>-1:
                k=len(pts)-1
                faces.append((k-4,k-1,k,k-3))
    m.patch(pts,faces,col,CLOUD,weights)


def cloud_banks():
    # 近处的云塔升得高，远处的扁云底分左右两层映照蓝天。用不同随机流保持草坡不变。
    for i,(p,s,detail) in enumerate((
        ((-82,258,19),(1.21,.84,1.13),1.28),
        ((81,312,36),(1.39,.95,1.02),1.555),
        ((-278,296,29),(1.47,.90,.864),1.61),
    )):
        m=Form('Cumulus_'+str(i),'04 · 晴空',smooth=True,sun=False)
        billow(m,p,s,i,detail,seed=i*23+51)
        for j,(x,y,z,w,h,b,k) in enumerate(((-84,46,26,47,1.63,7,.026),(70,51,32,47,1.81,-4,-.018),
                                               (-69,53,29,33,.91,4,.078),(57,61,35,79,.87,3,-.042))):
            pos=V(p)+V((x,y,z))*V(s)
            feather(m,pos,w,h,b,'eff7ff',k)
        # 随风分离出去的薄云绕开主云体。宽窄、位置都在三维空间手调，不用平面背景图。
        if i==0:
            feather(m,(-26,301,87),42,2.38,1.83,'fffcff',-.063)
            feather(m,(-21,305,89),26,1.14,2.42,'fffcff',-.054)
            feather(m,(-51,312,63),59,1.62,3.12,'eff7ff',-.075)
            feather(m,(-146,308,90),34,1.35,1.74,'e3f2ff',.056)
        elif i==1:
            feather(m,(34,351,116),58,2.22,2.59,'fbfdff',.134)




def ridge():
    """多重折线山脊。近山有林线和起伏，远山用连贯的冷色剪影。"""
    m=Form('Highlands','04 · 晴空',sun=False)
    grove=Form('Forestline','04 · 晴空',sun=False)
    for j,dist in enumerate((165,218,306)):
        cols=(('3d9078','6eae71','96cd5d','d8ec90'),('3a908b','61afa0','7abf9b','9ce2a7'),
              ('4b90c0','52a6d6','8dc4e9','dcf3ff'))[j]
        width=dist*.028
        n=112
        rows=8
        points,colors,faces=[],[],[]
        for i in range(n):
            x=(i-n*.618)*width
            py=dist+dist*(.093*sin(i*.34+j)+.043*cos(i*.113-j*3))
            h=dist*(.092+.047*sin(i*.184-j)+.026*sin(i*.42+j*5)+.013*cos(i*.734)+
                    j*.028+R.uniform(-.017,.018))
            if j==2:
                h+=dist*.108*max(0,1-abs(i-82)/7)
            if j==0:
                h*=.59
            for k in range(rows):
                fraction=k/(rows-1)
                z=max(h,6)*(fraction**1.19)+R.uniform(-1.32,.42)
                p=V((x+R.uniform(-.25,.25)*width,
                     py-(rows-1-k)*width*.87+R.uniform(-1.41,1.66),z if k else -2.42))
                points.append(p)
                t=fraction*2.36
                level=int(t)
                tone=blend(cols[level],cols[level+1],t-level)
                if j==2 and z>dist*(.19+.033*sin(i*3.7)):
                    tone=blend(tone,'f4f8ff',min(1.,(z-.19*dist)*.15))
                colors.append(tint(tone,R.uniform(.88,1.09)))
                if i and k:
                    a=i*rows+k
                    faces.extend(((a-rows-1,a-1,a),(a-rows-1,a,a-rows)))
                if j==0 and k>1:
                    for sprout in range(3):
                        # 前后错开同簇远树，防止远景三角片在同一深度争色。
                        pos=p+V((R.uniform(-2.2,2.2),-.91-.73*sprout,0))
                        h0=R.uniform(1.4,3.41)
                        tone=R.choice(('298975','52974f','46974f','256b60'))
                        grove.panel([pos-X*h0*.32-Z,pos+X*h0*.32-Z,pos+Z*h0],tone,RIDGE)
        m.patch(points,faces,colors,RIDGE)
    return m

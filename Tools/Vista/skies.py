"""晨光远山与积云。积云用连续密度场提取网格，任意观察角度都能读到翻卷的云顶。"""
from forms import *


def billow(m, center, scale, detail=1.45, seed=1):
    """多个椭球形成云身，再让小尺度隆起集中在亮部。每个跨越等值面的格子只放一个顶点。"""
    rng=Random(seed)
    cells=np.array((108,52,63),dtype=int)
    origin=np.array((-78,-36,-7),dtype=np.float32)
    shape=tuple(cells+1)
    x,y,z=np.ogrid[tuple(slice(int(n)) for n in shape)]
    x,y,z=[q.astype(np.float32)*detail+b for q,b in zip((x,y,z),origin)]
    density=np.full(shape,-42,dtype=np.float32)
    def orb(cx,cy,cz,a,b,c):
        # 仅计算椭球附近的网格。
        lo=np.asarray((cx-a-4,cy-b-4,cz-c-4))
        hi=np.asarray((cx+a+4,cy+b+4,cz+c+4))
        rx,ry,rz=[slice(max(0,int(u)),max(0,int(v)+1)) for u,v in
                  zip((lo-origin)/detail,(hi-origin)/detail)]
        part=density[rx,ry,rz]
        field=(1.-np.sqrt(((x[rx,:,:]-cx)/a)**2+((y[:,ry,:]-cy)/b)**2+
                          ((z[:,:,rz]-cz)/c)**2))*min(a,b,c)
        # 轻微的平滑并集，使阴影连续，保留不规则的云絮轮廓。
        s=1.87
        part[:]=np.maximum(field,part)+np.maximum(0,s-np.abs(field-part))**2/(4*s)

    masses=[(-31,1,16,32,16,10),(12,0,16,43,19,13),(0,2,32,33,23,19),
            (10,0,53,20,18,19),(-13,2,45,20,15,14),(31,3,30,17,15,14),
            (-38,1,24,17,12,11),(45,0,19,21,9,10)]
    for cx,cy,cz,a,b,c in masses:
        orb(cx,cy,cz,a,b,c)
        for i in range(15):
            t=rng.random()*TAU
            size=rng.uniform(.18,.57)*min(17,c)
            pos=(cx+cos(t)*a*.86,cy-rng.uniform(.04,.86)*b,cz+sin(t)*c*.84)
            orb(*pos,size*1.22,size*.84,size)
            for j in range(4):
                t2=rng.random()*TAU
                little=size*rng.uniform(.26,.51)
                orb(pos[0]+size*cos(t2),pos[1]-.49*size,pos[2]+.85*size*sin(t2),little*1.23,little,little)
    density+=np.sin(x*1.04+y*.25+np.cos(z*.86))*np.sin(z*.72-y*.8)*.47
    density+=.51*np.cos(x*.55-z*.78+np.sin(y*.81))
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
    # 填角后有时会围出只剩一个采样点的气泡。去掉这层不可见的反向内表面。
    trapped=density<=0
    for axis in range(3):
        trapped&=(np.roll(density,-1,axis=axis)>0)&(np.roll(density,1,axis=axis)>0)
    density[trapped]=.11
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
    # 由云体厚度和迎光性共同决定颜色。这样不只边缘有明度，低处还会有蓝紫的自投影。
    normal=-np.stack([g[tuple(keys.T)] for g in np.gradient(density)],axis=1)
    normal/=np.maximum(.001,np.linalg.norm(normal,axis=1,keepdims=True))
    light=normal@np.array(SUN)
    visibility=np.ones(len(keys),dtype=np.float32)
    for d in (2,5,11,19,24):
        spot=np.clip(keys+np.round(np.array(SUN)*d).astype(int),0,cells)
        visibility-=((density[tuple(spot.T)]>0)*.136).astype('float32')
    painted=np.clip(.048+points[:,2]*.0032+visibility*.35+.33*light,0,1)
    c1=np.asarray(rgb('699fef'))
    c2=np.asarray(rgb('c7deff'))
    c3=np.asarray(rgb('fffaf2'))
    lerp=np.clip((painted-.06)/.59,0,1)[:,None]
    rgba=c1+(c2-c1)*lerp
    lerp=np.clip((painted-.67)*4.6,0,1)[:,None]
    rgba+=(c3-c2)*lerp
    xyz=points*np.asarray(scale)+np.asarray(center)
    m.patch(xyz.tolist(),faces,list(map(tuple,rgba.tolist())),CLOUD)


def cloud_banks():
    # 顶部留出羽云和阳光。离观景台最近的一层移速更快。
    for i,(p,s) in enumerate((
        ((-77,255,12),(1.17,.85,1.21)),
        ((72,307,16),(1.16,.71,.62)),
        ((-244,291,19),(1.4,.92,.70)),
    )):
        m=Form('Cumulus_'+str(i),'04 · 晴空',smooth=True,sun=False)
        billow(m,p,s,seed=i*23+51)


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

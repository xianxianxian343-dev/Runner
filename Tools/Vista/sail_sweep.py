"""按旋转轴检查三组帆叶。将每个三角形投影成径向区间和轴向区间，检查整个圆周。
投影盒是实际扫掠体的超集。两个区间之一不相交即可给出适用于所有相位的净空间下界。
"""
import math
import numpy as np


def _mesh(obj):
    src=obj.data
    src.calc_loop_triangles()
    p=np.empty((len(src.vertices),3),np.float32)
    f=np.empty((len(src.loop_triangles),3),np.int32)
    src.vertices.foreach_get("co",p.ravel())
    src.loop_triangles.foreach_get("vertices",f.ravel())
    world=np.array(obj.matrix_world)
    p=p@world[:3,:3].T+world[:3,3]
    # 最坏阵风。与 Lakeside.shader 中正弦和余弦振幅、各材质自由度一致。
    loops=np.empty(len(src.loops),np.int32)
    uv=np.empty((len(src.loops),2),np.float32)
    src.loops.foreach_get("vertex_index",loops)
    src.uv_layers.active.data.foreach_get("uv",uv.ravel())
    style=np.rint(uv[:,0])
    strength=np.where(style==14,.08,np.where(style==13,.18,.079))
    wind=np.zeros(len(p),np.float32)
    np.maximum.at(wind,loops,1.54*strength*np.abs(uv[:,1]))
    return p,f,wind


def _radius_min(points):
    # 三角形在转轴法平面上的投影。最近点可能落在边上，不能只比较三个角点。
    a=points
    b=np.roll(points,-1,axis=1)
    edge=b-a
    t=np.clip(-np.sum(a*edge,axis=2)/np.maximum(1e-20,np.sum(edge*edge,axis=2)),0,1)
    closest=a+edge*t[:,:,None]
    distance=np.sqrt(np.min(np.sum(closest*closest,axis=2),axis=1))
    cross=a[:,:,0]*b[:,:,1]-a[:,:,1]*b[:,:,0]
    inside=(np.all(cross>0,axis=1)|np.all(cross<0,axis=1))
    distance[inside]=0
    return distance


def _gap_min(vtx,tri,wind,r0,r1,back,front):
    """轴距与半径分别包住扫掠体，最后再放大风动的最大可能位移。"""
    flat=vtx[:,(0,2)][tri]
    depth=vtx[:,1][tri]
    high=np.sqrt(np.max(np.sum(flat*flat,axis=2),axis=1))
    low=_radius_min(flat)
    radial=np.maximum(0,np.maximum(low-r1,r0-high))
    axial=np.maximum(0,np.maximum(np.min(depth,axis=1)-front,back-np.max(depth,axis=1)))
    safety=np.max(wind[tri],axis=1)
    return np.maximum(0,np.sqrt(radial*radial+axial*axial)-safety)


def verify(models,sails,require=.15,debug=False):
    """检查所有静止的建物、花木与城墙。轴承以内属于轮毂和轴套的机械连接。"""
    meshes={obj.name:_mesh(obj) for obj in models if obj.name!='Lake' and
            not obj.name.startswith(('Cumulus_','Swift_','Field_','Buds_','Skiff_'))}
    result={}
    for name,(yaw,_) in sails.items():
        pivot=np.array(next(ob for ob in models if ob.name==name).matrix_world.translation)
        angle=math.radians(yaw)
        c,s=math.cos(angle),math.sin(angle)
        basis=np.array([[c,-s,0],[s,c,0],[0,0,1]])
        p,tri,wind=meshes[name]
        xyz=(p-pivot)@basis
        radius=np.linalg.norm(xyz[:,(0,2)],axis=1)
        # 轮毂外半径为 0.78 米。按各处磨坊比例内缩一圈，也纳入轮毂最外缘。
        # 此内圈只有随轴旋转的装饰盖和轴套，以设计上的接触为准。
        scale={'Sails_Dawn':1.01,'Sails_Orchard':.71,'Sails_FarShore':.72}[name]
        r0=.74*scale
        mask=radius[tri].max(axis=1)>r0
        chosen=tri[mask].ravel()
        pad=float(wind.max())
        r1=radius.max()+pad
        back=xyz[chosen,1].min()-pad
        front=xyz[chosen,1].max()+pad
        # 即使两者前后错开，从正面看也应留白。花廊是塔身轴承下方、半径超过 5.2 米的构件。
        # 使用整圈最远端，计入花藤摆动与帆布最坏形变，不依赖某个好看的静态角度。
        body,_,gust=meshes[name.replace('Sails_', 'Mill_')]
        local=(body-pivot)@basis
        outer=np.hypot(local[:,0],local[:,1]-6.94*scale)>5.2*scale
        gallery=outer & (local[:,2]<-3*scale)
        vertical=-float(np.max(local[gallery,2]+gust[gallery]))-r1
        if not debug and vertical<.65*scale:
            raise RuntimeError(f'{name} 的帆尖至花架仅高出 {vertical:.3f} 米。')
        clearances={}
        for other,(p,tri,wind) in meshes.items():
            if other.startswith('Sails_'):continue
            xyz=(p-pivot)@basis
            gap=_gap_min(xyz,tri,wind,r0-pad,r1,back,front)
            clearances[other]=float(gap.min())
            if debug and gap.min()<require:
                print(name,other,'closest',round(float(gap.min()),4),len(gap[gap<require]),'samples')
                for j in np.argsort(gap)[:3]:
                    print(' ',j,np.round(xyz[tri[j]].mean(axis=0),2),np.round(p[tri[j]].mean(axis=0),2))
        nearest=min(clearances,key=clearances.get)
        result[name]=dict(radius=round(float(r1),4),depth=[round(float(back),4),round(float(front),4)],
                          gallery_gap=round(float(vertical),4),closest=nearest,clearance=round(clearances[nearest],4))
        if debug:print(name,sorted(clearances.items(),key=lambda e:e[1])[:5],result[name])
        if not debug and clearances[nearest]+1e-7<require:
            raise RuntimeError(f'{name} 与 {nearest} 的帆叶扫掠净空不足 {require:.2f} 米。检查转轴、花架及邻近房顶。')
    return result

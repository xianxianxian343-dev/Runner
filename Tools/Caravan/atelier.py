"""商队木作。Blender 局部 X 指向画面右侧，Y 沿跑道向前，Z 竖直向上，全部单位为米。"""
from contextlib import contextmanager
from functools import lru_cache
from math import pi,cos,sin,radians,sqrt,atan2
from random import Random
from pathlib import Path
import bpy
from mathutils import Vector,Matrix,geometry
from mathutils.bvhtree import BVHTree
import numpy as np

V=Vector
X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1))
TAU=2*pi
# Pigment.x 标记表面工艺，纵坐标记录缝隙遮蔽度。车轮和车身各只有一个材质槽。
FLAT,OAK_X,OAK_Z,OAK_Y,IRON,BRASS,CLOTH,ENAMEL,ICON,STRAW,ROPE,LAMP,JADE=range(13)
INK='283047'
STRAP='573239'
SHADOW='382936'
IRON_DARK='343246'
STEEL='55617b'
BLUE='243f60'
GILT='d79039'
GOLD='f2b14c'
LIGHT='ffd779'
IVORY='ffefbe'
WHITE='fffcea'
WOOD='ac5432'
HONEY='d97d3f'
CEDAR='87402c'
OAK='682f25'
DARK='4a2c2b'
MINT='67edce'
WIND='0ba891'
TEAL='157878'
RED='c33333'
SCARLET='ec583d'
GRAIN='f7b237'
NAVY='214277'
SKY='3983da'
ICE='a4eaff'


@lru_cache(maxsize=4096)
def rgb(c):
    if isinstance(c,str):
        return tuple(int(c[i:i+2],16)/255 for i in (0,2,4))
    return tuple(c)


def tone(c,t):
    return tuple(min(1,x*t) for x in rgb(c))


def mix(a,b,t):
    return tuple(u+(v-u)*t for u,v in zip(rgb(a),rgb(b)))


def ring(t,r=1):
    return X*(cos(t)*r)+Z*(sin(t)*r)


def axes(axis):
    w=V(axis).normalized()
    u=(Z if abs(w.z)<.96 else Y).cross(w).normalized()
    return u,w.cross(u),w


def orientation(poly):
    return sum((a.cross(b) for a,b in zip(poly,poly[1:]+poly[:1])),V())


class Kit:
    """每件货物由独立的木构件、金属镶边和布带建成，写入单一网格，保留可编辑的分件。"""
    def __init__(self,name):
        self.name=name
        self.verts=[]
        self.faces=[]
        self.palette=[]
        self.style=[]
        self.transform=Matrix.Identity(4)
        self.rng=Random(sum((i+1)*ord(c)for i,c in enumerate(name)))

    @contextmanager
    def at(self,center,yaw=0,scale=1,pitch=0):
        old=self.transform
        self.transform=old @ Matrix.Translation(center) @ Matrix.Rotation(radians(yaw),4,'Z')
        if pitch:self.transform @= Matrix.Rotation(radians(pitch),4,'X')
        if scale!=1:self.transform @= Matrix.Scale(scale,4)
        try:
            yield self
        finally:
            self.transform=old

    def patch(self,points,faces,dye,style):
        offset=len(self.verts)
        self.verts.extend(self.transform @ V(p) for p in points)
        self.faces.extend(tuple(k+offset for k in f)for f in faces)
        self.palette.extend([rgb(dye)]*len(points) if not isinstance(dye,list) else map(rgb,dye))
        self.style.extend([style]*len(points))

    def panel(self,points,c,style=FLAT,front=-Y):
        points=list(map(V,points))
        order=tuple(range(len(points)))
        if orientation(points).dot(front)<0:order=order[::-1]
        self.patch(points,[order],c,style)

    def carving(self,points,depth,c,style=FLAT):
        """从正面多边形沿厚度向量挤出。正反面正常绕序，侧边收深一档。"""
        points=list(map(V,points))
        delta=V(depth)
        if orientation(points).dot(delta)<0:points.reverse()
        n=len(points)
        faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
        faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
        self.patch(points+[p+delta for p in points],faces,[c]*n+[tone(c,.672)]*n,style)

    def board(self,center,dims,col,style=OAK_X,r=.016,basis=None):
        """截去木板外轮廓的四角，前后板缝有厚度。选择最薄的轴作挤出方向。"""
        a,b,c=(v*.5 for v in dims)
        d=(a,b,c)
        dt=tuple((basis or (X,Y,Z))[i]for i in range(3))
        k=min(range(3),key=lambda i:d[i])
        u,v,w=dt[(k+1)%3],dt[(k+2)%3],dt[k]
        a,b,t=d[(k+1)%3],d[(k+2)%3],d[k]
        r=max(0,min(.73*a,.73*b,r))
        # 远小于一块铆头的倒角在跟随镜头里看不到，直接把短边并回直角，减少内部三角面。
        if r<.019:r=0
        corners=((-a,-b),(a,-b),(a,b),(-a,b)) if r==0 else (
            (-a+r,-b),(a-r,-b),(a,-b+r),(a,b-r),(a-r,b),(-a+r,b),(-a,b-r),(-a,-b+r))
        cols=[];pts=[]
        for j in (-1,1):
            for x,y in corners:
                p=u*x+v*y+w*t*j
                pts.append(V(center)+p)
                # 木板下沿靠近地面，加入暖色反光与内凹暗线。
                shade=p.z/max(.004,abs(u.z)*a+abs(v.z)*b+abs(w.z)*t)
                cols.append(tone(col,1+shade*(.12 if style in (OAK_X,OAK_Y,OAK_Z,IRON) else .062)))
        n=len(corners)
        faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
        faces.extend((i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n))
        self.patch(pts,faces,cols,style)

    def beam(self,a,b,width,col,style=OAK_X,depth=None,r=0,normal=Y):
        a,b=V(a),V(b)
        u=(b-a).normalized()
        if abs(u.dot(normal))>.994:normal=Z
        w=u.cross(normal).normalized()
        self.board((a+b)*.5,((b-a).length,depth or width,width),col,style,r,(u,w.cross(u),w))

    def lathe(self,origin,axis,profile,c,style=FLAT,n=12,phase=0,loop=False):
        """车轮、金属箍、桶身与索环共用同一剖面。环形剖面不封洞，可看穿辐条。"""
        u,v,w=axes(axis)
        unit=[u*cos(phase+j*TAU/n)+v*sin(phase+j*TAU/n)for j in range(n)]
        pts=[V(origin)+w*d+q*r for d,r in profile for q in unit]
        colors=[x for col in c for x in [col]*n] if isinstance(c,list) else c
        faces=[]
        for k in range(len(profile) if loop else len(profile)-1):
            back=n*k
            fore=(back+n)%len(pts)
            faces.extend((back+i,back+(i+1)%n,fore+(i+1)%n,fore+i)for i in range(n))
        if not loop:
            faces.extend((tuple(reversed(range(n))),tuple(range(len(pts)-n,len(pts)))))
        self.patch(pts,faces,colors,style)

    def pin(self,a,b,r,col=GOLD,style=BRASS,n=8,top=None):
        a,b=V(a),V(b)
        self.lathe(a,b-a,((0,r),((b-a).length,r if top is None else top)),col,style,n)

    def fastener(self,p,size=.024,normal=-Y):
        p=V(p)
        self.pin(p-normal*size*.58,p+normal*size*.532,size,GOLD,BRASS,6,size*.73)

    def write(self,material,parent=None,origin=(0,0,0)):
        # 原有预制体以这些网格名称和节点路径生成稳定标识，不能添加额外父节点。
        assert len(self.palette)==len(self.verts)==len(self.style)
        mesh=bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.verts,[],self.faces)
        assert not mesh.validate(verbose=False),self.name+' 有无效几何'
        mesh.update()
        lookup=np.empty(len(mesh.loops),dtype=np.int32)
        mesh.loops.foreach_get('vertex_index',lookup)
        # 四个半球方向采样压暗接缝。遮蔽值跟着物体坐标移动，滚动车轮不会有纹理滑动。
        bvh=BVHTree.FromPolygons(self.verts,self.faces,all_triangles=False)
        free=np.ones(len(mesh.vertices),dtype=np.float32)
        samples=[V(v).normalized() for v in ((1,-.46,.86),(-.7,-.88,1.07),(-.16,.82,1.22),(.13,-1,.04))]
        for i,p in enumerate(self.verts):
            if self.style[i] in (ICON,LAMP,JADE):continue
            n=mesh.vertices[i].normal
            for ray in samples:
                if n.dot(ray)<-.4:continue
                _,_,_,dist=bvh.ray_cast(p+ray*.004,ray,.283)
                if dist is not None:free[i]-=.116*(1.-dist/.283)
        uv=mesh.uv_layers.new(name='Pigment')
        uv.data.foreach_set("uv",np.column_stack((self.style,free)).astype(np.float32)[lookup].ravel())
        colors=mesh.color_attributes.new(name='Palette',type='BYTE_COLOR',domain='POINT')
        rgba=np.column_stack((self.palette,np.ones(len(free)))).astype(np.float32)
        colors.data.foreach_set('color_srgb',rgba.ravel())
        mesh.materials.append(material)
        obj=bpy.data.objects.new(self.name,mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.parent=parent
        obj.location=origin
        mesh.calc_loop_triangles()
        assert min(f.area for f in mesh.loop_triangles)>1e-9,self.name+' 有退化三角形'
        return obj

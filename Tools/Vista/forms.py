"""湖畔布景的建模积木。右手坐标，+Y 由观景台通向城内，+Z 向上，尺寸为米。

每组形体共用一个可编辑网格。顶点色保留画师色板，UV.x 表示材质类别，
UV.y 给迎风的顶点附加自由度，Alpha 储存烘焙的天空与日照可见度。
"""
from contextlib import contextmanager
from functools import lru_cache
from math import sin, cos, pi, radians
from random import Random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import numpy as np
import bpy

V = Vector
X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
TAU = 2*pi
# 与 Unity 的 Lakeside.shader 对应，使用线性插值前保持整面类别一致。
SOLID, BRICK, TILE, OAK, PLASTER, GLASS, GOLD, LEAF, GRASS, FLOWER, FOAM, CLOUD, RIDGE, SILK, SAIL, BIRD = range(16)
SUN = V((.56, -.49, .76)).normalized()
BOX = ((0,3,2,1), (4,5,6,7), (0,1,5,4), (1,2,6,5), (2,3,7,6), (3,0,4,7))
FORMS = []
R = Random(3215)


@lru_cache(maxsize=8192)
def rgb(value):
    if isinstance(value, str):
        value = int(value.replace('#',''),16)
    if isinstance(value, int):
        return (((value>>16)&255)/255, ((value>>8)&255)/255, (value&255)/255)
    return value


def tint(a, gain):
    return tuple(min(1.,x*gain) for x in rgb(a))


def blend(a,b,t):
    u = min(1,max(0,t))
    return tuple(i+(j-i)*u for i,j in zip(rgb(a),rgb(b)))


def circle(a, radius=1):
    return V((radius*cos(a),radius*sin(a),0))


def ring(a, radius=1):
    return V((radius*cos(a),0,radius*sin(a)))


def orthogonal(axis, hint=Z):
    if abs(axis.dot(hint))>.98:
        hint = X
    p = hint.cross(axis).normalized()
    return p, axis.cross(p).normalized()


class Form:
    def __init__(self, name, group='02 · 风车城', pivot=(0,0,0), smooth=False, sun=True):
        self.name, self.group = name, group
        self.pivot = V(pivot)
        self.smooth = smooth
        self.sun = sun
        self.mx = Matrix.Identity(4)
        self.v, self.f, self.col, self.uv = [], [], [], []
        self.plots = []  # 在同一批网格里暂存各独立建筑的顶点与面范围，仅重建时使用。
        FORMS.append(self)

    @contextmanager
    def at(self, point, yaw=0, scale=1):
        old = self.mx
        self.mx = old @ Matrix.Translation(point) @ Matrix.Rotation(radians(yaw),4,'Z')
        if scale!=1:
            self.mx @= Matrix.Scale(scale,4)
        try:
            yield self
        finally:
            self.mx=old

    def patch(self, points, faces, color, kind=0, sway=0.):
        n = len(self.v)
        self.v.extend(self.mx @ V(p) for p in points)
        self.f.extend(tuple(n+i for i in f) for f in faces)
        if isinstance(color,list):
            self.col.extend(map(rgb,color))
        else:
            self.col.extend([rgb(color)]*len(points))
        if isinstance(sway,(tuple,list)):
            self.uv.extend((kind,weight) for weight in sway)
        else:
            self.uv.extend([(kind,sway)]*len(points))

    def panel(self, points, c, kind=0, sway=0.):
        self.patch(points, (tuple(range(len(points))),), c, kind, sway)

    def box(self, center, dims, c, kind=0, yaw=0, slope=0):
        x,y,z = (v/2 for v in dims)
        rot = Matrix.Rotation(radians(yaw),3,'Z') @ Matrix.Rotation(radians(slope),3,'Y')
        corners = [V(center)+rot@V((i,j,k)) for k in (-z,z) for i,j in ((-x,-y),(x,-y),(x,y),(-x,y))]
        self.patch(corners,BOX,c,kind)

    def beam(self, a, b, width, c, kind=0, depth=None):
        """沿任意两点铺一根方梁，山墙压条、窗棂和栏杆保留平直截面。"""
        a,b = V(a), V(b)
        axis = (b-a).normalized()
        p,q = orthogonal(axis, Y)
        p *= width*.5
        q *= (depth or width)*.5
        self.patch([v+t for v in (a,b) for t in (-p-q,p-q,p+q,-p+q)], BOX, c, kind)

    def tube(self, a, b, rad, c, kind=0, top=None, n=8, cap=True, sway=0):
        a,b = V(a),V(b)
        axis = (b-a).normalized()
        x,y = orthogonal(axis,Y)
        rise = rad if top is None else top
        pts = [point+r*(cos(i*TAU/n)*x+sin(i*TAU/n)*y) for point,r in ((a,rad),(b,rise)) for i in range(n)]
        faces=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
        if cap:
            faces.extend((tuple(reversed(range(n))),tuple(range(n,2*n))))
        self.patch(pts,faces,c,kind,sway)

    def lathe(self, center, profile, c, kind=0, n=20, start=0, close=True):
        """共用一圈顶点的多层车削体，profile 按自下而上的（高、半径）排列。"""
        vec=V(center)
        verts=[vec+circle(start+i*TAU/n,r)+Z*h for h,r in profile for i in range(n)]
        faces=[]
        for k in range(len(profile)-1):
            o=k*n
            faces.extend((o+i,o+(i+1)%n,o+(i+1)%n+n,o+i+n) for i in range(n))
        if close:
            faces.extend((tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))))
        self.patch(verts,faces,c,kind)

    def trim(self, center, r, thick, c, kind=0, n=16):
        self.lathe(center, ((-.5*thick,r*.969),(-.31*thick,r),(.31*thick,r),(.5*thick,r*.969)),c,kind,n)

    def ball(self, pos, dims, color, kind=0, n=7, levels=4, jag=0, sway=0, slope=0, shadow=None):
        # 几何顶点颜色从根部向上渐变，让每簇花木自身也有体积。
        radius = V((dims,)*3 if isinstance(dims,(int,float)) else dims)
        center = V(pos)
        x=Matrix.Rotation(radians(slope),3,'Y')
        pts=[center-x@(Z*radius.z)]
        faces=[]
        cols=[shadow or color]
        for k in range(1,levels):
            az=(k/levels-.5)*pi
            for j in range(n):
                theta=(j+.39*(k%2))*TAU/n
                fac = 1+R.uniform(-jag,jag) if jag else 1
                p=(circle(theta,cos(az))+Z*sin(az))*fac
                pts.append(center+x@(p*radius))
                cols.append(blend(shadow,color,k/levels) if shadow else color)
                cur=1+(k-1)*n+j
                nxt=1+(k-1)*n+(j+1)%n
                if k==1: faces.append((0,nxt,cur))
                else:
                    faces.append((cur-n,nxt-n,nxt,cur))
        last=len(pts)
        pts.append(center+x@(Z*radius.z))
        cols.append(color)
        faces.extend((last-n+j,last-n+(j+1)%n,last) for j in range(n))
        self.patch(pts,faces,cols,kind,sway)

    def flower(self, center, size, normal, petal, middle, count=5, twist=0., sway=.12):
        """小雏菊按法向展开三角花瓣；远处花丛只使用一个网格。"""
        center, normal = V(center), V(normal).normalized()
        x,y=orthogonal(normal)
        pts=[center]
        cols=[middle]
        faces=[]
        for k in range(count):
            a = TAU*k/count+twist
            h = x*cos(a)+y*sin(a)
            v = y*cos(a)-x*sin(a)
            p=len(pts)
            pts.extend((center+size*(h*.14-v*.085), center+size*(h*.78-v*.34+normal*.07),
                        center+size*(h*1.03+normal*.24),center+size*(h*.78+v*.34+normal*.12)))
            cols.extend((middle,petal,petal,petal))
            faces.extend(((p,p+1,p+2,p+3),(0,p,1+(k+1)%count*4)))
        self.patch(pts,faces,cols,FLOWER,sway)

    def write(self, shadow_tree=None):
        mesh=bpy.data.meshes.new(self.name)
        mesh.from_pydata([p-self.pivot for p in self.v],[],self.f)
        if mesh.validate(verbose=False):
            print('检查面索引',self.name,flush=True)
        mesh.update()
        if self.smooth:
            mesh.polygons.foreach_set('use_smooth',np.ones(len(mesh.polygons),dtype=bool))
        lookup=np.empty(len(mesh.loops),dtype=np.int32)
        mesh.loops.foreach_get('vertex_index',lookup)
        uv=mesh.uv_layers.new(name='Pigment')
        uv.data.foreach_set('uv',np.asarray(self.uv,dtype=np.float32)[lookup].ravel())
        values=np.ones((len(self.v),4),dtype=np.float32)
        values[:,:3]=np.asarray(self.col,dtype=np.float32)
        if shadow_tree is not None and self.sun:
            # 两条天空射线与直射光分别求遮挡。衣角、草叶和帆只受光，不遮挡建筑。
            cast=shadow_tree.ray_cast
            for j,p in enumerate(self.v):
                occluded = cast(p+.032*SUN,SUN,65)[0] is not None
                ambient = cast(p+.035*Z,Z,2.4)[0] is not None
                values[j,3]=1.-.27*ambient-.56*occluded
        colors=mesh.color_attributes.new(name='Palette',type='BYTE_COLOR',domain='POINT')
        colors.data.foreach_set('color_srgb',values.ravel())
        group=bpy.data.collections.get(self.group)
        if group is None:
            group=bpy.data.collections.new(self.group)
            bpy.context.scene.collection.children.link(group)
        ob=bpy.data.objects.new(self.name,mesh)
        ob.location=self.pivot
        group.objects.link(ob)
        return ob


def bake_shadows():
    pts,polys=[],[]
    for shape in FORMS:
        # 只跳过水面，保留水门 Lakeside_Stone 的投影和拱下遮蔽。
        if not shape.sun or shape.name=='Lake' or shape.name.startswith(('Sails','Flags','Field','Buds','Crests')):
            continue
        n=len(pts)
        pts.extend(shape.v)
        polys.extend(tuple(i+n for i in poly) for poly in shape.f)
    return BVHTree.FromPolygons(pts,polys,all_triangles=False) if polys else None

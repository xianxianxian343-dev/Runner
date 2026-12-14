"""Blender 5.3 · 跑道上的星币、引风之羽、晶风护盾与双倍星辉。
在一个专用空场景内以米为单位构造封闭的切面。切面颜色写入顶点，四种模型共用 Unity 材质。
命令行  blender -b --factory-startup -P Tools/WindTreasure/treasures.py -- Assets/Art/Treasures Treasures.blend
"""

import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector


def color(hex_code):
    return tuple(int(hex_code[i:i+2], 16) / 255 for i in (0, 2, 4)) + (1.,)


def star(x, z, w, h, inner=.34):
    return [(x+w*math.cos(i*math.pi/4)*(inner if i%2 else 1),
             z+h*math.sin(i*math.pi/4)*(inner if i%2 else 1)) for i in range(8)]


def diamond(x, z, w, h):
    return [(x+w,z), (x,z+h), (x-w,z), (x,z-h)]


def shift(shape, x, z, scale, angle=0):
    a = math.radians(angle)
    c, s = math.cos(a), math.sin(a)
    return [(x + scale*(u*c-v*s), z + scale*(u*s+v*c)) for u, v in shape]


class Jewel:
    def __init__(self):
        self.vertices, self.faces, self.colors = [], [], []

    def vertex(self, x, z, depth):
        self.vertices.append((x, -depth, z))
        return len(self.vertices)-1

    def face(self, ids, paint, i):
        self.faces.append(ids)
        value = paint if isinstance(paint, str) else paint[i % len(paint)]
        self.colors.append(color(value))

    def cut(self, shape, layers, front, peak=0, center=None):
        """每圈由上一圈按比例挤压成形。起止面用扇形三角面，导出时没有依赖三角化方向的凹多边形。"""
        n = len(shape)
        if not center:
            center = (sum(v[0] for v in shape)/n, sum(v[1] for v in shape)/n)
        x, z = center
        if sum(v[0]*shape[(i+1)%n][1] - v[1]*shape[(i+1)%n][0] for i,v in enumerate(shape)) < 0:
            shape = shape[::-1]
        last = None
        for scale, depth, paint in layers:
            ring = [self.vertex(x+(u-x)*scale,z+(v-z)*scale,depth) for u,v in shape]
            if not last:
                back = self.vertex(x,z,depth)
            for i in range(n):
                j = (i+1) % n
                if last:
                    self.face([last[i],last[j],ring[j],ring[i]],paint,i)
                else:
                    self.face([back,ring[j],ring[i]],paint,i)
            last = ring
        tip = self.vertex(x,z,layers[-1][1]+peak)
        for i in range(n):
            self.face([tip,ring[i],ring[(i+1)%n]], front, i)

    def build(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices,[],self.faces)
        mesh.update(calc_edges=True)
        assert not mesh.validate()
        obj = bpy.data.objects.new(name,mesh)
        obj['wind_treasure'] = True
        bpy.context.collection.objects.link(obj)
        uv = mesh.uv_layers.new(name='Facets')
        data = mesh.color_attributes.new(name='Paint',type='BYTE_COLOR',domain='CORNER')
        # 给每个切面独立的小 UV 格。顶点色不消耗贴图，后续仍可绘制单独的光斑。
        cells = math.ceil(math.sqrt(len(mesh.polygons)))
        for face in mesh.polygons:
            x,z = face.index % cells,face.index // cells
            for k,loop in enumerate(face.loop_indices):
                data.data[loop].color_srgb = self.colors[face.index]
                a = 2*math.pi*k/len(face.loop_indices)
                uv.data[loop].uv = ((x+.5+.42*math.cos(a))/cells,(z+.5+.42*math.sin(a))/cells)
        mat = bpy.data.materials.get("TreasurePaint")
        if not mat:
            mat = bpy.data.materials.new("TreasurePaint")
            mat.use_nodes = True
            nodes = mat.node_tree.nodes
            attr = nodes.new('ShaderNodeAttribute')
            attr.attribute_name = 'Paint'
            attr.location.x = -370
            shader = nodes.get("Principled BSDF")
            mat.node_tree.links.new(attr.outputs['Color'], shader.inputs['Base Color'])
        mesh.materials.append(mat)
        return obj

    def halo(self):
        """从双晶背后绕过的星轨，与前后两颗小星相接。"""
        rings = []
        for i in range(32):
            a = i * math.tau / 32
            rings.append([self.vertex((.356+u)*math.cos(a),(.33+u)*math.sin(a),.029*math.cos(2*a)*-1+v)
                          for u,v in [(.014,0),(0,.014),(-.014,0),(0,-.014)]])
        for i in range(32):
            for k in range(4):
                j, m = (i+1)%32,(k+1)%4
                self.face([rings[i][k],rings[j][k],rings[j][m],rings[i][m]],'ffd766' if k<2 else 'eb9431',i)


GOLD = ['fffbc0','ffda5a','ffae25','e88120']
LIGHT = ['ffffff','fffabb','ffdf68','fff6ae']


def coin():
    item = Jewel()
    disc = [(.235*math.cos(i*math.tau/24),.235*math.sin(i*math.tau/24)) for i in range(24)]
    # 金边与币面为同一圈连续拓扑，倒角在旋转时产生清晰的明暗带。
    item.cut(disc,[(.88,-.043,'efa027'),(1,-.024,'ffa826'),(1,.022,'d37617'),
                   (.92,.046,'ffea78'),(.81,.047,'fff395'),(.76,.029,'dd771b')], 'ffb11e')
    item.cut(star(0,0,.160,.171,.40),[(1,.028,'ffad16'),(.96,.046,'ffcb38')],LIGHT,.025)
    for x in (-.096,.096):
        for z in (-.096,.096):
            item.cut(diamond(x,z,.014,.014),[(1,.027,'ffe058'),(1,.033,'ffd83f')],'fff7a0',.006)
    return item.build("StarCoin")


def feather():
    item = Jewel()
    # 每根羽枝单独闭合，用负形形成易读的缺口。羽轴向右上方倾斜。
    feather_colors = ['eaffee','93ffdb','14e8c1','30fdd9']
    for side in [-1,1]:
        for i in range(3):
            height = -.23 + i*.169
            reach = [.224,.274,.235][i]
            top = [.224,.255,.276][i]
            coords = [(.011,height), (reach*.76,height+.087), (reach,height+top),
                      (reach*.54,height+.194), (.013,height+.122)]
            blade = shift([(u*side,v) for u,v in coords],0,0,1,-28)
            item.cut(blade,[(.94,-.044,'009985'),(1,-.021,'0d7d81'),(1,.018,'00747d'),
                       (.83,.043,'36e2b3')],feather_colors,.022)
    cap = shift([(0,.119),(-.107,.276),(0,.528),(.108,.276)],0,0,1,-28)
    item.cut(cap,[(.92,-.036,'0b828b'),(1,.012,'008d83'),(.79,.043,'64ffe0')],feather_colors,.032)
    shaft = shift([(-.012,-.51),(-.034,-.28),(-.012,.28),(0,.369),(.025,.11),(.029,-.35)],
                   0,0,1,-28)
    item.cut(shaft,[(1,.011,'be6820'),(1,.059,'ffa525')],LIGHT,.027)
    for scale,depth,paint,base in [(1,.075,GOLD,'e38412'),(.65,.098,feather_colors,'0c9196')]:
        item.cut(diamond(-.141,-.266,.127*scale,.148*scale),
                 [(1,depth-.02,base),(1,depth,base)],paint,.021)
    return item.build("WindFeather")


def shield():
    item = Jewel()
    outline = [(0,.45),(.387,.291),(.328,-.115),(.216,-.299),(0,-.468),
               (-.216,-.299),(-.328,-.115),(-.387,.291)]
    blues = ['53ceff','1472dc','1449af','173e9b','21349a','1675d4','48bff8','99f9ff']
    item.cut(outline,[(.92,-.095,'17559d'),(1,-.033,'a66823'),(1,.014,'e7962b'),
                      (.915,.057,'ffdc70'),(.799,.059,'fff7b2'),(.745,.042,'408dfa')],
             blues,.040,center=(0,.012))
    item.cut(star(0,.016,.226,.307,.34),[(1,.066,'367edd'),(.95,.10,'46bcff')],['d6ffff','ffffff','83eaff','c6ffff'],.03)
    item.cut(diamond(0,.024,.066,.111),[(1,.115,'3567ff'),(1,.128,'2242a8')],['78dcff','3582ff','275be8','4bb7ff'],.034)
    return item.build("CrystalWard")


def twins():
    item = Jewel()
    for side in [-1,1]:
        x, z = .191*side,.048*side
        outline = shift(diamond(0,0,.182,.403),x,z,1,-13*side)
        item.cut(outline,[(.84,-.078,'6012b2'),(1,-.023,'a545cc'),(1,.011,'bc5ada'),
                          (.87,.043,'ffcd61'),(.73,.043,'fff8bd')],
                 ['ffbcfb','d467fc','8125e3','b251ff'],.080)
        item.cut(shift(star(0,0,.078,.146,.37),x,z,1,-13*side),[(1,.112,'d080fa'),(1,.128,'ffffff')],'fff4e2',.010)
    item.halo()
    for side in [-1,1]:
        item.cut(star(0,-.33*side,.073,.116,.31),[(1,.022,'ffb63b'),(.96,.058,'ffda4f')],LIGHT,.014)
    return item.build("TwinStars")


def build(folder, studio=None):
    if len(bpy.context.scene.objects):
        raise RuntimeError('请使用空白场景，保留现有工程内容。')
    folder = Path(folder)
    folder.mkdir(exist_ok=True,parents=True)
    models = [coin(),feather(),shield(),twins()]
    for i, obj in enumerate(models):
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        result = bpy.ops.export_scene.fbx(filepath=str(folder/(obj.name+'.fbx')),use_selection=True,
                    axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',
                    object_types={'MESH'},colors_type='SRGB',prioritize_active_color=True,
                    bake_space_transform=True,mesh_smooth_type='FACE',use_triangles=True,bake_anim=False)
        assert result == {'FINISHED'}
        obj.location.x = (i-1.5)*1.13
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                sp = area.spaces.active
                sp.overlay.show_overlays = False
                sp.shading.type = 'SOLID'
                sp.shading.light = 'FLAT'
                sp.shading.color_type = 'VERTEX'
                sp.region_3d.view_perspective = 'ORTHO'
                sp.region_3d.view_distance = 3.8
                sp.region_3d.view_location = (0,0,0)
                sp.region_3d.view_rotation = Vector((.04,1,-.03)).to_track_quat('-Z','Y')
    bpy.context.view_layer.update()
    if studio:
        bpy.ops.wm.save_as_mainfile(filepath=str(studio),compress=True,copy=True)
    return models


if __name__ == '__main__':
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError('请在全新后台进程中启动。')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build(*sys.argv[sys.argv.index('--')+1:])

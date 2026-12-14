"""晨风翼 · 以肩胛为轴的可折叠双翼。和拾取物使用相同的切面着色。
blender -b --factory-startup -P Tools/WindTreasure/wing.py -- Assets/Art/Treasures
"""

import bpy
import sys
import math
from pathlib import Path

sys.path.insert(0,str(Path(__file__).parent))
from treasures import Jewel, diamond, star, shift, LIGHT


def leaf(start, tip, width, bend=0):
    x, z = start
    d, h = tip[0]-x,tip[1]-z
    length = math.sqrt(d*d+h*h)
    def point(u, v):
        offset = (v * width + bend*4*u*(1-u)) / length
        return x + u*d - h*offset, z + u*h + d*offset
    return [point(*k) for k in [(0,0),(.23,-.63),(.59,-1),(.8,-.66),(1,0),
                                 (.78,.27),(.52,.5),(.25,.65)]]


def make_wing(side):
    item = Jewel()
    # 主羽由内到外依次盖住羽根，羽尖逐级外展。金色前缘与主翼连接处为转轴。
    tips = [(.48,-.298),(.731,-.293),(.98,-.209),(1.21,-.073),(1.394,.144),(1.497,.447)]
    roots = [(.018,0),(.047,.042),(.106,.099),(.173,.16),(.355,.238),(.389,.245)]
    emerald = ['1a7a84','25c5af','53dfc0','acffe2','ebfff5','67eddd','2ad5cb','088b94']
    blue = ['115880','1a719c','2aa2bb','6fe2e7','bafffe','37d3e2','1ea4c6','1f858f']
    for i,(base,tip) in enumerate(zip(roots,tips)):
        layer = i*.014
        outline = leaf(base,tip,.116+i*.009,-.03)
        item.cut(outline,[(1,layer-.038,'174262'),(1,layer-.011,'133c5c'),
                          (.94,layer,'27678b')],emerald if i%3 else blue,.028)
        start = (.48*tip[0]+.52*base[0], .48*tip[1]+.52*base[1]-.012)
        end = (tip[0]*.956+base[0]*.044,tip[1]*.956+base[1]*.044-.014)
        item.cut(leaf(start,end,.02,-.023),[(1,layer+.012,'64ddda'),(1,layer+.028,'b4fff4')],
                 ['7bece2','d2fff1','fff8cf','bbfff4'],.008)
    # 翼弓弧线沿长度采样，分为金边、中央脊线与背面。
    arcs = []
    for i in range(19):
        u = i/18
        x = .003+1.446*u
        z = .015+.396*u+.121*math.sin(math.pi*u)
        width = .028 + .071*math.sin(math.pi*(.14+.86*u))
        arcs.append([item.vertex(x,z+dz*width,depth) for dz,depth in
                     [(-.63,.068),(.65,.068),(1,.106),(.21,.142),(-.95,.111)]])
    # 参数面上先走弧线，再沿截面。截面和背面保持外向。
    for i in range(len(arcs)-1):
        for k,pigment in enumerate(['235b7c','ffc75c','fffbcc','ffcf62','b0662b']):
            j=(k+1)%5
            item.face([arcs[i][k],arcs[i][j],arcs[i+1][j],arcs[i+1][k]],pigment,i)
    for end, shade in [(arcs[0][::-1],'b77e34'),(arcs[-1],'fff0a0')]:
        for j in range(1,len(end)-1):
            item.face([end[0],end[j],end[j+1]],shade,0)
    # 向前收拢的小覆羽与琉璃扣。
    for i in range(3):
        dz=.046*i
        shape=leaf((.06,.035),(.53+.162*i,-.125+.124*i),.085+dz*.30,-.016)
        h=.117+.014*i
        item.cut(shape,[(1,h-.058,'196881'),(1,h-.009,'39928c'),(.9,h,'ffcb66')],
                 ['41a6b2','5fcac1','a2f9e7','ffffe3','f4fff6','d5fffb','5ff2e1','3fcabd'],.024)
    item.cut(diamond(.209,.038,.173,.174),[(1,.109,'8c6225'),(1,.153,'d39722'),(.83,.181,'ffe587')],
             ['fefce2','ffcd42','e48722','ffec69'],.022)
    item.cut(diamond(.209,.038,.115,.116),[(1,.169,'8b5a15'),(1,.211,'894e1c')],['1ca79e','086375','13837e','25bcb4'],.028)
    item.cut(star(.209,.038,.063,.10,.30),[(1,.221,'35faf1'),(1,.24,'adeedd')],LIGHT,.012)
    # 由前缘到羽梢逐渐向后扫。镜像时反转面序，使两侧都采用正面法线。
    item.vertices=[(x*side, y-.22*x+.62*z, z) for x,y,z in item.vertices]
    if side<0: item.faces=[f[::-1] for f in item.faces]
    return item.build('BreezeWing'+('R' if side>0 else 'L'))


def build(folder):
    folder = Path(folder)
    folder.mkdir(parents=True,exist_ok=True)
    models=[]
    for side in [-1,1]:
        model=make_wing(side)
        models.append(model)
        bpy.ops.object.select_all(action='DESELECT')
        bpy.context.view_layer.objects.active=model
        model.select_set(True)
        assert bpy.ops.export_scene.fbx(filepath=str(folder/(model.name+'.fbx')),use_selection=True,
                 axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',
                 object_types={'MESH'},colors_type='SRGB',prioritize_active_color=True,
                 bake_space_transform=True,mesh_smooth_type='FACE',use_triangles=True,bake_anim=False)=={'FINISHED'}
    return models


if __name__ == '__main__':
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError('请在全新后台进程中启动。')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build(sys.argv[sys.argv.index('--')+1])

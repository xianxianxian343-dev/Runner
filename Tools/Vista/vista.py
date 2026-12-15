"""在独立 Blender 中运行。生成可编辑的湖畔模型、Unity FBX 和镜头预览。"""
import sys
import json
from pathlib import Path
from math import tan
import bpy

ROOT=Path(__file__).resolve().parent
if str(ROOT) not in sys.path:sys.path.insert(0,str(ROOT))
from forms import *
from island import neighborhood, shore
from pasture import hillside, arbor
from skies import cloud_banks, ridge

# 名称、转轴与水平线的夹角、每秒转过的角度。Unity 使用相同的枢轴和角速度。
SAILS={'Sails_Dawn': (22,12), 'Sails_Orchard': (43,18), 'Sails_FarShore': (-27,15)}


def swallow(loc,name,scale):
    """羽翼分三片。UV.y 是从肩至翼尖的距离，Unity 顶点程序按此值拍翼。"""
    m=Form('Swift_'+name,'04 · 晴空',pivot=loc,sun=False)
    with m.at(loc,12,scale):
        m.ball((0,0,0),(.45,.138,.138),'234164',BIRD,8,4)
        m.ball((.33,-.015,.062),(.18,.115,.138),'1e365b',BIRD,7,4)
        m.ball((.134,-.058,-.066),(.315,.123,.099),'fffbde',BIRD,7,4)
        m.ball((.26,-.083,.015),(.142,.078,.132),'e79053',BIRD,7,4)
        m.tube((.45,0,.047),(.64,0,.036),.038,'e7a23d',BIRD,.005,4)
        for s in (-1,1):
            m.panel([(-.12,0,.032),(-.46,s*.09,0),(-1.07,s*.28,.295),(-.53,0,.088)],
                    '153152',BIRD)
            # 翼尖在垂直方向分开，掠过云层时保留剪影。
            m.patch([(.14,s*.07,.06),(.19,s*.54,s*.44),(-.17,s*.86,s*.92),
                    (-.68,s*1.01,s*1.13),(-.34,s*.78,s*.73),(-.49,s*.62,s*.66),
                    (-.25,s*.59,s*.38),(-.39,s*.48,s*.31),(-.19,s*.07,.02)],
                    ((0,1,6,7,8),(1,2,4,5,6),(2,3,4)),
                    ['1d2e55','365b85','29476e','172853','193253','213155','25395b','192d4e','152a4d'],BIRD,
                    [0,.4,.8,1,.83,.72,.54,.46,0])


def create():
    assert not bpy.context.scene.objects, '仅在空的临时场景中构建，防止改变现有用户工程。'
    sc=bpy.context.scene
    sc.unit_settings.system='METRIC'
    sc.unit_settings.scale_length=1.0
    sc.render.fps=30
    R.seed(3215)
    FORMS.clear()
    neighborhood()
    shore()
    # 在岸边留出水面，用于倒影与反光。移动整片城区时连同每个风车轴心一起移动。
    for part in FORMS:
        offset=V((-2.81,7.55,0))
        part.pivot+=offset
        for co in part.v: co+=offset
    cloud_banks()
    ridge()
    lake=Form('Lake','03 · 湖岸',sun=False)
    lake.panel([(-680,2,0),(680,2,0),(680,590,0),(-680,590,0)],'32cadd')
    hillside()
    arbor()
    for i,(x,y,z,s) in enumerate(((-10.8,34,21.31,.48),(-13.12,33,19.9,.37),(-15.36,33.41,20.86,.29),
                                  (-2.67,39,20.55,.36),(5.41,32,19.59,.40))):
        swallow((x,y,z),str(i),s)
    tree=bake_shadows()
    models=[m.write(tree) for m in FORMS if m.v]
    # 在 Blender 材质预览里也显示顶点色，Unity 会为场景统一分配 URP 着色器。
    paint=bpy.data.materials.new('晨曦 · 手调色板')
    paint.use_nodes=True
    nodes=paint.node_tree.nodes
    diffuse=nodes.get('Principled BSDF')
    ink=nodes.new('ShaderNodeVertexColor')
    ink.layer_name='Palette'
    ink.location=(-410,290)
    paint.node_tree.links.new(ink.outputs['Color'],diffuse.inputs['Base Color'])
    diffuse.inputs['Roughness'].default_value=.73
    for model in models:
        model.data.materials.append(paint)
    bpy.context.view_layer.update()
    return models


def export(models,destination):
    bpy.ops.object.select_all(action='DESELECT')
    for o in models:o.select_set(True)
    bpy.context.view_layer.objects.active=models[0]
    destination=Path(destination)
    destination.mkdir(parents=True,exist_ok=True)
    file=destination/'Dawn.fbx'
    status=bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,axis_forward='-Z',axis_up='Y',
        use_space_transform=True,bake_space_transform=False,object_types={'MESH'},
        apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=False,mesh_smooth_type='FACE',
        colors_type='SRGB',prioritize_active_color=True,use_tspace=False,bake_anim=False,path_mode='STRIP')
    assert status=={'FINISHED'} and file.stat().st_size>0
    stat={ob.name:[len(ob.data.vertices),len(ob.data.loop_triangles)] for ob in models}
    (destination/'mesh-counts.json').write_text(json.dumps(stat,indent=2),encoding='utf8')
    print('湖畔布景',len(models),'组，',sum(v[1] for v in stat.values()),'三角面')
    return stat


def studio(models,destination):
    """预览摄影机采用与游戏相同的离轴取景。Blender 用顶点色预览，不需额外贴图。"""
    sc=bpy.context.scene
    sc.name='晨风眺台 · 湖与城'
    cam=bpy.data.objects.new('主页取景',bpy.data.cameras.new('眺台'))
    sc.collection.objects.link(cam)
    sc.camera=cam
    cam.data.sensor_fit='VERTICAL'
    cam.data.lens=24/(2*tan(radians(23)))
    cam.data.shift_x=-.234*16/9
    cam.data.clip_end=700
    cam.location=(0,0,12.2)
    cam.rotation_euler=(pi/2,0,0)
    sc.render.engine='BLENDER_WORKBENCH'
    sc.render.resolution_percentage=100
    sc.render.resolution_x=1920
    sc.render.resolution_y=1080
    sc.display.render_aa='8'
    sc.world=sc.world or bpy.data.worlds.new('湖蓝')
    sc.world.color=(.096,.42,.83)
    sc.view_settings.view_transform='Standard'
    views=[sc.display.shading]
    for area in bpy.context.window_manager.windows[0].screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.overlay.show_overlays=False
            space.clip_end=1000
            space.region_3d.view_perspective='CAMERA'
            space.region_3d.view_camera_zoom=6
            space.camera=cam
            views.append(space.shading)
    for sh in views:
        sh.type='SOLID'
        sh.light='STUDIO'
        sh.studio_light='paint.sl'
        sh.color_type='VERTEX'
        sh.show_object_outline=False
        sh.show_backface_culling=False
    sc.frame_end=1800
    for o in models:
        if o.name not in SAILS:continue
        yaw,speed=SAILS[o.name]
        axis=V((sin(radians(yaw)),-cos(radians(yaw)),0))
        o.rotation_mode='QUATERNION'
        # 用小角度重复取样，避免绕行一周后 Blender 选择更短的插值路径。
        for i in range(121):
            from mathutils import Quaternion
            o.rotation_quaternion=Quaternion(axis,radians(speed*i*.5))
            o.keyframe_insert('rotation_quaternion', frame=1+i*15)
    sc.frame_set(1)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=bpy.data.objects['Mill_Dawn']
    status=bpy.ops.wm.save_as_mainfile(filepath=str(Path(destination)/'Windrise_Lakeside.blend'),
                                      compress=True,copy=True)
    assert status=={'FINISHED'}


def build(folder):
    models=create()
    stats=export(models,folder)
    studio(models,folder)
    return stats


if __name__=='__main__':
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError('请使用无文件的独立 Blender 后台环境运行')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build(sys.argv[sys.argv.index('--')+1])

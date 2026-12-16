"""在独立 Blender 中重制九组道路障碍。材质槽、轮轴和资源路径都是游戏接口。"""
import sys,json,math
from pathlib import Path
sys.dont_write_bytecode=True
ROOT=Path(__file__).resolve().parent
if str(ROOT) not in sys.path:sys.path.insert(0,str(ROOT))
from atelier import *
from markers import barricade,overhead
from road import hay,ramp
from freight import crates,barrels
from wagons import cart,wheels,carriage
from proof import read_back

# 老资源使用两套 FBX 轴声明，Unity 预制体再把根节点旋转覆盖为零。
# 写出时把实物几何统一成 Y 向上、Z 由玩家指向终点，维持每个文件原来的轴声明。
LEGACY=('Barrels','Cart','CrateStack','HayBale','LowBarricade')
BOUNDS={
    'Barrels':(1.6,1.3,2.2),'Cart':(1.6,3.2,2.1),'CrateStack':(1.6,1.4,2.2),
    'HayBale':(1.6,1.,.85),'LowBarricade':(1.6,.5,.85),'WideLowBarrier':(3.6,.55,.85),
    'MovingCarriage':(1.6,4.2,2.3),'OverheadBeam':(1.75,.6,2.55),'WoodenRamp':(1.6,3.8,1.85)}


def paint():
    mat=bpy.data.materials.new('M_WanderGoods')
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    node=nodes.new('ShaderNodeVertexColor')
    node.layer_name='Palette'
    node.location=(-375,270)
    bsdf=nodes.get('Principled BSDF')
    mat.node_tree.links.new(node.outputs['Color'],bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value=.692
    return mat


def create():
    sc=bpy.context.scene
    sc.unit_settings.system='METRIC'
    sc.unit_settings.scale_length=1
    sc.world=bpy.data.worlds.new('晴空')
    sc.world.color=(.176,.258,.335)
    mat=paint()
    groups={}
    for shape in (barricade(),barricade(True),overhead(),hay(),ramp(),crates(),barrels(),cart()):
        root=shape.write(mat)
        groups[shape.name.removeprefix('Obstacle_')]=[root]
    # 旧运动脚本按以下子节点名寻找轮组，两组轮子只绕各自的 X 轴转动。
    root=carriage().write(mat)
    groups['MovingCarriage']=[root,wheels('Front').write(mat,root,(0,-1.25,.42)),
                              wheels('Rear').write(mat,root,(0,1.25,.42))]
    bpy.context.view_layer.update()
    return groups


def inspect(groups):
    assert set(groups)==set(BOUNDS)
    body,front,rear=groups['MovingCarriage']
    for wheel,y in ((front,-1.25),(rear,1.25)):
        assert wheel.parent==body and np.allclose(wheel.location,(0,y,.42))
        p=np.asarray([v.co[:] for v in wheel.data.vertices])
        # 对任意角度，轮组离 X 轴的最大距离都不能超出旧的轮径。
        assert np.isclose(np.linalg.norm(p[:,1:],axis=1).max(),.42)
        assert np.isclose(np.max(abs(p[:,0])),.8)
    unrolled=np.asarray([v.co[:] for v in body.data.vertices])
    assert np.allclose(unrolled.min(axis=0),[-.76,-2.1,.34])
    assert np.allclose(unrolled.max(axis=0),[.76,2.1,2.3])
    report={}
    for key,objects in groups.items():
        verts=np.asarray([tuple(ob.matrix_world@v.co) for ob in objects for v in ob.data.vertices])
        lo,hi=verts.min(axis=0),verts.max(axis=0)
        dims=BOUNDS[key]
        assert np.max(abs((hi-lo)-dims))<.0001,(key,lo,hi,hi-lo,dims)
        assert np.linalg.norm([lo[0]+hi[0],lo[1]+hi[1],lo[2]])<.0001,(key,lo,hi)
        assert len(objects)==(3 if key=='MovingCarriage' else 1)
        for ob in objects:
            assert len(ob.data.materials)==1
            assert np.allclose(ob.scale,(1,1,1))
            assert len(ob.data.vertices)<20000
            assert ob.data.color_attributes.get('Palette') and ob.data.uv_layers.get('Pigment')
            assert len(ob.data.loop_triangles)<12000
        report[key]=dict(renderers=len(objects),triangles=sum(len(o.data.loop_triangles) for o in objects),
                         dimensions=dims,locations={o.name:list(o.location)for o in objects})
    print('模型统计',[(k,v['triangles'])for k,v in report.items()])
    return report


def export(groups,dst):
    dst.mkdir(parents=True,exist_ok=True)
    for key,objects in groups.items():
        file=dst/('Obstacle_'+key+'.fbx')
        bpy.ops.object.select_all(action='DESELECT')
        old=key in LEGACY
        # 旧五件朝向先做一次精确半转，再由 FBX 写入 Y-up，旋转不留在物体变换上。
        turn=Matrix.Diagonal((-1.,-1.,1.,1.))
        for ob in objects:
            if old:ob.data.transform(turn)
            ob.select_set(True)
        bpy.context.view_layer.objects.active=objects[0]
        try:
            status=bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,axis_forward='-Z' if old else 'Z',
                axis_up='Y',use_space_transform=True,bake_space_transform=True,object_types={'MESH'},
                apply_scale_options='FBX_SCALE_ALL',use_mesh_modifiers=False,mesh_smooth_type='FACE',
                colors_type='SRGB',prioritize_active_color=True,use_tspace=False,bake_anim=False,path_mode='STRIP',
                use_triangles=True)
            assert status=={'FINISHED'} and file.stat().st_size>0
        finally:
            if old:
                for ob in objects:ob.data.transform(turn)


def studio(groups,dst):
    sc=bpy.context.scene
    order=('Barrels','Cart','MovingCarriage','CrateStack','OverheadBeam','HayBale',
           'LowBarricade','WoodenRamp','WideLowBarrier')
    for key,objects in groups.items():
        i=order.index(key)
        objects[0].location+=V((((i%3)-1)*3.93,(1-i//3)*4.92,0))
    cam=bpy.data.objects.new('商队道具 · 全景',bpy.data.cameras.new('木作'))
    sc.collection.objects.link(cam)
    sc.camera=cam
    cam.data.type='ORTHO'
    cam.data.ortho_scale=16.7
    cam.location=V((5.1,-22,15.4))
    cam.rotation_euler=(V((0,0,1.0))-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.engine='BLENDER_WORKBENCH'
    sc.render.resolution_percentage=100
    sc.render.resolution_x=1920
    sc.render.resolution_y=1440
    sc.display.render_aa='8'
    sc.view_settings.view_transform='Standard'
    views=[sc.display.shading]
    for area in bpy.context.window_manager.windows[0].screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active
            space.camera=cam
            space.overlay.show_overlays=False
            space.region_3d.view_perspective='CAMERA'
            space.region_3d.view_camera_zoom=7
            views.append(space.shading)
    for s in views:
        s.type='SOLID'
        s.light='STUDIO'
        s.studio_light='paint.sl'
        s.color_type='VERTEX'
        s.show_object_outline=False
        s.show_backface_culling=True
        s.show_cavity=True
        s.cavity_type='WORLD'
        s.curvature_ridge_factor=.712
        s.curvature_valley_factor=.631
    bpy.context.scene.display.matcap_ssao_distance=.139
    bpy.context.scene.display.matcap_ssao_attenuation=.68
    bpy.ops.object.select_all(action='DESELECT')
    status=bpy.ops.wm.save_as_mainfile(filepath=str(dst/'Windrise_Caravan.blend'),compress=True,copy=True)
    assert status=={'FINISHED'}


def run(dst):
    if not bpy.app.background or '--factory-startup' not in sys.argv:
        raise RuntimeError('仅在独立后台工厂环境运行。')
    if dst.exists() and any(dst.iterdir()):raise FileExistsError('请指定空目录')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    groups=create()
    report=inspect(groups)
    fbx=dst/'Assets'/'Art'/'Models'/'Mondstadt'
    export(groups,fbx)
    studio(groups,dst)
    # 回读在保存之后执行，直到最终资产校验通过才写出统计文件。
    read_back(fbx,report)
    (dst/'caravan-counts.json').write_text(json.dumps(report,indent=2),encoding='utf8')


if __name__=='__main__':
    run(Path(sys.argv[sys.argv.index('--')+1]).resolve())

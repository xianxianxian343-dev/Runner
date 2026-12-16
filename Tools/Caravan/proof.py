"""FBX 写完后用 Blender 原生导入器回读，检查交付件而非只检查建模中的场景。"""
import bpy
import numpy as np


def wheel_clearance(body, front, rear):
    """在导入后的 Y-up 局部坐标求最小净距下界。X 轴贯通的轴杆按设计穿过轴承，单独排除。"""
    verts=np.asarray([v.co[:] for v in body.data.vertices])
    mesh=verts[np.asarray([f.vertices[:]for f in body.data.loop_triangles])]
    gap=1.
    for wheel,offset in ((front,-1.25),(rear,1.25)):
        assert wheel.parent==body and np.allclose(wheel.location,(0,.42,offset))
        assert np.allclose(wheel.rotation_euler,(0,0,0))
        p=np.asarray([v.co[:] for v in wheel.data.vertices])
        radius=np.linalg.norm(p[:,1:],axis=1)
        assert np.isclose(radius.max(),.42)
        # 除了轴杆，轮缘、轮毂和辐条全部限制在两个同心实圆柱内。
        # 对每个车身三角形，用包围盒到这两个圆柱的距离做下界，覆盖所有转角。
        assert np.min(abs(p[radius>.057,0]))>.5699
        boxes=mesh-np.asarray((0,.42,offset))
        lo,hi=boxes.min(axis=1),boxes.max(axis=1)
        lateral=np.maximum(.5699-np.maximum(abs(lo[:,0]),abs(hi[:,0])),0)
        distance=np.linalg.norm(np.maximum(np.maximum(lo[:,1:],-hi[:,1:]),0),axis=1)
        gap=min(gap,float(np.hypot(lateral,np.maximum(distance-.42,0)).min()))
    assert gap>.0199,'车轮旋转会进入护板范围'
    return round(gap*1000,2)


def read_back(path,report):
    """独立启动的生成进程已保存可编辑源文件，这里逐件载入核对网格标识、材质和控制通道。"""
    for key,stats in report.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        label='Obstacle_'+key
        file=path/(label+'.fbx')
        assert bpy.ops.wm.fbx_import(filepath=str(file))=={'FINISHED'}
        bpy.context.view_layer.update()
        objects=bpy.context.scene.objects
        assert set(objects.keys())==set(stats['locations'])
        assert sum(len(o.data.loop_triangles)for o in objects)==stats['triangles']
        pts=np.asarray([tuple(o.matrix_world@v.co) for o in objects for v in o.data.vertices])
        assert np.allclose(np.ptp(pts,axis=0),stats['dimensions'],atol=.0001)
        assert abs(pts[:,2].min())<.0001
        for o in objects:
            mesh=o.data
            assert mesh.name==o.name+'.001'
            assert [m.name for m in mesh.materials]==['M_WanderGoods']
            assert mesh.color_attributes.get('Palette') and np.allclose(o.scale,(1,1,1))
            uv=np.asarray([q.uv[:]for q in mesh.uv_layers['Pigment'].data])
            assert np.allclose(uv[:,0],np.rint(uv[:,0]))
            assert uv[:,1].min()>.49 and uv[:,1].max()<=1.
            assert all(len(f.vertices)==3 for f in mesh.polygons)
        root=objects[label]
        assert not root.parent and np.allclose(root.location,(0,0,0))
        local=np.asarray([v.co[:] for v in root.data.vertices])
        if key=='MovingCarriage':
            stats['wheel_clearance_mm']=wheel_clearance(root,objects['Wheels_Front'],objects['Wheels_Rear'])
        if key=='WoodenRamp':
            # 靠近玩家的一端保持最低。踏板上仅铆钉和装饰允许 3 厘米的浮雕高度。
            assert local[local[:,2]<-1.77,1].max()<.003
            assert np.isclose(local[local[:,2]>1.77,1].max(),1.85)
            assert np.max(local[:,1]-(local[:,2]+1.9)*1.85/3.8)<.03
        if key=='OverheadBeam':
            # 限高杆中间的滚动区，下面有 1.25 米净空。
            panels=local[np.asarray([f.vertices[:]for f in root.data.loop_triangles])]
            spans=(panels[:,:,0].min(axis=1)<=0)&(panels[:,:,0].max(axis=1)>=0)
            assert np.isclose(panels[spans,:,1].min(),1.25)
            assert abs(local[local[:,1]<1.249,0]).min()>.632

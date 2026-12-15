"""把主页的镜头、五只燕子的扑翼和远景运动烘到 Blender 时间轴，仅作分镜预览。
FBX 在调用本模块之前已导出，游戏继续由 LakesideStage 和顶点着色器实时驱动。
"""
from math import sin, cos, pi, exp, radians
from mathutils import Vector as V, Quaternion


def linear(owner, name):
    """同速运动统一使用线性插值，燕群在镜头外重置时不让曲线过冲。"""
    action=owner.animation_data.action
    action.name=name
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for key in curve.keyframe_points:
                        key.interpolation='LINEAR'


def wings(obj):
    """沿用模型 Pigment.y 的翼尖权重。两条独立形态键分别负责拍翼与前后收拢。"""
    mesh=obj.data
    strength=[0.]*len(mesh.vertices)
    uv=mesh.uv_layers['Pigment'].data
    for loop in mesh.loops:
        strength[loop.vertex_index]=uv[loop.index].uv.y
    obj.shape_key_add(name='翼展原位')
    flap=obj.shape_key_add(name='拍翼',from_mix=False)
    sweep=obj.shape_key_add(name='收翼',from_mix=False)
    flap.slider_min=sweep.slider_min=-1
    for i,w in enumerate(strength):
        flap.data[i].co.z+=.26*w
        sweep.data[i].co.y+=.12*w
    return flap,sweep


def crossing(obj,i):
    """从画面右侧飞出后再从左侧进入，越界前后的相邻帧都在相机之外。"""
    p=obj.location.copy()
    speed=3.44 if i<3 else 2.66
    flap,sweep=wings(obj)
    last=0.
    for step in range(1801):
        t=step/30
        a=t*.74+i*.7
        x=33-((33-p.x-t*speed)%110)
        obj.location=(x,p.y+2.7*sin(a*.58),p.z+1.13*sin(a))
        obj.rotation_euler=(0,radians(-14*cos(a)),0)
        if abs(last-x)>80:
            prev=t-1/30
            u=prev*.74+i*.7
            obj.location=(33-((33-p.x-prev*speed)%110),p.y+2.7*sin(u*.58),p.z+1.13*sin(u))
            obj.keyframe_insert('location',frame=step)
            obj.location=(x,p.y+2.7*sin(a*.58),p.z+1.13*sin(a))
        if step%6==0 or abs(last-x)>80:
            obj.keyframe_insert('location',frame=step+1)
            obj.keyframe_insert('rotation_euler',frame=step+1)
        last=x
        phase=t*16+x*6.2
        flap.value=sin(phase)
        sweep.value=cos(phase)
        flap.keyframe_insert('value',frame=step+1)
        sweep.keyframe_insert('value',frame=step+1)
    # Blender 5 会给位置和形态键分配同一个动作里的两个槽。
    keys=obj.data.shape_keys
    if keys.animation_data.action==obj.animation_data.action:
        linear(obj,'飞燕 · 轨迹与振翅 %02d'%(i+1))
    else:
        linear(obj,'飞燕 · 路线 %02d'%(i+1))
        linear(keys,'飞燕 · 振翅 %02d'%(i+1))


def animate(sc,cam,models,sails):
    sc.frame_start=1
    sc.frame_end=1800
    for step in range(0,1801,5):
        t=step/30
        x=.24*sin(.36*t)-.26*(1-exp(-2.8*t))
        cam.location=(x,.17*sin(t*.39)+.4*exp(-1.8*t),12.2+.051*sin(t*.72))
        cam.rotation_euler=(pi/2-radians(.1*sin(t*.37)),0,radians(1.42+.35*x))
        cam.keyframe_insert('location',frame=step+1)
        cam.keyframe_insert('rotation_euler',frame=step+1)
    linear(cam,'湖岸 · 初生之星取景')
    # Unity 的城镇根节点在 Y 轴上翻转 180 度，以下已换成 Blender 的 Z 朝上坐标。
    for obj in models:
        if obj.name not in sails:continue
        yaw,speed=sails[obj.name]
        axis=V((-sin(radians(yaw)),cos(radians(yaw)),0))
        obj.rotation_mode='QUATERNION'
        for i in range(121):
            obj.rotation_quaternion=Quaternion(axis,radians(speed*i*.5))
            obj.keyframe_insert('rotation_quaternion',frame=1+i*15)
        linear(obj,'风车 · '+obj.name)
    # 与 LakesideBuilder 中按名称排序的初相位保持一致。
    def group(prefix):
        return sorted([o for o in models if o.name.startswith(prefix)],key=lambda o:o.name)

    for i,obj in enumerate(group('Skiff_')):
        start=obj.location.copy()
        speed=1.23 if i==0 else 1.05
        for step in range(0,1801,6):
            a=(step/30)*speed+2.7*i
            obj.location=start+V((-.73*sin(.21*a),-.22*cos(.41*a),.086*sin(a)))
            obj.rotation_euler=(0,radians(3.72*sin(a+.81)),0)
            obj.keyframe_insert('location',frame=step+1)
            obj.keyframe_insert('rotation_euler',frame=step+1)
        linear(obj,'帆船 · '+obj.name)
    for i,obj in enumerate(group('Cumulus_')):
        start=obj.location.copy()
        for step in range(0,1801,15):
            t=step/30
            obj.location=start+V((15*sin(t*(.034-.006*i)),0,.91*sin(t*.17+.25*i)))
            obj.keyframe_insert('location',frame=step+1)
        linear(obj,'积云 · '+obj.name)
    for i,obj in enumerate(group('Swift_')):
        crossing(obj,i)
    for label,frame in (('晨风起',1),('燕群掠过湖面',95),('湖畔',327),('帆影摇曳',566),
                        ('磨坊帆影',762),('飞鸟重返城镇',1008),('拱桥远景',1388),('明亮云顶',1610)):
        sc.timeline_markers.new(label,frame=frame)
    sc.frame_set(1)

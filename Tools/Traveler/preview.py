"""在 FBX 导出完成后加入可播放的双衣装动作对照，无需额外脚本即可在 Blender 内播放。"""
import math
import bpy
from mathutils import Vector


# 名称、重复次数、截取帧数、时间轴标记。换道之间插入跑步，便于比较两套绑定的落脚相位。
ROUTINE = (
    ('Run', 4, None, '起跑'),
    ('Left', 1, None, '左移'),
    ('Run', 2, None, ''),
    ('Right', 1, None, '右移'),
    ('Run', 2, None, ''),
    ('Jump', 1, None, '跳跃'),
    ('Land', 1, None, '落地'),
    ('Run', 2, None, ''),
    ('Roll', 1, None, '下滑翻滚'),
    ('Run', 2, None, ''),
    ('Jump', 1, 13, '起跳'),
    ('Dive', 1, None, '速降'),
    ('Roll', 1, None, '衔接翻滚'),
    ('Run', 2, None, ''),
    ('Glide', 2, None, '滑翔'),
    ('Dive', 1, None, '收翼'),
    ('Roll', 1, None, ''),
    ('Run', 2, None, ''),
    ('Stumble', 1, None, '失衡'),
    ('Idle', 1, None, '待机'),
    ('Showcase', 1, None, '衣装展示'),
)


def preview_pair(scene, origin, arm, mesh):
    """复用骨架、网格和动作数据，只有物体变换、NLA 轨与蒙皮目标属于预览场景。"""
    actor = arm.copy()
    actor.animation_data_clear()
    actor.name = arm['outfit'] + '_PreviewRig'
    actor.parent = origin
    scene.collection.objects.link(actor)
    body = mesh.copy()
    body.name = arm['outfit'] + '_PreviewBody'
    body.parent = actor
    for bind in body.modifiers:
        if bind.type == 'ARMATURE' and bind.object == arm:
            bind.object = actor
    scene.collection.objects.link(body)
    actor.animation_data_create()
    return actor


def portrait(source, pair, index, duration):
    """把主页构图保存在独立场景。摄像机与展示副本不进入 FBX。"""
    from mathutils import Quaternion
    name, target, distance, pitch, yaw, roll, fov = (
        ('03 · 初生之星', (-.059, -.159, 1.192), .808, 6.2, 0, -8, 51.5),
        ('04 · 复地重天', (.14, -.042, 1.178), 1.068, -3, -8, -3, 46))[index]
    studio = bpy.data.scenes.new(name)
    studio.unit_settings.system = 'METRIC'
    studio.frame_end = duration
    studio.sync_mode = 'FRAME_DROP'
    studio.render.fps = source.render.fps
    studio.render.resolution_x = studio.render.resolution_y = 1200
    studio.render.engine = 'BLENDER_WORKBENCH'
    studio.view_settings.view_transform = 'Standard'
    studio.display.shading.color_type = 'TEXTURE'
    studio.display.shading.light = 'FLAT'
    studio.display.shading.show_object_outline = True
    studio.display.shading.object_outline_color = (.12, .075, .14)
    studio.world = bpy.data.worlds.new(name + ' · 天色')
    studio.world.color = (.12, .34, .61)
    actor = preview_pair(studio, None, *pair)
    actor.location = (0,0,0)
    actor.name = actor['outfit'] + '_Portrait'
    actor.animation_data.action = bpy.data.actions[actor['outfit']+'_Showcase']
    actor.animation_data.action_slot = actor.animation_data.action.slots[0]
    armature = actor.data
    armature.display_type = 'STICK'
    lens = bpy.data.objects.new(name+' · 镜头', bpy.data.cameras.new(name))
    studio.collection.objects.link(lens)
    studio.camera = lens
    lens.data.sensor_fit = 'VERTICAL'
    lens.data.lens = lens.data.sensor_height / (2*math.tan(math.radians(fov/2)))
    a, b = math.radians(pitch), math.radians(yaw)
    forward = Vector((math.sin(b)*math.cos(a), math.cos(b)*math.cos(a), -math.sin(a)))
    lens.location = Vector(target) - forward*distance
    lens.rotation_mode = 'QUATERNION'
    lens.rotation_quaternion = forward.to_track_quat('-Z','Y') @ Quaternion((0,0,1),math.radians(roll))
    studio.frame_set(1)


def preview(scene, characters, durations):
    """编辑场景始终保留独立的 Run 动作。连播场景的位移轨只作用于一个父空物体。"""
    scene.name = '02 · 单项动作编辑'
    stage = bpy.data.scenes.new('01 · 双衣装动作连播')
    stage.render.fps = scene.render.fps
    stage.unit_settings.system = 'METRIC'
    stage.sync_mode = 'FRAME_DROP'
    stage.world = scene.world
    origin = bpy.data.objects.new('预览位移 · 不导出', None)
    origin.empty_display_size = .14
    stage.collection.objects.link(origin)
    twins = [preview_pair(stage, origin, arm, body) for arm, body in characters]

    start, x, z = 1, 0., 0.
    for index, (name, repeat, take, label) in enumerate(ROUTINE, 1):
        duration = (take or durations[name]) * repeat
        if label:
            stage.timeline_markers.new(label, frame=start)
        for actor in twins:
            action = bpy.data.actions[actor['outfit'] + '_' + name]
            track = actor.animation_data.nla_tracks.new()
            track.name = f'{index:02} · {label or name}'
            strip = track.strips.new(name, start, action)
            strip.name = track.name
            strip.action_slot = action.slots[0]
            strip.extrapolation = 'HOLD_FORWARD'
            if take:
                strip.action_frame_end = 1 + take
            strip.repeat = repeat
            if index > 1:
                strip.blend_in = 12 if name in ('Idle','Showcase') else 2
            assert abs(strip.frame_end - start - duration) < .001

        # 镜头内缩短横移和滑翔的行程。游戏里完整的三车道位移与腾空轨迹仍由 Unity 物理计算。
        x0, z0 = x, z
        for tick in range(duration + 1):
            u = tick / duration
            smooth = u*u*(3 - 2*u)
            if name in ('Left', 'Right'):
                x = x0 + (.48 if name == 'Left' else -.48) * smooth
            if name == 'Jump':
                t = tick / durations[name]
                z = 6*t*(1-t)
            elif name == 'Dive':
                z = z0*(1-u*u)
            elif name == 'Glide':
                ease = min(1., tick/15)
                z = (1.37 + .052*math.sin(4*math.pi*u))*ease*ease*(3-2*ease)
            else:
                z = 0.
            origin.location = x, 0, z
            origin.keyframe_insert(data_path='location', frame=start+tick)
        start += duration
    origin.animation_data.action.name = 'Preview_Path'
    stage.frame_start, stage.frame_end = 1, start - 1
    stage.frame_set(1)
    origin.hide_select = True
    for index, pair in enumerate(characters):
        portrait(scene, pair, index, durations['Showcase'])
    window = bpy.context.window_manager.windows[0]
    window.scene = stage
    stage.view_layers[0].objects.active = twins[0]
    # 对照画面留出跳跃的高度。骨骼叠加层可在视口右上角重新打开。
    for area in window.screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.region_3d.view_distance = 4.4
            space.region_3d.view_location = (.18, 0, 1.44)
            space.region_3d.view_rotation = Vector((.32, 1, -.075)).to_track_quat('-Z','Y')
            space.region_3d.view_perspective = 'ORTHO'
    bpy.context.view_layer.update()

    # 在两段动作的混合帧中，插值后的鞋尖偶尔会低于两边的接地点。
    # 以两套衣装中较低的一侧为基准，仅抬高预览空物体，不回写骨骼动作或 FBX。
    bodies = [ob for ob in stage.objects if ob.type == 'MESH']
    for frame in range(1, stage.frame_end + 1):
        stage.frame_set(frame)
        graph = bpy.context.evaluated_depsgraph_get()
        low = min((obj.matrix_world @ Vector(c)).z
                  for obj in (ob.evaluated_get(graph) for ob in bodies)
                  for c in obj.bound_box)
        if low < 0:
            origin.location.z += .001 - low
            origin.keyframe_insert(data_path='location', index=2, frame=frame)
    stage.frame_set(1)
    return stage

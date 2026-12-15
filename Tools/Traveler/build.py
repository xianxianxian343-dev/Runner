"""在 Blender 后台重建荧的动作与 Unity FBX。命令和目录结构见同目录说明。"""
import sys
import shutil
from pathlib import Path

import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from prepare import COSTUMES, import_skin
from motion import Performer, LENGTHS
from preview import preview


def export_skin(arm, body, destination):
    """每个动作只建一条导出用 NLA 轨。避免两个不同骨架互相带入对方的片段。"""
    destination = Path(destination)
    destination.mkdir(exist_ok=True, parents=True)
    costume = arm['outfit']
    file = destination / (costume + '.fbx')
    for mat in body.data.materials:
        image = next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE')
        shutil.copyfile(bpy.path.abspath(image.filepath), destination / (mat.name + '.png'))
    scene = bpy.context.scene
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    body.select_set(True)
    data = arm.animation_data
    previous = data.action
    data.action = None
    for pb in arm.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.scale = (1, 1, 1)
    tracks = []
    try:
        scene.frame_set(1)
        for name in LENGTHS:
            action = bpy.data.actions[costume+'_'+name]
            track = data.nla_tracks.new()
            track.name = name
            tracks.append(track)
            strip = track.strips.new(name, 1, action)
            strip.name = name
            strip.action_slot = action.slots[0]
            strip.extrapolation = 'NOTHING'
        bpy.context.view_layer.update()
        status = bpy.ops.export_scene.fbx(
            filepath=str(file), use_selection=True, axis_forward='-Z', axis_up='Y',
            use_space_transform=True, bake_space_transform=False,
            object_types={'MESH', 'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL',
            use_mesh_modifiers=False, mesh_smooth_type='FACE', use_tspace=True,
            add_leaf_bones=False, use_armature_deform_only=True,
            bake_anim=True, bake_anim_use_all_bones=False, bake_anim_use_all_actions=False,
            bake_anim_use_nla_strips=True, bake_anim_simplify_factor=.15,
            bake_anim_force_startend_keying=True, bake_anim_step=1., path_mode='STRIP')
        assert status == {'FINISHED'} and file.stat().st_size > 0
    finally:
        for track in tracks:
            data.nla_tracks.remove(track)
        data.action = previous
        scene.frame_set(1)
    return file.stat().st_size


def save_studio(characters, path):
    """将游戏资产和可继续编辑的工程分开。预览工程左右并排，Action 编辑器可以单独切动作。"""
    scene = bpy.context.scene
    bpy.ops.object.select_all(action='DESELECT')
    for i, (arm, body) in enumerate(characters):
        arm.location.x = (-.68, .68)[i]
        for mat in body.data.materials:
            image = next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE')
            if not image.packed_file:
                image.pack()
            image.filepath_raw = '//Textures/' + mat.name + '.png'
        arm.animation_data.action = bpy.data.actions[arm['outfit']+'_Run']
        arm.data.display_type = 'STICK'
        arm.select_set(True)
    bpy.context.view_layer.objects.active = characters[0][0]
    scene.frame_start = 1
    scene.frame_end = LENGTHS['Run']
    scene.frame_set(1)
    # 默认打开时展示正面全身并使用贴图预览。切回叠加层即可编辑骨骼。
    from mathutils import Vector
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != 'VIEW_3D':
                continue
            space = area.spaces.active
            space.overlay.show_overlays = False
            space.shading.type = 'SOLID'
            space.shading.color_type = 'TEXTURE'
            space.shading.light = 'FLAT'
            space.region_3d.view_distance = 3.15
            space.region_3d.view_location = (0, 0, .79)
            space.region_3d.view_rotation = Vector((.27, 1, -.08)).to_track_quat('-Z', 'Y')
            space.region_3d.view_perspective = 'ORTHO'
    preview(scene, characters, LENGTHS)
    bpy.data.orphans_purge(do_recursive=True)
    status = bpy.ops.wm.save_as_mainfile(filepath=str(path), compress=True, copy=True)
    assert status == {'FINISHED'}


def build(root, output, studio):
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError('请在全新的 Blender 后台进程中运行，保护当前打开的工程。')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    pairs = []
    for index in range(len(COSTUMES)):
        arm, body = import_skin(root, index)
        performer = Performer(arm, body, index)
        for clip in LENGTHS:
            performer.animate(clip)
        export_skin(arm, body, output)
        pairs.append((arm, body))
    save_studio(pairs, studio)


if __name__ == '__main__':
    build(*sys.argv[sys.argv.index('--')+1:])

"""统一生成四种拾取物、两个翼面和可继续编辑的 Blender 工程。命令见仓库首页。"""
import sys
from pathlib import Path
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import treasures
import wing


def build(output, studio):
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError('请使用独立的空白 Blender 后台进程。')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objects = treasures.build(output)
    wings = wing.build(output)
    # 模型在原点完成导出后再排展示位置，保留 Unity 折叠双翼所需的肩背原点。
    for piece in wings:
        piece.location.z = 1.12
    for obj in objects + wings:
        assert obj.data.color_attributes.active_color is not None, obj.name
        obj.select_set(False)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                view = area.spaces.active.region_3d
                view.view_location = (0, 0, .54)
                view.view_distance = 4.31
    bpy.context.view_layer.update()
    Path(studio).parent.mkdir(exist_ok=True, parents=True)
    status = bpy.ops.wm.save_as_mainfile(filepath=str(studio), compress=True, copy=True)
    assert status == {'FINISHED'}


if __name__ == '__main__':
    build(*sys.argv[sys.argv.index('--')+1:])

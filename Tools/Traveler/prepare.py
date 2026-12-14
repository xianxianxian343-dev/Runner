"""将两套 FBX 的拷贝整理成米制、面向 -Y 的游戏骨架。仅处理本次导入的数据。"""
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

COSTUMES = ('FirstStar', 'NewWorld')
# 两个来源使用了不同的坐标系与休息姿势，按实际包围盒检测单位。
TEXTURES = (
    {'Face': '颜.png', 'Hair': '髪.png', 'Body': '衣.png'},
    {k: f'*_{k}_Diffuse.png' for k in ('Face', 'Hair', 'Body', 'Pupil')},
)


def source_file(root, index):
    label = ('初升', '复地')[index]
    files = [p for p in Path(root).rglob('*.fbx') if '荧' in str(p) and label in str(p)]
    if len(files) != 1:
        raise ValueError(f'需要一份 {label} FBX，找到 {files}')
    return files[0]


def material_group(name, index):
    name = name.split('Mat_')[-1].split('.')[0]
    if index:
        return 'Face' if name == 'Brow' else name
    if name in ('Hair', 'Eye'):
        return 'Hair'
    if name in ('Headpiece', 'Flower', 'Clothes', 'Ribbon', 'Skirt', 'Shorts'):
        return 'Body'
    return 'Face'


def make_materials(folder, index):
    materials = {}
    for key, pattern in TEXTURES[index].items():
        file = next(folder.rglob(pattern))
        mat = bpy.data.materials.new(COSTUMES[index] + '_' + key)
        tree = mat.node_tree
        shader = next(n for n in tree.nodes if n.type == 'BSDF_PRINCIPLED')
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(str(file), check_existing=False)
        tex.location = (-420, 300)
        tree.links.new(tex.outputs['Color'], shader.inputs['Base Color'])
        shader.inputs['Roughness'].default_value = .84
        tree.nodes.active = tex
        materials[key] = mat
    return materials


def reduce_shapes(obj, index):
    """保留预览中使用的眨眼和微笑。大幅减少全身网格的无关形态通道。"""
    shapes = obj.data.shape_keys
    if not shapes:
        return
    names = ({'まばたき': 'Blink', '口角上げ': 'Smile'},
             {'Eye_WinkA_L': 'BlinkL', 'Eye_WinkA_R': 'BlinkR',
              'Mouth_Smile01': 'Smile'})[index]
    for key in list(shapes.key_blocks)[1:]:
        if key.name in names:
            key.name = names[key.name]
            key.value = 0
        else:
            obj.shape_key_remove(key)
    if len(shapes.key_blocks) == 1:
        obj.shape_key_clear()


def set_materials(mesh, materials, index):
    # 同一张底图只保留一个材质槽。先保存面映射，再清除旧槽。
    slots = [material_group(mat.name, index) for mat in mesh.materials]
    keys = list(dict.fromkeys(slots))
    remap = [keys.index(s) for s in slots]
    faces = [remap[f.material_index] for f in mesh.polygons]
    mesh.materials.clear()
    for key in keys:
        mesh.materials.append(materials[key])
    mesh.polygons.foreach_set('material_index', faces)
    mesh.update()


def lock_slots(mesh, materials, index):
    """Unity 预制体按子网格序号绑定材质，合并多片 FBX 后须显式固定槽位。"""
    order = (('Face', 'Hair', 'Body'), ('Hair', 'Body', 'Pupil', 'Face'))[index]
    canonical = [materials[name] for name in order]
    if set(mesh.materials) != set(canonical):
        raise ValueError(f'{COSTUMES[index]} 的材质组已发生变化，请检查贴图与预制体')
    # Blender 的合并顺序可能随导入器和场景对象顺序而变。保留每张脸原来引用的材质。
    remap = [canonical.index(mat) for mat in mesh.materials]
    mapped = [remap[f.material_index] for f in mesh.polygons]
    mesh.materials.clear()
    for mat in canonical:
        mesh.materials.append(mat)
    mesh.polygons.foreach_set('material_index', mapped)
    mesh.update()


def clean_body(mesh):
    """只删除同向、同位置的重复面，分离的 UV 缝、眼皮形态和发片自定义法线都保留。"""
    import bmesh
    old_normals = [n.vector.copy() for n in mesh.corner_normals]
    bm = bmesh.new()
    bm.from_mesh(mesh)
    uv = bm.loops.layers.uv.active
    original = bm.loops.layers.int.new('CornerIndex')
    seen, repeated = {}, []
    for f in bm.faces:
        signature = tuple(sorted(tuple(round(k, 6) for k in v.co) for v in f.verts))
        if signature in seen and seen[signature].normal.dot(f.normal) > .9999:
            repeated.append(f)
            continue
        seen[signature] = f
        for loop, corner in zip(f.loops, mesh.polygons[f.index].loop_indices):
            loop[original] = corner
        # 纯色装饰的单点/单线 UV 展开不到 0.1 纹素，防止切线退化。
        a, b, c = [l[uv].uv for l in f.loops]
        if abs((b-a).cross(c-a)) < 1e-11:
            delta = b - a
            if delta.length < 1e-6:
                delta = c - a
                if delta.length < 1e-6:
                    b.x += .000025
                    c.y += .000025
                else:
                    b += delta.orthogonal().normalized() * .000025
            else:
                c += delta.orthogonal().normalized() * .000025
    bmesh.ops.delete(bm, geom=repeated, context='FACES')
    # 有些原始面片在同一条边上连接了三张脸。拆开渲染边，不改变坐标或蒙皮。
    bad = [e for e in bm.edges if len(e.link_faces) > 2]
    if bad:
        bmesh.ops.split_edges(bm, edges=bad)
    remapped = [old_normals[l[original]] for f in bm.faces for l in f.loops]
    bm.loops.layers.int.remove(original)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    mesh.normals_split_custom_set(remapped)


def import_skin(root, index):
    file = source_file(root, index)
    scene = bpy.context.scene
    initial = set(bpy.data.objects)
    if bpy.ops.wm.fbx_import(filepath=str(file), use_anim=False) != {'FINISHED'}:
        raise RuntimeError('导入失败 ' + str(file))
    bpy.context.view_layer.update()
    imported = set(bpy.data.objects) - initial
    arm, = [o for o in imported if o.type == 'ARMATURE']
    # 复地重天自带一个未赋材质的特效代理，不能当实体服装渲染。
    meshes = sorted([o for o in imported if o.type == 'MESH' and len(o.data.materials)],
                    key=lambda o: o.name)
    mats = make_materials(file.parent, index)
    world = {o: o.matrix_world.copy() for o in [arm] + meshes}
    bounds = [world[o] @ Vector(c) for o in meshes for c in o.bound_box]
    height = max(v.z for v in bounds) - min(v.z for v in bounds)
    units = 100.0 if height < 0.03 else 1.0
    assert 1.4 < units * height < 1.7, '非常规单位，请检查模型'
    adjust = Matrix.Translation((0, 0, -min(v.z for v in bounds) * units)) @ Matrix.Scale(units, 4)
    arm.parent = None
    arm.matrix_world = Matrix.Identity(4)
    arm.data.transform(adjust @ world[arm])
    arm.name = COSTUMES[index] + '_Rig'
    arm.data.name = arm.name
    arm.show_in_front = False
    arm.data.display_type = 'STICK'
    for bone in arm.pose.bones:
        bone.rotation_mode = 'QUATERNION'
        bone.matrix_basis = Matrix.Identity(4)
    for obj in meshes:
        obj.parent = arm
        obj.matrix_parent_inverse = Matrix.Identity(4)
        obj.matrix_basis = Matrix.Identity(4)
        reduce_shapes(obj, index)
        mesh = obj.data
        mesh.transform(adjust @ world[obj], shape_keys=True)
        while len(mesh.uv_layers) > 1:
            mesh.uv_layers.remove(mesh.uv_layers[-1])
        mesh.uv_layers[0].name = 'UVMap'
        for attr in list(mesh.color_attributes):
            mesh.color_attributes.remove(attr)
        set_materials(mesh, mats, index)
    for ob in imported.difference([arm] + meshes):
        bpy.data.objects.remove(ob, do_unlink=True)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    body = max(meshes, key=lambda m: len(m.data.vertices))
    bpy.context.view_layer.objects.active = body
    for ob in meshes:
        ob.select_set(True)
    if len(meshes) > 1:
        # FBX 多物体导入的选中顺序并不稳定。固定几何拼接顺序，使形态键、顶点索引与基准导出一致。
        priority = ('Body', 'Pupil', 'Bang', 'EyeStar', 'Face', 'Face_Eye', 'Brow')
        rank = {name: i for i, name in enumerate(priority)}
        ordered = sorted(meshes, key=lambda ob: (rank.get(ob.name, len(rank)), ob.name))
        with bpy.context.temp_override(selected_objects=ordered, selected_editable_objects=ordered):
            assert bpy.ops.object.join() == {'FINISHED'}
    body.name = COSTUMES[index] + '_Body'
    body.data.name = body.name
    body.data.update()
    lock_slots(body.data, mats, index)
    clean_body(body.data)
    bpy.context.view_layer.update()
    assert len(body.modifiers) == 1 and body.modifiers[0].object == arm
    for o in (body, arm):
        o['outfit'] = COSTUMES[index]
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1
    scene.render.fps = 30
    scene.render.fps_base = 1
    scene.view_settings.view_transform = 'Standard'
    return arm, body

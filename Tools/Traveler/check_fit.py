"""在全新 Blender 后台进程中回读两套 FBX。检查动作、材质槽、闭环和展示时的活动层。"""
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from motion import LENGTHS, FPS


def layers(body):
    """按绑定姿态和权重选面，不改顶点、权重或原网格。"""
    mesh = body.data
    alt = body.name.startswith('NewWorld')
    vertices = np.array([v.co[:] for v in mesh.vertices])
    faces = np.array([p.vertices[:] for p in mesh.polygons])
    mat = np.array([p.material_index for p in mesh.polygons])
    x, y, z = vertices[faces].mean(axis=1).T

    def influence(*prefixes):
        groups = {g.index for g in body.vertex_groups if g.name.startswith(prefixes)}
        weights = np.array([sum(p.weight for p in v.groups if p.group in groups) for v in mesh.vertices])
        return weights[faces].max(axis=1)

    def island(seed):
        # 衣甲与内衬有各自的接缝。用绑定姿态下的特征点定位连通片，可耐受重排顶点。
        dist = np.linalg.norm(vertices - seed, axis=1)
        assert dist.min() < .002, seed
        used = np.zeros(len(vertices), dtype=bool)
        used[dist.argmin()] = True
        while True:
            mark = used[faces].any(axis=1)
            if used[faces[mark]].all():
                return mark
            used[faces[mark]] = True

    if alt:
        locks = (influence('Bone_HairSB') > .5) & (z < 1.29)
        shoulder = (z > 1.06) & (z < 1.31) & (influence('Bone_HairSB') < .1)
        hand = (x < -.30) & (z < .942) & (abs(y) < .13)
        head = z > 1.31
    else:
        locks = (influence('HairS_L_B', 'HairS_R_B') > .5) & (z < 1.34)
        shoulder = (mat == 2) & (z > 1.03) & (z < 1.28)
        hand = (x > .311) & (z < 1.11)
        head = (z > 1.265) & (abs(x) < .21)

    groups = {'左发梢': (locks & (x > 0), shoulder), '右发梢': (locks & (x < 0), shoulder),
              '抚发手': (hand, head)}
    if alt:
        belly = island((-.0106, .0276, .848))
        lining = island((.0388, -.1358, .871))
        placket = island((-.0855, -.1245, 1.145))
        skirt = ((influence('Bone_Skirt') > .005) | placket) & (z > .5) & (z < 1.12)
        # 裙腰内衬和上身在绑定姿态下已缝合。腹部只比较可见前襟，双腿仍检查内外全部裙片。
        groups.update({
            '腹部': (belly & (z > .9) & (y < -.04), skirt & ~belly & ~lining),
            '左腿': (island((.0752, .0207, .7591)), skirt),
            '右腿': (island((-.0752, .0207, .7591)), skirt),
        })

    def compact(selected):
        assert selected.any()
        indices, local = np.unique(faces[selected], return_inverse=True)
        return indices, local.reshape((-1, 3)).tolist()

    return {key: (compact(a), compact(b & ~a)) for key, (a, b) in groups.items()}


def test_fbx(path, detailed=False, steps=1):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = FPS
    status = bpy.ops.wm.fbx_import(filepath=str(path.resolve()), use_anim=True)
    assert status == {'FINISHED'}, path
    body = bpy.data.objects[path.stem + '_Body']
    rig = body.parent
    alt = path.stem == 'NewWorld'
    order = ('Hair', 'Body', 'Pupil', 'Face') if alt else ('Face', 'Hair', 'Body')
    assert [m.name for m in body.data.materials] == [path.stem + '_' + k for k in order]
    assert len(rig.data.bones) == (149 if alt else 194)
    assert len(body.data.polygons) == (41547 if alt else 17419)
    assert max(len(v.groups) for v in body.data.vertices) <= 4
    assert set(bpy.data.actions.keys()) == set(LENGTHS)
    surfaces = layers(body)
    graph = bpy.context.evaluated_depsgraph_get()
    xyz = np.empty((len(body.data.vertices), 3), dtype=np.float32)
    errors = []
    for clip, frames in LENGTHS.items():
        action = bpy.data.actions[clip]
        assert tuple(action.frame_range) == (1., frames + 1.)
        rig.animation_data.action = action
        rig.animation_data.action_slot = next(s for s in action.slots if s.identifier == 'OB' + rig.name)
        hits = {key: [] for key in surfaces}
        gaps = {key: [] for key in surfaces}
        loop = clip in ('Idle', 'Run', 'Glide', 'Showcase')
        # 帧间插值也可能把手指带入头发。需要复查时在命令末尾加 --half。
        for i in range(frames * steps + 1):
            scene.frame_set(1 + i // steps, subframe=(i % steps) / steps)
            body.evaluated_get(graph).data.vertices.foreach_get('co', xyz.reshape(-1))
            assert np.isfinite(xyz).all()
            if i == 0:
                start = xyz.copy()
            for key, ((ia, fa), (ib, fb)) in surfaces.items():
                p, q = xyz[ia].tolist(), xyz[ib].tolist()
                a = BVHTree.FromPolygons(p, fa, all_triangles=True)
                b = BVHTree.FromPolygons(q, fb, all_triangles=True)
                if a.overlap(b):
                    hits[key].append(i / steps + 1)
                elif detailed and clip == 'Showcase':
                    gap = min(min(a.find_nearest(v)[3] for v in q), min(b.find_nearest(v)[3] for v in p))
                    gaps[key].append(round(gap * 1000, 3))
        if loop:
            err = np.linalg.norm(xyz - start, axis=1).max()
            print(clip, '首尾偏差(mm)', round(err * 1000, 4), flush=True)
            assert err < .0005
        print(path.stem, clip, '采样数', frames * steps + 1, '相交数', {k: len(v) for k, v in hits.items()})
        if detailed and clip == 'Showcase':
            print('最短顶点到面距离(mm)', {k: min(v) if v else None for k, v in gaps.items()})
        if any(hits.values()):
            errors.append((path.stem, clip, {k: v[:8] for k, v in hits.items() if v}))
    return errors


if __name__ == '__main__':
    if not bpy.app.background or bpy.data.filepath:
        raise RuntimeError('请从全新的 Blender 后台进程启动检查。')
    args = sys.argv[sys.argv.index('--')+1:]
    failures = []
    for name in ('FirstStar', 'NewWorld'):
        failures.extend(test_fbx(Path(args[0]) / (name + '.fbx'), '--detail' in args,
                                 2 if '--half' in args else 1))
    if failures:
        raise RuntimeError(f'发现相交，示例帧 {failures}')

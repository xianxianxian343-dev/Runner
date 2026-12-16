"""《风起蒙德》跑道工作副本。输入为配套 ExportRoutes.cs 导出的 RTE1 文件。

可用普通 Python + NumPy 执行 --check 预检。建模和复读校验使用 Blender 5.3 独立后台进程。
所有坐标已由导出器换成右手系，X 为右侧，Y 为前进方向，Z 为高度。每单位 1 米。
"""
import argparse
from collections import Counter
from dataclasses import dataclass
import json
import math
from pathlib import Path
import struct
import sys

import numpy as np


DISTRICTS = {"City": "01 · 蒙德城", "Forest": "02 · 低语森林", "Ruins": "03 · 风龙废墟"}
NAMES = ("商业街", "风车广场", "果酒湖大桥", "晨曦酒庄", "城墙",
         "林间拱门", "星落浅滩", "萤火桦林", "风起地",
         "荒风关隘", "千风回廊", "浮空环廊", "风龙高塔")
# 编号对应 Assets/Editor/Wilds/WildShapes.cs 的 Finish。城镇铺装 Street 的编号另查清单调色板。
KINDS = ("石砌", "崖壁", "草地", "树干", "树冠", "木构", "黄铜", "灯光", "织物", "瓦顶", "风晶",
         "碎石路", "木桥", "石板路", "水面", "瀑布", "浮石", "帆叶", "飘带", "风流", "飞燕", "秋千", "星盘")
GROUPS = {"city": "铺装与路肩", "trim": "街区建筑与景观", "wild": "野外"}
SPECIAL = {
    "Windbloom": {2: "草丛", 4: "枝叶", 7: "花朵", 19: "蝴蝶"},
    "Airglow": {7: "辉光", 16: "流萤", 19: "环流"},
    "BoroughShade": {0: "接触阴影"},
}
FPS, LAST = 30, 1560
ATLAS, PATINA, RANGE = "Windbloom.png", "Patina.png", "BlueRange.png"
PIGMENT, UV, WEIGHTS = "Pigment", "UV0.xy", "UV0.zw"
FACE_ID, REVERSE = "UnitySurface", "UnityTwoSided"


def require(valid, message):
    if not valid:
        raise ValueError(message)


def xyz(record):
    return np.array([record[k] for k in "xyz"], dtype=np.float32)


def texture_names(meta):
    """保留 1 版数据兼容性。新目录由导出器明确标记山景，在打包和复读时一起校验。"""
    return (ATLAS, PATINA, RANGE) if meta.get("paintedSky") else (ATLAS, PATINA)


def read_catalog(folder):
    meta = json.loads((folder / "routes.json").read_text(encoding="utf-8"))
    require(meta["version"] == 1, "只支持 ExportRoutes 的第 1 版")
    require([r["index"] for r in meta["routes"]] == list(range(1, 14)), "跑道编号不连续")
    require(0 < meta["verticalFov"] < 170 and .99 < np.linalg.norm(xyz(meta["daylight"])) < 1.01,
            "机位或日照参数不合法")
    for name in texture_names(meta):
        with (folder / name).open("rb") as img:
            require(img.read(8) == b"\x89PNG\r\n\x1a\n", "贴图不是 PNG " + name)
    for route in meta["routes"]:
        i = route["index"]
        require(route["district"] == ("City" if i <= 5 else "Forest" if i <= 9 else "Ruins"), f"区域编号不符 {i}")
        require(route["meters"] == 40 and route["bodies"], f"空路段或长度有误 {i}")
        for j, b in enumerate(route["bodies"]):
            # 只读取清单同级的编号网格，不解释 Unity 的资产路径。
            require(b["file"] == f"s{i:02}_{j:02}.rmesh", "网格文件编号不符")
            require(b["group"] in (("city", "trim") if i <= 5 else ("wild",)), "错误的路段分组")
            require((b["surface"] == "Street") == (b["group"] == "city"), "错误的调色板类型")
    return meta


@dataclass
class Part:
    """一个可单独编辑的物体。顶点仅重新编号，保留 UV 缝、硬边以及 Unity 自定义法线。"""
    key: str
    positions: np.ndarray
    normals: np.ndarray
    colors: np.ndarray
    data: np.ndarray
    faces: np.ndarray
    slots: np.ndarray
    reverse: np.ndarray

    @property
    def kind(self):
        return int(self.slots[0])


def read_mesh(folder, b, palette):
    buffer = (folder / b["file"]).read_bytes()
    marker, n, f = struct.unpack_from("<4sii", buffer)
    require((marker, n, f) == (b"RTE1", b["points"], b["faces"]) and n > 0 and f > 0
            and len(buffer) == 12 + 44*n + 16*f, "网格头或文件长度有误 " + b["file"])

    def view(offset, count, columns, dtype="<f4"):
        return np.frombuffer(buffer, dtype, count*columns, 12+offset).reshape(count, columns)

    pos = view(0, n, 3)
    nrm = view(12*n, n, 3)
    color = view(24*n, n, 4, "u1")
    uv = view(28*n, n, 4)
    records = view(44*n, f, 4, "<i4")
    faces, slots = records[:, :3], records[:, 3]
    require(0 <= faces.min() and faces.max() < n, "越界索引 " + b["file"])
    require(all(np.isfinite(x).all() for x in (pos, nrm, uv)), "非有限顶点属性 " + b["file"])
    require(np.allclose(np.linalg.norm(nrm, axis=1), 1, atol=.001), "顶点法线异常 " + b["file"])
    require(len(np.unique(faces)) == n, "存在孤立顶点 " + b["file"])
    cross = np.cross(pos[faces[:, 1]]-pos[faces[:, 0]], pos[faces[:, 2]]-pos[faces[:, 0]])
    require(np.all(np.linalg.norm(cross, axis=1) > 1e-10), "退化三角形 " + b["file"])

    if b["group"] == "city":
        require(slots.min() >= 0 and slots.max() < len(palette), "调色板越界")
        # 街区的 UV.x 为合批查表坐标。保留原 UV，另把查得的 sRGB 写成可见的顶点色。
        labels = np.empty(n, np.int32)
        labels[faces.ravel()] = np.repeat(slots, 3)
        require(np.all(labels[faces] == slots[:, None]), "跨色板共享顶点，需要改用面角颜色")
        color = palette[labels]
    else:
        require(np.all(color[faces, 3] == slots[:, None]), "三角形内表面编号不一致")
        family = b["surface"]
        allowed = range(len(KINDS)) if family == "Windland" else SPECIAL[family]
        require(set(np.unique(slots)) <= set(allowed), "表面编号未知 " + b["file"])

    # 燕翼、瀑布和飘带的反面在 Unity 中各画一次。Blender 的一个面可双面着色，
    # 若同一组三个顶点再建反面，进入编辑模式会出现重叠面。仅合并严格反绕的同材质面。
    _, first, row, counts = np.unique(np.sort(faces, axis=1), axis=0, return_index=True,
                                      return_inverse=True, return_counts=True)
    row = row.ravel()
    dup = counts[row] == 2
    other = np.flatnonzero(dup & (np.arange(f) != first[row]))
    partner = first[row[other]]
    require(counts.max() <= 2 and np.array_equal(slots[other], slots[partner])
            and np.all((cross[other]*cross[partner]).sum(axis=1) < 0), "非双面结构的重复三角形")
    keep = np.ones(f, dtype=bool)
    aligned = (nrm[faces[partner]].mean(axis=1) * cross[partner]).sum(axis=1) >= 0
    keep[np.where(aligned, other, partner)] = False
    return Part(Path(b["file"]).stem, pos, nrm, color, uv, faces[keep], slots[keep], dup[keep])


def parts(src, b):
    # 铺装沿用 GPU 合批和材质槽。街区建筑与野外地形按画材拆分。
    if b["group"] == "city":
        yield src
        return
    for slot in np.unique(src.slots):
        selected = np.flatnonzero(src.slots == slot)
        if b["surface"] == "Windland" and slot in (16, 17, 20, 21, 22):
            # 燕群以 UV.xyz 识别个体，UV.w 是翼尖权重。不同转轴不能压在同一个物体里。
            key = src.data[src.faces[selected], :3 if slot == 20 else 4]
            require(np.all(key[:, :1] == key), "转轴或相位不一致 " + b["file"])
            values, inv = np.unique(key[:, 0], axis=0, return_inverse=True)
            sets = [selected[inv.ravel() == j] for j in range(len(values))]
        else:
            sets = [selected]
        for j, subset in enumerate(sets):
            indices, faces = np.unique(src.faces[subset], return_inverse=True)
            yield Part(f"{src.key}_{int(slot):02}_{j:03}", src.positions[indices], src.normals[indices],
                       src.colors[indices], src.data[indices], faces.reshape(-1, 3).astype(np.int32),
                       src.slots[subset], src.reverse[subset])


def iterate(folder, meta, stats):
    palette = np.array([[p["pigment"][k] for k in "rgba"] for p in meta["palette"]], np.float32)
    for route in meta["routes"]:
        for b in route["bodies"]:
            src = read_mesh(folder, b, palette)
            stats["source_meshes"] += 1
            stats["source_faces"] += b["faces"]
            stats["source_points"] += b["points"]
            before = stats["points"]
            for item in parts(src, b):
                stats["points"] += len(item.positions)
                stats["faces"] += len(item.faces)
                stats["double_sided"] += int(item.reverse.sum())
                stats["objects"] += 1
                yield route, b, item
            require(stats["points"] - before == b["points"], "按材质拆分时丢失或重复顶点")
    require(stats["faces"] + stats["double_sided"] == stats["source_faces"], "面数统计不符")

def pivot_of(item, b):
    """原件的转轴在数据中有三种写法。移动物体原点时同时反向修正顶点，保留静态轮廓。"""
    if b["rotationSpeed"]:
        return xyz(b["pivot"])
    if b["surface"] == "Windland":
        q, k = item.data[0], item.kind
        center = (item.positions.min(0) + item.positions.max(0)) * .5
        if k == 17:
            return np.array([q[0], center[1], q[1]], np.float32)
        if k == 20:
            return np.array([q[0], q[1], center[2]], np.float32)
        if k == 21:
            return np.array([center[0], q[1], q[0]], np.float32)
        if k == 22:
            return np.array([q[0], q[3], q[1]], np.float32)
        if k == 16:
            return center
    return np.zeros(3, np.float32)


def motion(owner, path, index, values, frames):
    """Blender 5 每个动作由槽与通道包管理。一次写入整条曲线，保持大工程的生成速度。"""
    from bpy_extras import anim_utils
    import bpy
    ad = owner.animation_data_create()
    if not ad.action:
        action = bpy.data.actions.new("风起 · " + owner.name)
        ad.action = action
        ad.action_slot = action.slots.new(id_type=owner.id_type, name=owner.name)
    bag = anim_utils.action_ensure_channelbag_for_slot(ad.action, ad.action_slot)
    curve = bag.fcurves.ensure(path, index=index)
    curve.keyframe_points.add(len(frames))
    xy = np.column_stack((frames, values)).astype(np.float32)
    curve.keyframe_points.foreach_set("co", xy.ravel())
    linear = bpy.types.Keyframe.bl_rna.properties["interpolation"].enum_items["LINEAR"].value
    curve.keyframe_points.foreach_set("interpolation", [linear]*len(frames))
    curve.update()


def times(step):
    # 额外保留结尾的一帧供剪辑使用，镜头在第 1561 帧恰好到达下一圈。
    a = np.arange(0, LAST+1, step)
    return a+1, a/FPS


def animate(ob, part, b, pivot):
    """风动按 Unity 着色器变换到 Blender 右手坐标。刚体使用转轴和位置，柔体使用可编辑形态键。"""
    q = part.data
    a, b0, speed, phase = (float(x) for x in q[0])
    family, k = b["surface"], part.kind
    p = part.positions - pivot
    x, y, z = p.T

    def key(name, delta, weight=None, step=4):
        # 将 sin(相位+时间) 展开为两条正交形态键。整片树叶保留各自的起伏，不逐帧复制网格。
        if not np.any(delta):
            return
        if not ob.data.shape_keys:
            ob.shape_key_add(name="原位", from_mix=False)
            ob.data.shape_keys.name = "风场 · " + ob.name
        pose = ob.shape_key_add(name=name, from_mix=False)
        pose.slider_min = -1
        pose.data.foreach_set("co", (p+delta).astype(np.float32).ravel())
        if weight is None:
            pose.value = 1
        else:
            frames, t = times(step)
            motion(ob.data.shape_keys, pose.path_from_id("value"), 0, weight(t), frames)

    def wave(name, delta, offset, freq, step=4):
        delta = np.broadcast_to(np.asarray(delta), p.shape)
        key(name+" · 同相", delta*np.sin(offset)[:, None], lambda t: np.cos(t*freq), step)
        key(name+" · 正交", delta*np.cos(offset)[:, None], lambda t: np.sin(t*freq), step)

    if b["rotationSpeed"]:
        ob.rotation_mode = "AXIS_ANGLE"
        ob.rotation_axis_angle = (0., *xyz(b["axis"]))
        motion(ob, "rotation_axis_angle", 0, [0, math.radians(b["rotationSpeed"])*LAST/FPS], [1, LAST+1])
    elif family == "Windland" and k == 16:
        frames, t = times(5)
        motion(ob, "location", 0, pivot[0]+speed*np.cos(t*phase*.71+a), frames)
        motion(ob, "location", 2, pivot[2]+b0*np.sin(t*phase+a), frames)
    elif family == "Windland" and k in (17, 21, 22):
        frames, t = times(6)
        # Unity .xy 旋转在 Blender 中变成绕 -Y 旋转；.yz 对应 -X，.xz 对应 +Z。
        if k == 21:
            motion(ob, "rotation_euler", 0, -.115*np.sin(t*1.84+speed), frames)
        else:
            initial = phase if k == 17 else 1.37
            motion(ob, "rotation_euler", 1, [-initial, -initial-speed*LAST/FPS], [1, LAST+1])
            if k == 22:
                motion(ob, "rotation_euler", 2, np.sign(speed)*(.356+.153*np.sin(t*.79)), frames)
    elif family == "Windland" and k == 20:
        frames, t = times(4)
        turn = t*1.18+speed
        motion(ob, "location", 0, pivot[0]+1.72*np.cos(turn), frames)
        motion(ob, "location", 1, pivot[1]+3.36*np.sin(turn), frames)
        motion(ob, "location", 2, pivot[2]+.29*np.sin(2*turn)+.075*np.cos(4*turn), frames)
        yaw = np.unwrap(np.arctan2(1.72*np.sin(turn), 3.36*np.cos(turn)))
        motion(ob, "rotation_euler", 2, yaw, frames)
        weight = q[:, 3, None]
        key("拍翼", weight*(0, 0, .198), lambda t: np.sin(t*23+speed*2.77), 1)
        key("收拢", weight*(-.49, 0, 0)*x[:, None], lambda t: np.abs(np.sin(t*23+speed*2.77)), 1)
    elif family == "Windland" and k == 4:
        wind = (.047+.012*np.clip(z, 0, 9))[:, None]
        wave("树冠", wind*(1, 0, 0), z*.61+y*.66, 1.7)
    elif family == "Windland" and k == 18:
        wind = q[:, 2, None]
        wave("飘带 · 横", wind*(1, 0, 0), q[:, 3]+z*2.6, 2.5)
        wave("飘带 · 纵", wind*(0, 1, 0), q[:, 3]+z*1.7+math.pi/2, 3.1)
    elif family == "Windbloom" and k == 19:
        ph = q[:, 3]
        wave("蝶舞 · 横", (.27, 0, 0), ph, 1.)
        wave("蝶舞 · 纵", (0, .14, 0), ph+math.pi/2, 1.3)
        wave("蝶舞 · 高", (0, 0, .13), ph, 2.7)
        hinge = (.37*q[:, 2]*np.sign(part.normals[:, 0]))[:, None]
        key("蝶翼 · 轴心", hinge*(-1, 0, 0))
        wave("蝶翼 · 收拢", hinge*(1, 0, 0), ph+math.pi/2, 17, 1)
        wave("蝶翼 · 拍翼", q[:, 2, None]*(0, 0, .79), ph, 17, 1)
    elif family == "Windbloom":
        wind, ph = q[:, 2, None], x*.61+y*.77
        key("风向", wind*(.31, 0, 0))
        wave("主风", wind*(1, 0, .18), ph, 1.7)
        wave("阵风", wind*(.33, 0, .0594), ph*2.81, 3.6)
        wave("回风", wind*(0, .49, 0), ph*1.7+math.pi/2, 1.9)
    elif family == "Airglow" and k == 16:
        wave("飞光 · 横", (.22, 0, 0), q[:, 3], 1.2)
        wave("飞光 · 纵", (0, .17, 0), q[:, 3]+math.pi/2, 1.2)
        wave("飞光 · 高", (0, 0, .31), q[:, 3]*.72+math.pi/2, .864)

class Graph:
    """小型着色器绘图助手。统一使用 API 标识符，节点标题与界面语言无关。"""

    def __init__(self, tree):
        self.tree = tree
        self.tree.nodes.clear()

    def link(self, dest, src):
        if hasattr(src, "is_output"):
            self.tree.links.new(src, dest)
        else:
            dest.default_value = src

    def node(self, node_type, *args, label="", **settings):
        node = self.tree.nodes.new(node_type)
        node.label = label
        for prop, value in settings.items():
            setattr(node, prop, value)
        for i, value in enumerate(args):
            self.link(node.inputs[i], value)
        return node

    def math(self, op, a, b=0., clamp=False):
        return self.node("ShaderNodeMath", a, b, operation=op, use_clamp=clamp).outputs[0]

    def vec(self, op, a, b):
        n = self.node("ShaderNodeVectorMath", a, b, operation=op)
        return n.outputs["Value" if op == "DOT_PRODUCT" else "Vector"]

    def mix(self, f, a, b, blend="MIX"):
        n = self.node("ShaderNodeMix", f, data_type="RGBA", blend_type=blend)
        self.link(n.inputs[6], a)
        self.link(n.inputs[7], b)
        return n.outputs[2]

    def ease(self, x, low, high, start=0., end=1.):
        n = self.node("ShaderNodeMapRange", x, low, high, start, end, clamp=True, interpolation_type="SMOOTHSTEP")
        return n.outputs[0]

    def shader(self, kind, *args):
        return self.node("ShaderNode"+kind, *args).outputs[0]

    def layout(self):
        # 节点按逆向数据流分列布置。给贴图和分色器留出高度，方便换色与查找权重。
        sources = {node: [] for node in self.tree.nodes}
        depth = dict.fromkeys(sources, 0)
        for link in self.tree.links:
            sources[link.to_node].append(link.from_node)
        for _ in range(len(sources)):
            changed = False
            for n, parents in sources.items():
                for p in parents:
                    if depth[p] <= depth[n]:
                        depth[p] = depth[n]+1
                        changed = True
            if not changed:
                break
        for d in set(depth.values()):
            nodes = [n for n in sources if depth[n] == d]
            for i, n in enumerate(nodes):
                n.location = (400 - d*325, (len(nodes)-1-2*i)*225)
                n.select = False


def linear_color(rgb):
    rgb = np.array(rgb)
    channels = np.where(rgb <= .04045, rgb/12.92, ((rgb+.055)/1.055)**2.4)
    return tuple(float(x) for x in channels) + (1.,)


def group(name, output, draw):
    import bpy
    tree = bpy.data.node_groups.new(name, "ShaderNodeTree")
    tree.interface.new_socket(name="底色", in_out="INPUT", socket_type="NodeSocketColor")
    tree.interface.new_socket(name="结果", in_out="OUTPUT", socket_type="NodeSocket"+output)
    g = Graph(tree)
    color = g.node("NodeGroupInput").outputs[0]
    g.node("NodeGroupOutput", draw(g, color))
    g.layout()
    return tree


def daylight_group(g, tint, direction):
    """保留真实灯光和投影。用日照夹角控制漫反射增益，蓝紫环境色托住背光面。"""
    normal = g.node("ShaderNodeNewGeometry").outputs["Normal"]
    dot = g.vec("DOT_PRODUCT", normal, direction)
    m = g.math
    bands = m("ADD", g.ease(dot, -.07, .105, 0, .76), g.ease(dot, .47, .55, 0, .24))
    # 主光的能量取 π，漫反射另有一次 N·L。限制补偿倍率以保留掠射角的暗部。
    direct = m("DIVIDE", bands, m("MAXIMUM", dot, .14))
    key = g.vec("MULTIPLY", tint, (.712, .556, .28))
    base = g.vec("MULTIPLY", tint, (.36, .48, .66))
    ambient = g.shader("Emission", g.vec("ADD", base, (.004, .007, .015)))
    diffuse = g.shader("BsdfDiffuse", g.vec("MULTIPLY", key, direct))
    actual = g.shader("AddShader", ambient, diffuse)
    # 远方逐渐淡到天际颜色。与 Unity 一样，67 米以前不加远雾。
    distance = g.node("ShaderNodeCameraData").outputs["View Distance"]
    fade = g.ease(distance, 67, 205)
    haze = g.shader("Emission", (.532, .778, .995, 1.))
    return g.shader("MixShader", fade, actual, haze)


def road_group(g, color):
    """与 WindCity 和 Windland 共用的三车道基准，位置来自世界坐标，换段时金线不断开。"""
    m = g.math
    p = g.node("ShaderNodeNewGeometry").outputs["Position"]
    coords = g.node("ShaderNodeSeparateXYZ", p)
    x, y = m("ABSOLUTE", coords.outputs[0]), coords.outputs[1]
    station = m("ABSOLUTE", m("SUBTRACT", m("MULTIPLY", m("FRACT", m("MULTIPLY", y, .25)), 4), 2))
    edge = m("ABSOLUTE", m("SUBTRACT", x, 2.85))
    stripe = m("ABSOLUTE", m("SUBTRACT", x, 1))
    diamond = m("ABSOLUTE", m("SUBTRACT", m("ADD", m("MULTIPLY", edge, 1.55), station), .3))
    mark = m("LESS_THAN", m("ADD", m("MULTIPLY", stripe, 1.65), station), .108)
    dash = m("MULTIPLY", m("GREATER_THAN", station, .42), m("LESS_THAN", station, 1.79))
    guide = m("ADD", mark, m("MULTIPLY", m("LESS_THAN", stripe, .015), dash))
    line = m("MAXIMUM", m("LESS_THAN", edge, .022), m("LESS_THAN", diamond, .03))
    trim = g.mix(m("MULTIPLY", m("LESS_THAN", edge, .056), .74), color, (.71, .466, .164, 1))
    pattern = m("ADD", m("MULTIPLY", line, .77), m("MULTIPLY", guide, .46))
    visible = g.ease(g.node("ShaderNodeCameraData").outputs["View Distance"], 14, 43, 1, 0)
    return g.mix(m("MULTIPLY", pattern, visible), trim, (1, .913, .623, 1))


def vector_channels(g, layer):
    uv = g.node("ShaderNodeUVMap", uv_map=layer).outputs[0]
    split = g.node("ShaderNodeSeparateXYZ", uv)
    return split.outputs[0], split.outputs[1]


def soft_material(g, color, family, k):
    # 着色器读取双层局部参数。光带用条形衰减，萤火用径向衰减，接触投影保留角矩形混合。
    m = g.math
    u, v = vector_channels(g, UV)
    gain, phase = vector_channels(g, WEIGHTS)
    radius = m("ADD", m("MULTIPLY", u, u), m("MULTIPLY", v, v))
    if family == "BoroughShade":
        side = m("MAXIMUM", m("ABSOLUTE", u), m("ABSOLUTE", v))
        fall = m("ADD", radius, m("MULTIPLY", m("SUBTRACT", side, radius), phase))
        amount = m("MULTIPLY", gain, g.ease(fall, .01, 1, 1, 0))
        tint = g.mix(amount, (1, 1, 1, 1), (.24, .3, .49, 1))
        return g.shader("BsdfTransparent", tint)
    if k == 19:
        width = m("SUBTRACT", 1, m("MULTIPLY", v, v), clamp=True)
        ripple = m("SINE", m("ADD", u, phase))
        strength = m("MULTIPLY", width, g.ease(ripple, -.9, 1, .11, .93))
    else:
        r = m("SUBTRACT", 1, radius, clamp=True)
        strength = m("POWER", r, 3)
        if k == 16:
            cross = m("ABSOLUTE", m("MULTIPLY", u, v))
            spark = m("ADD", g.ease(cross, .0, .01, .71, 0), g.ease(r, .965, 1, .38, 1.95))
            strength = m("MULTIPLY", strength, spark)
    glow = g.shader("Emission", color, m("MULTIPLY", strength, gain))
    return g.shader("AddShader", g.shader("BsdfTransparent"), glow)


class Paint:
    """色板、图集与节点组在全场景各建一次，控制贴图与着色器编译开销。"""

    def __init__(self, folder, meta):
        import bpy
        self.meta, self.cache, self.textures = meta, {}, {}
        for name in texture_names(meta):
            im = bpy.data.images.load(str(folder/name), check_existing=False)
            if name == PATINA:
                im.alpha_mode = "CHANNEL_PACKED"
                im.colorspace_settings.name = "Non-Color"
            else:
                im.alpha_mode = "STRAIGHT"
                im.colorspace_settings.name = "sRGB"
            im.pack()
            require(im.packed_file is not None, "贴图内嵌失败 " + name)
            im.filepath_raw = "//" + name
            self.textures[name] = im
        self.sun = group("晨光 · 色阶和远雾", "Shader",
                         lambda g, tint: daylight_group(g, tint, tuple(xyz(meta["daylight"]))))
        self.road = group("跑道 · 黄铜嵌线", "Color", road_group)

    def get(self, family, k):
        key = family, k
        if key not in self.cache:
            self.cache[key] = self.make(family, k)
        return self.cache[key]

    def make(self, family, k):
        import bpy
        city = family == "Street"
        if city:
            entry = self.meta["palette"][k]
            name = "城 · " + entry["source"].removeprefix("Mat_")
        else:
            name = f"{family} · " + material_label(family, k)
        mat = bpy.data.materials.new(name)
        mat.use_backface_culling = False
        g = Graph(mat.node_tree)
        if city:
            mat.diffuse_color = linear_color([entry["pigment"][c] for c in "rgb"])
            node = g.node("ShaderNodeRGB", label="街区色板")
            node.outputs[0].default_value = mat.diffuse_color
            color = node.outputs[0]
            mat["UnityName"] = entry["source"]
            mat["Finish"] = entry["finish"]
        else:
            color = g.node("ShaderNodeVertexColor", layer_name=PIGMENT, label="顶点设色").outputs["Color"]
            mat["Finish"] = int(k)

        def light(c):
            return g.node("ShaderNodeGroup", c, node_tree=self.sun).outputs[0]

        if family == "Windbloom":
            uv = g.node("ShaderNodeUVMap", uv_map=UV).outputs[0]
            tex = g.node("ShaderNodeTexImage", uv, image=self.textures[ATLAS], extension="EXTEND", label="叶片与花朵")
            color = g.vec("MULTIPLY", color, tex.outputs["Color"])
            painted = g.shader("Emission", color) if k in (7, 19) else light(color)
            # Unity 以 clip(alpha - .46) 剪裁。透明像素不遮挡镜头，也不投下方形阴影。
            cut = g.math("LESS_THAN", tex.outputs["Alpha"], .46)
            output = g.shader("MixShader", cut, painted, g.shader("BsdfTransparent"))
            mat.surface_render_method = "DITHERED"
        elif family in ("Airglow", "BoroughShade"):
            output = soft_material(g, color, family, k)
            mat.surface_render_method = "DITHERED"
        else:
            if family == "Windland" and k in (0, 1, 2, 3, 4, 5, 11, 12, 13, 14, 15, 16):
                color = self.patina(g, color, k)
            if self.meta.get("paintedSky"):
                if city and entry["finish"] in (1, 11):
                    color = self.stone(g, color, surface="road")
                elif family == "Windland" and k in (0, 9):
                    color = self.stone(g, color, surface="tiles" if k == 9 else "wall")
            if (city and entry["finish"] == 1) or (not city and k in (11, 12, 13)):
                color = g.node("ShaderNodeGroup", color, node_tree=self.road).outputs[0]
            bright = (city and entry["finish"] in (5, 7, 9)) or (not city and k in (7, 10, 14, 15))
            output = g.shader("Emission", color, 1.24 if k == 10 and not city else 1.) if bright else light(color)
        g.node("ShaderNodeOutputMaterial", output)
        g.layout()
        return mat

    def stone(self, g, color, surface):
        """重建街面、屋瓦及砌体，保留外景的原有材质。使用世界投影，无需另做一套展开。"""
        m = g.math
        geo = g.node("ShaderNodeNewGeometry")
        p = geo.outputs["Position"]
        x, y, z = g.node("ShaderNodeSeparateXYZ", p).outputs
        mask = 1.
        if surface == "road":
            coord, w, h = p, 1.33, .781
            # 新城色带位于路沿与金线之间，不覆盖三条引导线。
            dist = m("ABSOLUTE", x)
            edge = m("MULTIPLY", g.ease(dist, 3.028, 3.057), g.ease(dist, 3.508, 3.55, 1., 0.))
            color = g.mix(m("MULTIPLY", .446, edge), color, (.247, .592, .634, 1), "MULTIPLY")
            trim = m("ABSOLUTE", m("SUBTRACT", m("ABSOLUTE", m("SUBTRACT", dist, 3.283)), .221))
            color = g.mix(g.ease(trim, .017, .035, .61, 0.), color, (.938, .712, .376, 1))
        else:
            zz = g.node("ShaderNodeSeparateXYZ", geo.outputs["Normal"]).outputs[2]
            flat = m("GREATER_THAN", m("ABSOLUTE", zz), .63)
            wall = g.node("ShaderNodeCombineXYZ", m("ADD", x, y), z).outputs[0]
            coord = g.mix(flat, wall, p)
            aux = g.node("ShaderNodeUVMap", uv_map=WEIGHTS).outputs[0]
            mask = m("LESS_THAN", g.node("ShaderNodeSeparateXYZ", aux).outputs[1], -.5)
            w, h = (.355, .278) if surface == "tiles" else (.76, .40)
        bricks = g.node("ShaderNodeTexBrick", coord, label="错缝石板" if surface == "road" else "明暗砖线")
        for key, value in (("Scale", 1.), ("Mortar Size", .017 if surface == "road" else .008),
                           ("Mortar Smooth", .761), ("Brick Width", w), ("Row Height", h)):
            bricks.inputs[key].default_value = value
        g.link(bricks.inputs["Color1"], g.vec("MULTIPLY", color, (1.10,) * 3))
        g.link(bricks.inputs["Color2"], g.vec("MULTIPLY", color, (.897,) * 3))
        g.link(bricks.inputs["Mortar"], g.vec("MULTIPLY", color, (.688, .716, .759)))
        fade = g.ease(g.node("ShaderNodeCameraData").outputs["View Distance"], 13., 36., 1., 0.)
        return g.mix(m("MULTIPLY", mask, fade), color, bricks.outputs["Color"])

    def patina(self, g, color, k):
        # 按世界坐标压入淡笔触。保留原贴图四个独立通道的数值，不做 sRGB 变换。
        p = g.node("ShaderNodeNewGeometry").outputs["Position"]
        scales = {2: (.146, .146, .146), 3: (.27, .27, .026), 5: (.27, .27, .026),
                  14: (.108, .29, .108), 15: (.23, .23, .06)}
        coord = g.vec("MULTIPLY", p, scales.get(k, (.071,)*3))
        tex = g.node("ShaderNodeTexImage", coord, image=self.textures[PATINA], extension="REPEAT",
                     projection="BOX", label="地貌笔触")
        fleck = g.node("ShaderNodeSeparateXYZ", tex.outputs["Color"]).outputs[0]
        wash = g.ease(fleck, .22, .78, .80, 1.16)
        tint = g.vec("MULTIPLY", color, wash)
        if k in (2, 14, 15):
            aux = g.node("ShaderNodeUVMap", uv_map=WEIGHTS).outputs[0]
            weight = g.node("ShaderNodeSeparateXYZ", aux).outputs[0]
            if k == 2:
                return g.mix(weight, tint, (.11, .24, .53, 1), "MULTIPLY")
            foam = g.math("ADD", g.ease(fleck, .55, .71, 0, .62), weight, clamp=True)
            return g.mix(foam, tint, (.88, .99, 1, 1))
        if k == 12:
            y = g.node("ShaderNodeSeparateXYZ", p).outputs[1]
            plank = g.math("FRACT", g.math("MULTIPLY", y, 3))
            seam = g.ease(plank, .01, .066, .55, 1.)
            return g.vec("MULTIPLY", tint, seam)
        return tint


def material_label(family, k):
    return KINDS[k] if family == "Windland" else SPECIAL[family][k]

def attribute(mesh, name, kind, domain, data, dtype):
    layer = mesh.attributes.new(name, kind, domain)
    layer.data.foreach_set("value", np.ascontiguousarray(data, dtype=dtype).ravel())


def pigment(item):
    # 同一色盘查表结果保留到 8 位 sRGB。A 为表面类型，不接透明度输入。
    divisor = 255. if item.colors.dtype == np.uint8 else 1.
    return item.colors.astype(np.float32)/divisor


def geometry(name, item, b, paint, pivot):
    import bpy
    mesh = bpy.data.meshes.new(name)
    positions = item.positions - pivot
    vi = np.ascontiguousarray(item.faces, dtype=np.int32).ravel()
    mesh.vertices.add(len(positions))
    mesh.vertices.foreach_set("co", positions.ravel())
    mesh.loops.add(len(vi))
    mesh.loops.foreach_set("vertex_index", vi)
    mesh.polygons.add(len(item.faces))
    mesh.polygons.foreach_set("loop_start", np.arange(0, len(vi), 3, dtype=np.int32))
    mesh.update(calc_edges=True)
    require(not mesh.validate(), "Blender 对原始拓扑进行了额外修正 " + name)
    mesh.polygons.foreach_set("use_smooth", np.ones(len(item.faces), dtype=bool))

    # 不合并几何位置相同的顶点，保留不同材质边界与软硬法线。
    mesh.normals_split_custom_set_from_vertices(item.normals.tolist())
    color = mesh.color_attributes.new(name=PIGMENT, type="BYTE_COLOR", domain="POINT")
    color.data.foreach_set("color_srgb", pigment(item).ravel())
    layers = [(UV, 0)] if b["group"] == "city" else [(UV, 0), (WEIGHTS, 2)]
    for label, start in layers:
        uv = mesh.uv_layers.new(name=label, do_init=False)
        uv.uv.foreach_set("vector", item.data[vi, start:start+2].ravel())
    mesh.uv_layers.active_index = 0
    mesh.uv_layers[0].active_render = True
    attribute(mesh, FACE_ID, "INT", "FACE", item.slots, np.int32)
    if np.any(item.reverse):
        attribute(mesh, REVERSE, "BOOLEAN", "FACE", item.reverse, np.bool_)
    if b["group"] != "city":
        # 点域保留原始 Z/W，便于用几何节点直接取风动、接触阴影、星盘角速度等。
        attribute(mesh, "WindZ", "FLOAT", "POINT", item.data[:, 2], np.float32)
        attribute(mesh, "WindW", "FLOAT", "POINT", item.data[:, 3], np.float32)

    slots, assignment = np.unique(item.slots, return_inverse=True)
    for slot in slots:
        mesh.materials.append(paint.get(b["surface"], int(slot)))
    mesh.polygons.foreach_set("material_index", assignment.ravel().astype(np.int32))
    mesh.update()
    return mesh


def collection(parent, name, color="NONE"):
    import bpy
    layer = bpy.data.collections.new(name)
    layer.color_tag = color
    parent.children.link(layer)
    return layer


def add_object(layer, name, data=None, parent=None):
    import bpy
    ob = bpy.data.objects.new(name, data)
    layer.objects.link(ob)
    if parent is not None:
        ob.parent = parent
    if data is None:
        ob.empty_display_size = .24
    return ob


def layout_routes(scene, meta):
    layers, parents = {}, {}
    bases = {key: collection(scene.collection, label, tag)
             for (key, label), tag in zip(DISTRICTS.items(), ("COLOR_02", "COLOR_04", "COLOR_05"))}
    for route in meta["routes"]:
        idx = route["index"]
        label = f"{idx:02} · " + NAMES[idx-1]
        start = (idx-1)*40
        section = collection(bases[route["district"]], f"{label} · {start}–{start+40} 米")
        base = add_object(section, "起点 · "+label)
        base.location = (0, start, 0)
        base["RouteIndex"] = idx
        base["UnityPrefab"] = route["source"]
        base["LengthMeters"] = 40
        parents[idx] = base
        for family in dict.fromkeys(b["group"] for b in route["bodies"]):
            layers[idx, family] = collection(section, f"{idx:02} · "+GROUPS[family])
        scene.timeline_markers.new(label, frame=(idx-1)*120+1)
    if any(b["group"] == "city" for b in meta["routes"][0]["bodies"]):
        # 尾段从相机看出去仍能看见下一轮城镇，使用集合实例，编辑原街道会同步反映。
        extension = collection(scene.collection, "04 · 下一圈远景")
        echo = add_object(extension, "远景 · 城镇引用")
        echo.instance_type = "COLLECTION"
        echo.instance_collection = bases["City"]
        echo.location.y = 520.
        echo.hide_select = True
    return layers, parents


def stage(scene, meta, textures):
    import bpy
    from mathutils import Vector
    scene.name = "风起蒙德 · 环城巡览"
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.
    scene.view_settings.view_transform = "Standard"
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
    scene.render.resolution_percentage = 100
    scene.render.fps = FPS
    scene.frame_start, scene.frame_end = 1, LAST
    rig = collection(scene.collection, "05 · 光照和镜头", "COLOR_03")
    sun = add_object(rig, "午前 · 阳光", bpy.data.lights.new("日光", "SUN"))
    sun.location = (6, 5, 15)
    sun.rotation_euler = (-Vector(xyz(meta["daylight"]))).to_track_quat("-Z", "Y").to_euler()
    sun.data.energy = math.pi
    sun.data.angle = math.radians(2.)
    scene.world = bpy.data.worlds.new("薄云天光")
    scene.world.color = (.35, .63, .92)
    g = Graph(scene.world.node_tree)
    coords = g.node("ShaderNodeTexCoord").outputs["Normal"]
    height = g.math("ABSOLUTE", g.node("ShaderNodeSeparateXYZ", coords).outputs[2])
    sky = g.mix(g.ease(height, .015, .52), (.532, .778, .995, 1), (.049, .27, .89, 1))
    if RANGE in textures:
        # 镜头以 +Y 为前方，水平按 180 度展开，与 CiderLake.Ridge 使用同一画布。
        m = g.math
        ray = g.node("ShaderNodeTexCoord").outputs["Generated"]
        x, y, z = g.node("ShaderNodeSeparateXYZ", ray).outputs
        u = m("ADD", .5, m("MULTIPLY", m("ARCTAN2", x, m("MAXIMUM", .001, y)), 1. / math.pi))
        v = m("ADD", .1171875, m("MULTIPLY", 2.34375, z))
        uv = g.node("ShaderNodeCombineXYZ", u, v).outputs[0]
        art = g.node("ShaderNodeTexImage", uv, image=textures[RANGE], extension="EXTEND", label="自绘云海与远山")
        upper = g.mix(g.ease(z, .308, .374), art.outputs["Color"], (.021, .213, .645, 1.))
        sky = g.mix(g.ease(z, -.064, -.031), (.037, .462, .638, 1.), upper)
    camera = g.node("ShaderNodeLightPath").outputs["Is Camera Ray"]
    strength = g.math("MAXIMUM", camera, .012)
    g.node("ShaderNodeOutputWorld", g.shader("Background", sky, strength))
    g.layout()

    cam = add_object(rig, "日光下的旅程", bpy.data.cameras.new("前进镜头"))
    scene.camera = cam
    cam.data.sensor_fit = "VERTICAL"
    cam.data.lens = .5*cam.data.sensor_height / math.tan(math.radians(meta["verticalFov"])*.5)
    cam.data.clip_start, cam.data.clip_end = .05, 225.
    cam.data.passepartout_alpha = .93
    cam.location = (0, -2.2, 2.76)
    cam.rotation_euler = (math.radians(76.5), 0, 0)
    motion(cam, "location", 1, [-2.2, 517.8], [1, LAST+1])
    scene.frame_set(1 if any(b["group"] == "city" for b in meta["routes"][0]["bodies"]) else 601)
    bpy.context.view_layer.update()

    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type != "VIEW_3D":
                continue
            space = area.spaces.active
            space.camera = cam
            space.clip_end = 1200
            space.overlay.show_overlays = False
            space.region_3d.view_perspective = "CAMERA"
            space.region_3d.view_camera_zoom = 4.
            space.shading.color_type = "VERTEX"
            space.shading.show_object_outline = False
            space.shading.type = "MATERIAL"
            space.shading.use_scene_lights = True
            space.shading.use_scene_world = True


def object_name(route, b, part):
    if b["group"] == "city":
        return f'{route["index"]:02} · {b["node"]}'
    k = part.kind
    label = material_label(b["surface"], k)
    if k == 16 and b["group"] == "trim" and b["surface"] == "Windland":
        label = "水花"
    return f'{route["index"]:02} · {label} · {part.key}'


def build(folder, meta, dest):
    import bpy
    require(bpy.app.background and not bpy.data.filepath and "--factory-startup" in sys.argv
            and "--command" not in sys.argv, "请从新的独立后台进程运行，勿在交互会话中清空文件")
    require(dest.suffix.lower() == ".blend" and not dest.exists() and folder not in dest.parents,
            "请提供输入目录以外的新 .blend 路径")
    require(not any(x.lower() in {"assets", "library", "packages", "projectsettings"} for x in dest.parts),
            "请把可编辑副本放在 Unity 资源和缓存目录以外")
    require(bpy.ops.wm.read_factory_settings(use_empty=True) == {"FINISHED"}, "启动空场景失败")
    scene = bpy.context.scene
    layers, parents = layout_routes(scene, meta)
    paint = Paint(folder, meta)
    stats = Counter()
    for route, b, part in iterate(folder, meta, stats):
        idx = route["index"]
        key = idx, b["group"]
        parent = parents[idx]
        name = object_name(route, b, part)
        pivot = pivot_of(part, b)
        mesh = geometry(name, part, b, paint, pivot)
        target = layers[key]
        if b["surface"] == "Windland" and part.kind in (16, 20, 22):
            # 细小浮石、喷泉水花或飞燕单独成组，默认不占满建筑与地貌的选择列表。
            slot = idx, b["group"], part.kind
            if slot not in layers:
                layers[slot] = collection(target, name.split(" · s")[0]+"群")
            target = layers[slot]
        ob = add_object(target, name, mesh, parent)
        ob.location = pivot
        ob["PartID"], ob["Source"], ob["UnityShader"] = part.key, b["source"], b["surface"]
        if b["surface"] in ("Airglow", "BoroughShade"):
            ob.visible_shadow = False
        animate(ob, part, b, pivot)
    stage(scene, meta, paint.textures)
    bpy.data.texts.new("00 · 阅读与编辑").write(HELP)
    scene["UnityScene"] = meta["scene"]
    scene["UnityVersion"] = meta["unity"]
    scene["RoutesFormat"] = meta["version"]
    scene["RouteMaterials"] = len(paint.cache)
    dest.parent.mkdir(exist_ok=True, parents=True)
    require(not dest.exists(), "输出路径已被占用")
    result = bpy.ops.wm.save_as_mainfile(filepath=str(dest), compress=True, copy=True, relative_remap=False)
    require(result == {"FINISHED"} and dest.stat().st_size > 0, "未能写出场景")
    stats.update(materials=len(paint.cache), bytes=dest.stat().st_size)
    return stats

HELP = """风起蒙德 · 跑道总览

按空格沿正 Y 方向穿行。每段长 40 米，用时间轴标记跳到不同地区。
第 1 帧从蒙德城出发，第 601 帧进入低语森林，第 1081 帧抵达风龙废墟。
按小键盘 0 离开镜头。
可通过视图右上角「显示叠加层」查看选中轮廓与参考网格。

每段有独立的起点空物体和集合。前五段可分别隐藏铺装或街区建筑与景观。
水花、飞燕、星盘和浮石可展开子集合。帆叶与摆动部件保留自身转轴。
动画可在曲线编辑器调整。花草、飘带和蝶翼的动画还使用物体数据中的形态键。
第 04 个顶层集合为下一圈的远景实例，修改城镇时会联动。

使用材质预览或渲染观察植被。实体视图只显示设色，叶片会呈方形面片。
Pigment 的 RGB 保存设色，野外 A 通道用于分类，请勿作为透明度输入。
UV0.xy 存放图集坐标或着色器参数，UV0.zw 存放风动、相位等参数。
WindZ 和 WindW 保留原始点数据。UnitySurface 是原始面分类或城镇色板序号。
UnityTwoSided 标识有反绕副本的三角面，工作副本以单面几何双面显示。

工程只含静态路段与景观动画。运行时触发器、碰撞、星币、障碍、玩家和天气等由游戏处理。
本文件不会自动同步到 Unity。源工程仍以预制体、程序化地貌和原着色器为准。
"""


def verify(folder, meta):
    """重开已写出的 .blend 后按标识逐件回读，检查颜色、UV、分类、时间轴和贴图是否可用。"""
    import bpy
    scene = bpy.context.scene
    require(bpy.app.background and bpy.data.filepath and scene.get("RoutesFormat") == 1, "请先加载脚本生成的工程")
    require(scene.camera and scene.frame_end == LAST and len(scene.timeline_markers) == 13, "缺少镜头或标记")
    for name in texture_names(meta):
        img = bpy.data.images.get(name)
        require(img and img.packed_file and img.packed_file.size == (folder/name).stat().st_size, "内嵌贴图异常 "+name)
    meshes = {ob.get("PartID"): ob for ob in scene.objects if ob.type == "MESH"}
    stats = Counter()

    def check_data(items, attr, target, dtype=np.float32, tol=0.):
        values = np.empty(target.size, dtype=dtype)
        items.foreach_get(attr, values)
        expected = target.ravel()
        if tol:
            return np.allclose(values, expected, rtol=0, atol=tol)
        return np.array_equal(values, expected)

    for route, b, item in iterate(folder, meta, stats):
        obj = meshes.pop(item.key)
        mesh = obj.data
        require(obj.parent["RouteIndex"] == route["index"] and obj.parent.location.y == (route["index"]-1)*40,
                "位置或路段编号异常 " + item.key)
        require(mesh.has_custom_normals and check_data(mesh.vertices, "co", item.positions-pivot_of(item, b),
                                                      tol=2e-6), "几何或法线丢失 "+item.key)
        require(check_data(mesh.loops, "vertex_index", item.faces, np.int32), "绕序异常 "+item.key)
        require(check_data(mesh.attributes[FACE_ID].data, "value", item.slots, np.int32), "面编号错误 "+item.key)
        require(check_data(mesh.color_attributes[PIGMENT].data, "color_srgb", pigment(item), tol=.5/255+1e-5),
                "着色数据不一致 "+item.key)
        if np.any(item.reverse):
            require(check_data(mesh.attributes[REVERSE].data, "value", item.reverse, np.bool_), "双面标记异常")
        for layer, start in ((UV, 0), (WEIGHTS, 2)):
            if start and b["group"] == "city":
                continue
            require(check_data(mesh.uv_layers[layer].uv, "vector", item.data[item.faces, start:start+2]),
                    layer+" 异常 "+item.key)
        if b["group"] != "city":
            for col, key in ((2, "WindZ"), (3, "WindW")):
                require(check_data(mesh.attributes[key].data, "value", item.data[:, col]), "运动参数异常 "+item.key)
        if obj.animation_data and obj.animation_data.action:
            stats["animated_objects"] += 1
        if mesh.shape_keys:
            stats["shape_keys"] += len(mesh.shape_keys.key_blocks)-1
    require(not meshes and stats["animated_objects"] and stats["shape_keys"], "有额外物体或缺少运动")
    stats["materials"] = len(bpy.data.materials)
    return stats


def main():
    parser = argparse.ArgumentParser(description="校验或还原《风起蒙德》跑道")
    parser.add_argument("--input", required=True, type=Path, help="含 routes.json 的文件夹")
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--output", type=Path, help="输出到新的 .blend 文件")
    mode.add_argument("--check", action="store_true", help="只预检输入，常规 Python 也可运行")
    mode.add_argument("--verify", action="store_true", help="对照清单校验当前打开的工作副本")
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else sys.argv[1:])
    folder = args.input.resolve()
    meta = read_catalog(folder)
    result = {"ok": True, "unity": meta["unity"], "routes": len(meta["routes"])}
    if args.check:
        stats = Counter()
        for _ in iterate(folder, meta, stats):
            pass
    else:
        import bpy
        result.update(blender=bpy.app.version_string, revision=bpy.app.build_hash.decode("ascii"))
        if args.verify:
            stats = verify(folder, meta)
        else:
            output = args.output.resolve()
            stats = build(folder, meta, output)
            result["output"] = str(output)
    print("@@JSON@@"+json.dumps({**result, **stats}, ensure_ascii=False))


if __name__ == "__main__":
    main()

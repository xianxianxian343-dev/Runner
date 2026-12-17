"""主页演出。以头部和肩关节为锚点求解两条手臂，保留两套原始 FBX 的骨长与旋转轴。

在绑定空间定义目标掌心、指尖和肘部朝向；先解出腕点，最后逐关节控制指形。
所有单位均为米，角度用度数，抬手与衣带各有自己的节奏。
"""
from math import pi, sin, cos, radians, sqrt
from mathutils import Vector, Matrix, Quaternion
from motion import rx, ry, rz, curve

V = Vector
UP = V((0, 0, 1))
FRONT = V((0, -1, 0))


def frame(axis, normal):
    """以长轴为第一列，第三列尽量朝向掌心。重新正交化，防止把缩放写进四元数。"""
    x = axis.normalized()
    y = normal.cross(x).normalized()
    return Matrix((x, y, x.cross(y))).transposed().to_quaternion()


def position(rig, key):
    """在未写入关键帧前重建关节位置。中间的辅助骨骼继承父级旋转。"""
    current = rig.bones[rig.names[key]]
    chain = [current]
    while current.parent:
        current = current.parent
        chain.append(current)
    point = current.head_local + rig.offset
    delta = Quaternion()
    for parent, child in zip(reversed(chain[1:]), reversed(chain[:-1])):
        delta = rig.desired.get(parent.name, delta)
        point += delta @ (child.head_local - parent.head_local)
    return point


def digit(rig, side, finger, joint):
    if rig.alt:
        return 'Bip001 %s Finger%d%s' % (side[0], finger, joint or '')
    return side + ('Thumb', 'Index', 'Middle', 'Ring', 'Little')[finger] + (
        'Proximal', 'Intermediate', 'Distal')[joint]


def hand_frame(rig, side, sign, direction, palm):
    wrist = rig.head[side+'Hand']
    knuckles = [rig.bones[digit(rig, side, f, 0)].head_local for f in range(5)]
    forward = knuckles[2] - wrist
    inside = sign * forward.cross(knuckles[1] - knuckles[4])
    hand = frame(direction, palm)
    return hand @ frame(forward, inside).inverted(), hand


def spread_fingers(rig, side, sign, pose, hand, style, flex):
    """掌骨在各模型预先张开的程度不同。以腕点和近节为基准布置弧度。"""
    if style == 'summon':
        spread, folds = (20, 7, -10, -28), (54, 30, 50, 66)
    elif style == 'invite':
        # 掌心正对镜头，指尖依次扣向掌内，在邀请与撤手之间保留手指轮廓。
        spread, folds = (13, 3, -7, -17), (38, 54, 72, 83)
    else:
        spread, folds = (9, 1, -7, -16), (16, 19, 26, 40)
    direction, inward = hand @ V((1, 0, 0)), hand @ UP
    for f in range(1, 5):
        # 第三节的屈曲小于第二节，避免产生直角的指尖或握拳般的剪影。
        bend = (folds[f-1] + flex * (4 + f)) * .01
        if style == 'invite':
            bend += .052 * sin(1.15 * flex + f * .61)
        splay = radians((spread[f-1] - flex*(f-2)) * sign)
        across = Quaternion(inward, splay) @ direction
        axis = across.cross(inward).normalized()
        for j, amount in enumerate((27., 83., 121.)):
            name = digit(rig, side, f, j)
            b = rig.bones[name]
            if j < 2:
                rest = rig.bones[digit(rig, side, f, j+1)].head_local - b.head_local
            else:
                rest = b.head_local - b.parent.head_local
            target = Quaternion(axis, radians(bend*amount)) @ across
            rig.bone(name, (pose @ rest).rotation_difference(target) @ pose)

    # 拇指从掌边展开，指间关节略向掌内扣。遮额时让拇指顺着发丝收回。
    for j in range(3):
        name = digit(rig, side, 0, j)
        a = radians((-5 if style == 'fringe' else 25 if style == 'summon' else 11) - 4*j - 3*flex)
        joint = Quaternion(inward, sign*a) @ Quaternion(direction, sign*radians(8 + 4*j + flex*2)) @ pose
        if style == 'fringe':
            # 大拇指顺着不同的额发轮廓向外收。头部局部轴随视线转动，指节与发丝留有描边间隙。
            sweep = rx(23) if rig.alt else rz(-28) @ ry(30)
            joint = rig.head_q @ sweep @ rig.head_q.inverted() @ joint
        rig.bone(name, joint)


def reach(rig, s, goal, pole, fingers, inside, style, flex, lift, protract):
    """双骨 IK。先旋转锁骨，再由肘部极向量选择弯折平面，避免手越过肩时翻肘。"""
    side = 'Left' if s > 0 else 'Right'
    clavicle = rz(-s*protract) @ ry(-s*lift) @ rig.torso
    rig.bone(side+'Shoulder', clavicle)
    shoulder = position(rig, side+'UpperArm')
    a, b = (rig.head[side+j] - rig.head[side+i] for i, j in
            (('UpperArm', 'LowerArm'), ('LowerArm', 'Hand')))
    path = goal-shoulder
    d = min(a.length + b.length - .001, max(abs(a.length-b.length)+.005, path.length))
    u = path.normalized()
    mid = (d*d + a.length_squared - b.length_squared)/(2*d)
    v = (pole - u*u.dot(pole)).normalized()
    upper = mid*u + sqrt(max(.000001, a.length_squared-mid*mid))*v
    lower = u*d - upper
    # 手臂的扭转由上臂与前臂分担。骨架绑定姿态下，肘窝朝前，手心朝下。
    align = a.rotation_difference(upper)
    twist = frame(upper, lower) @ frame(a, FRONT).inverted()
    arm = align.slerp(twist, .75)
    wrist, hand = hand_frame(rig, side, s, V(fingers), V(inside))
    hinge = (arm @ b).rotation_difference(lower) @ arm
    from_wrist = (wrist @ b).rotation_difference(lower) @ wrist
    forearm = hinge.slerp(from_wrist, .82)
    rig.bone(side+'UpperArm', arm)
    rig.bone(side+'LowerArm', forearm)
    rig.bone(side+'Hand', wrist)
    if rig.alt:
        rig.bone('Bone_ShoulderA01_'+side[0], clavicle.slerp(arm, .48))
        for i, ratio in enumerate((.16, .55), 1):
            rig.bone('+UpperArmTwist %s A0%d' % (side[0],i), align.slerp(arm, ratio))
        rig.bone('Bone_ForearmTwistA01_'+side[0], hinge.slerp(from_wrist, .53))
    spread_fingers(rig, side, s, wrist, hand, style, flex)


def present(rig, t):
    # 同一段 6.4 秒循环中，肩先动，指尖和视线稍晚跟上，衣带在第二次呼吸时迎风扬起。
    angle = 2*pi*t
    breath = sin(2*angle-.25)
    push, look = curve(t, [
        (0, .90, 0), (.13, 1, 2), (.34, .69, -3), (.54, .13, -7),
        (.65, .03, -5), (.77, .40, 3), (.88, .82, 1.4), (1, .90, 0)], True)
    flex = 1.18*cos(angle+2.87) + .65*sin(3*angle-.35)
    if rig.alt:
        # 复地重天：向后压重心，迎风仰首，右手掠过额发，左手向外邀请。
        rig.body_pose((.034, .008, -.022+.003*breath), -6-4*push,
                      -13, -37-6*push, 8.2+1.4*breath, -33+look, -3-5*push+1.4*breath)
        rig.plant(1, -.162, .088, 0, 7, cross=6)
        rig.plant(-1, .078, .088, 0, 5, cross=-5)
        head = position(rig, 'Head')
        reach(rig, -1, head+rig.head_q @ V((-.102+.043*push, -.170, .112+.012*push)),
              V((-1, -.28, -.22)), rig.head_q @ V((1, .185, .35)), rig.head_q @ V((-.05, 1, -.45)), 'fringe', flex, 29, 26)
        reach(rig, 1, V((.274+.016*push, -.313-.06*push, 1.097+.034*push+.010*breath)),
              V((.37, .08, -.34)), (.35, -.58, -.98+.14*push),
              (-.68, -1, .76), 'invite', flex, -5, 10+4*push)
    else:
        # 初生之星：转肩前探，手指呈扇形向画面伸展，另一只手拢住耳侧的花饰。
        rig.body_pose((-.014, -.01, -.033+.003*breath), 12+6*push+breath,
                      17, 34+6*push, -15+breath, 22+look, 6+4*push+1.5*breath)
        rig.plant(1, .125, .081, 0, 7, cross=-5)
        rig.plant(-1, -.205, .081, 0, 7, cross=5)
        head = position(rig, 'Head')
        reach(rig, 1, head+rig.head_q @ V((.111-.004*push, -.134+.022*push, .066+.035*push)),
              V((.95, -.40, -.26)), rig.head_q @ V((-.67, -.01, 1)),
              rig.head_q @ V((-1, .98, -.33)), 'fringe', flex, 21, 18)
        reach(rig, -1, V((-.220+.058*push, -.429-.099*push, 1.069+.038*push+.009*breath)),
              V((-.96, .45, -.60)), (.63, -1, .52+.13*push),
              (.83, -.23, 1), 'summon', flex, 6, 13+5*push)

    rig.fabric(angle, .65+.17*breath, (-1 if rig.alt else 1) * (1.08+.25*sin(angle)))
    # 连接至肩侧的发束比后发更短，受前伸、抬臂和歪头的影响也不对称。
    # 让摆动由上向下依次滞后，头部转动时按各侧姿态预留肩甲和围巾的空间。
    mid, tip, tail = (sin(2*angle-d) for d in (.7, 1.25, 1.8))
    if rig.alt:
        rig.side_hair(1, (-5+breath, -9+3*mid, -6+4*tip), (2, 4, 6))
        rig.side_hair(-1, (-7+breath, -22+2*mid, -13+5*tip), (.3, -7, -8))
        # 前脚上方抬高裙甲，另一侧随腿回落，保持前襟中缝的覆盖。
        rig.front_skirt(1, (-7.7, -19+breath, -22+2*breath), (-5.4, -14+breath, -14+breath))
        rig.front_skirt(-1, (-7.7, -12+breath, -14+2*breath), (-5.4, -10+breath, -9+breath))
        # 垂在额前的细发随发梢摆动，上端仍留在指腹下。
        rig.bone('Bone_HairFA02_L', rig.head_q @ ry(2.4*sin(3*angle-.4)) @ rx(-2+1.4*breath))
        rig.bone('Bone_HairFB01_L', rig.head_q @ ry(1.8*sin(3*angle-.7)))
    else:
        rig.side_hair(1, (-4+breath, -9+2*mid, -9+3*tip, -8+5*tail), (1.2, 4, 7, 7))
        rig.side_hair(-1, (-11+breath, -26+1.7*mid, -24+3*tip, -16+5*tail), (2, 1, 3, 4))
        # 花饰的两段飘带长度不同，波峰依次传到尾端。
        for k, length in ((1,5), (2,4)):
            for j in range(length):
                u = (j+1)/length
                swing = 9*u*sin(3*angle - 1.9*u + .7*k)
                rig.bone(f'Headpiece_{k}_{j}_1', rig.head_q @ ry(swing) @ rz(6*u*breath))
    # 第二副骨架有独立的眼球父级。第一副的瞳片直接蒙在 Eye 上，
    # 保持绑定朝向，避免 FBX 重采样在欧拉角奇点处将瞳片翻转到眼白后面。
    if rig.alt:
        glance = 2.5*sin(angle-.6) + .7*sin(4*angle)
        for side in ('L', 'R'):
            rig.bone('+EyeBone '+side+' A01', rig.head_q @ rz(5-.6*look+glance) @ rx(4))

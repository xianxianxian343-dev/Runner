"""荧的原地跑酷动画。30 帧/秒，长度单位为米，角度为度，左侧为 +X，前进为 -Y。

用绑定姿态相对旋转描述关节，避免把两种 FBX 中完全不同的局部轴和骨骼 roll 混用。
根位移只含身体起伏，沿跑道的距离、换道横移和离地高度由 Unity 物理负责。
"""
from math import atan2, acos, cos, sin, radians, degrees, pi, sqrt
import bpy
from mathutils import Vector, Quaternion, Matrix

FPS = 30
LENGTHS = {'Idle': 96, 'Run': 16, 'Left': 11, 'Right': 11, 'Jump': 26,
           'Dive': 9, 'Roll': 21, 'Land': 6, 'Stumble': 26, 'Glide': 48, 'Showcase': 192}


def rx(a):
    return Quaternion((1, 0, 0), radians(a))


def ry(a):
    return Quaternion((0, 1, 0), radians(a))


def rz(a):
    return Quaternion((0, 0, 1), radians(a))


def sat(a):
    return min(1., max(0., a))


def ease(a):
    a = sat(a)
    return a*a*(3-2*a)


def mix(a, b, t):
    return a + (b - a) * t


def curve(t, points, loop=False):
    """分段三次插值，循环的首尾共用切线。各通道间距可不同。"""
    if loop:
        period = points[-1][0]
        t %= period
        points = [(points[-2][0] - period, *points[-2][1:]), *points,
                  (points[1][0] + period, *points[1][1:])]
    else:
        points = [points[0], *points, points[-1]]
    i = next(k for k in range(1, len(points)-2) if t <= points[k+1][0]+1e-6)
    p, a, b, c = points[i-1:i+3]
    dt = b[0]-a[0]
    u = sat((t-a[0])/dt)
    return tuple(mix(a[j], b[j], ease(u))
                 + u*(1-u)*dt*((1-u)*(b[j]-p[j])/(b[0]-p[0])
                     - u*(c[j]-a[j])/(c[0]-a[0]))
                 for j in range(1, len(a)))


def skeleton(new_world):
    center = ('Hips', 'Spine', 'Chest', 'UpperChest', 'Neck', 'Head')
    mapping = dict(zip(center, ('Bip001', 'Bip001 Spine', 'Bip001 Spine1', 'Bip001 Spine2',
                                'Bip001 Neck', 'Bip001 Head') if new_world else center))
    limbs = ('UpperLeg', 'LowerLeg', 'Foot', 'Toes', 'Shoulder', 'UpperArm', 'LowerArm', 'Hand')
    other = ('Thigh', 'Calf', 'Foot', 'Toe0', 'Clavicle', 'UpperArm', 'Forearm', 'Hand')
    for side in ('Left', 'Right'):
        for key, bip in zip(limbs, other):
            mapping[side + key] = f'Bip001 {side[0]} {bip}' if new_world else side + key
    return mapping


class Performer:
    def __init__(self, arm, body, index):
        self.arm, self.body, self.alt = arm, body, index
        self.names = skeleton(index)
        self.bones = arm.data.bones
        self.rest = {b.name: b.matrix_local.to_quaternion() for b in self.bones}
        self.head = {k: self.bones[n].head_local.copy() for k, n in self.names.items()}
        self.limbs = {}
        for side in ('Left', 'Right'):
            h, k, f, u, e, w = (self.head[side + s] for s in
                ('UpperLeg', 'LowerLeg', 'Foot', 'UpperArm', 'LowerArm', 'Hand'))
            # 将大腿、小腿和手臂在绑定姿态下各自转到垂直向下，兼容不同的 A 姿。
            self.limbs[side] = ((k-h).length, (f-k).length, h.z,
                 *[(b-a).rotation_difference(Vector((0, 0, -1))) for a, b in
                   ((h, k), (k, f), (u, e), (e, w))])
        self.prev = {}
        self.desired = {}
        self.offset = Vector()
        self.pitch = {}

    def bone(self, key, value):
        self.desired[self.names.get(key, key)] = value

    def body_pose(self, offset, lean, pelvis_yaw, twist, bank=0, gaze=0,
                  pitch=0, turn=0, curl=0, roll=0, tilt=0):
        """髋部与肩部逆向摆动。翻滚以髋关节为中心，收胸和低头按时序叠加。"""
        self.offset = Vector(offset)
        self.basis = rz(turn) @ ry(tilt) @ rx(roll)
        self.core = self.basis @ ry(bank) @ rx(lean)
        self.hips = self.basis @ ry(bank*.48) @ rz(pelvis_yaw)
        self.bone('Hips', self.hips)
        self.bone('Spine', self.basis @ ry(.68*bank) @ rz(pelvis_yaw*.56+twist*.22) @ rx(lean*.65+curl*.29))
        self.bone('Chest', self.basis @ ry(.85*bank) @ rz(twist*.65) @ rx(lean*.87+curl*.66))
        self.torso = self.basis @ ry(bank) @ rz(twist) @ rx(lean+curl)
        self.bone('UpperChest', self.torso)
        self.bone('Neck', self.basis @ ry(bank*.75) @ rz(gaze*.6) @ rx(.48*lean+.52*pitch+curl))
        self.head_q = self.basis @ ry(bank*.50) @ rz(gaze) @ rx(pitch+curl)
        self.bone('Head', self.head_q)
        self.pitch = {}

    def leg(self, s, upper, lower, foot, spread=2, toe=0, cross=0):
        """大腿、小腿、脚掌均使用相对地面的绝对角。小腿向后屈，脚尖在蹬离时最后抬起。"""
        side = 'Left' if s == 1 else 'Right'
        _, _, _, up, low, _, _ = self.limbs[side]
        self.pitch[s] = upper
        basis = self.basis @ rz(cross)
        thigh = basis @ ry(-s*spread) @ rx(upper) @ up
        shin = basis @ ry(-s*spread*.52) @ rx(lower) @ low
        self.bone(side+'UpperLeg', thigh)
        self.bone(side+'LowerLeg', shin)
        self.bone(side+'Foot', basis @ rz(s*4) @ rx(foot))
        self.bone(side+'Toes', basis @ rz(s*4) @ rx(foot+toe))
        if self.alt:
            self.bone('Bone_KneeA01_'+side[0], thigh.slerp(shin, .48))

    def plant(self, s, y, z, foot, spread, toe=0, cross=0):
        """解析二连杆 IK。根据目标脚踝高度反算屈膝，不用缩放骨骼。"""
        side = 'Left' if s == 1 else 'Right'
        a, b, height = self.limbs[side][:3]
        h = height + self.offset.z - z - (.006 if self.alt else 0)
        d = max(abs(a-b)+.001, min(a+b-.001, sqrt(y*y+h*h)))
        theta = degrees(atan2(y, h))
        alpha = degrees(acos(max(-1, min(1, (a*a+d*d-b*b)/(2*a*d)))))
        beta = degrees(acos(max(-1, min(1, (b*b+d*d-a*a)/(2*b*d)))))
        self.leg(s, theta-alpha, theta+beta, foot, spread, toe, cross)

    def arm_pose(self, s, swing, bend, spread, wrist=0, reach=0, grip=.7):
        """手肘向后，前臂向身前折叠。握拳和外展由每个动作单独控制。"""
        side = 'Left' if s == 1 else 'Right'
        _, _, _, _, _, up, low = self.limbs[side]
        anchor = self.basis @ rz(s*reach)
        lift = anchor @ ry(-s*spread)
        shoulder = self.torso.slerp(self.basis @ rz(s*reach) @ ry(-s*max(0, spread-16)*.20), .34)
        self.bone(side+'Shoulder', shoulder)
        arm = lift @ rx(swing) @ up
        fore = lift @ rx(swing-bend) @ low
        hand = lift @ rx(swing-bend+wrist)
        self.bone(side+'UpperArm', arm)
        self.bone(side+'LowerArm', fore)
        self.bone(side+'Hand', hand @ low)
        if self.alt:
            self.bone('Bone_ShoulderA01_'+side[0], shoulder.slerp(arm, .43))
        # 食指到小指的屈曲逐级增加，避免掌心完全摊开。
        for finger, digit in enumerate(('Index', 'Middle', 'Ring', 'Little'), 1):
            angle = 0
            for j, part in enumerate(('Proximal', 'Intermediate', 'Distal')):
                angle += (40, 56, 36)[j]*grip*(.82+.08*finger)
                key = (f'Bip001 {side[0]} Finger{finger}'+('' if j == 0 else str(j))
                       if self.alt else side+digit+part)
                self.bone(key, hand @ ry(s*angle) @ low)

    def stride(self, t, shift=0, force=0):
        """左脚第一次接地为第 0 帧。支撑、蹬离、折膝回收、摆腿、再次落地。"""
        f = t*16
        cycle = 2*pi*t
        yaw = -8*cos(cycle-.30)
        bounce = -.022 - .048*cos(2*cycle-.88)
        self.body_pose((.017*cos(cycle-.32)+shift*.031, 0, bounce+.057*force),
            16+2*cos(2*cycle-.38), yaw, -yaw*1.25, 2.7*sin(cycle)+shift*15,
            gaze=shift*4, pitch=3.3+1.6*sin(2*cycle), turn=shift*16)
        for s in (1, -1):
            phase = (f + (0 if s == 1 else 8)) % 16
            y,z,angle,toe = curve(phase, (
                (0,-.218,.089,-4,0), (1,.059,.085,4,-4), (2,.31,.161,32,-32),
                (3,.515,.312,56,-12), (4,.604,.497,79,0), (5,.55,.624,92,0),
                (6,.391,.650,91,0), (7,.231,.60,82,0), (8,.091,.521,68,0),
                (9,-.046,.462,53,0), (10,-.196,.412,39,0), (11,-.342,.379,27,0),
                (12,-.455,.362,15,0), (13,-.502,.340,3,0), (14,-.502,.293,-7,0),
                (15,-.421,.199,-10,0), (16,-.218,.089,-4,0)), True)
            spread = 1.6+1.6*sin(phase*pi/8) + shift*s*11 + force*5
            self.plant(s, y, z+.05*force, angle, spread, toe, shift*5)
            swing = 16+49*cos(phase*pi/8+.24)
            bend = 85-22*cos(phase*pi/8+.18)
            self.arm_pose(s, swing, bend, 15+force*(20-s*shift*8), -4, -11, .86)
        self.fabric(cycle, .86, shift)

    def idle(self, t):
        a = t*pi*2
        self.body_pose((-.018+.005*sin(a), 0, -.009-.0025*cos(a)), 1.1+1.2*cos(a),
                       -5, 5+.9*sin(a), -2.1, 2+4*sin(a), 1.5+1.1*cos(a-.5))
        self.plant(1,-.118,.081,0,3.2,cross=3)
        self.plant(-1,.062,.080,0,2.4,cross=-4)
        self.arm_pose(1, 11+2*sin(a), 23, 16+1.5*sin(a-.2), -3, -3, .22)
        self.arm_pose(-1, 8+2*cos(a), 15, 17+1.3*cos(a), -5, 1, .19)
        self.fabric(a, .04)

    def lane(self, t, sign):
        force = sin(pi*t)**1.25
        shift = sign*force*(1-.27*t)
        self.stride(t*11/16+(.5 if sign>0 else 0), shift, force)

    def jump(self, t):
        """单膝带起，空中展开双臂，下降段交替换脚，为下一步承重做准备。"""
        push = sin(pi*t)
        up = sin(pi*t**.69)
        down = ease((t-.50)/.5)
        self.body_pose((-.018*push, 0, -.035*(1-push)), 13-11*up, -8+16*down,
                       9-15*down, -6*push, -3*push, -9*up+8*down)
        self.leg(1, -29-56*up+18*down, 15+29*push+13*down, 12+24*push+21*down, 3+7*push)
        self.leg(-1, 24+4*up-54*down, 56+27*up-49*down, 49+17*up-52*down, 4+6*push)
        self.arm_pose(-1, -42-38*up+61*down, 69-29*push, 17+42*push, -6, 4, .35)
        self.arm_pose(1, 44-17*up-66*down, 56-39*push, 21+43*push, -8, -2, .32)
        self.fabric(2*pi*t, .74+.70*down, .21*up)

    def glide(self, t):
        """迎风张臂，胸廓随着气流轻微起伏，双脚交错向后。首尾姿势一致，换道倾斜由跑道控制。"""
        a = t*pi*2
        self.body_pose((.008*sin(a), 0, .024*cos(a)), 33+2*sin(a), -6+sin(a),
                       2.1*cos(a), 2*sin(a+.68), 3*sin(a), 4+1.6*sin(a-.5))
        self.leg(1, -8+5*sin(a-.2), 55+6*cos(a-.7), 61+4*cos(a-.9), 6)
        self.leg(-1, 28-3*cos(a), 41+4*sin(a-.9), 61+4*sin(a-1), 4)
        self.arm_pose(1, 31+3*sin(a), 22, 70+4*sin(a), -7, -4, .20)
        self.arm_pose(-1, 26+3*cos(a), 19, 74+3*sin(a+.5), -8, -7, .21)
        self.fabric(a, 1.42+.08*sin(a), .16*cos(a))

    def dive(self, t):
        """收腿俯冲，双臂向后带，披帛因快速下降向上扬起。"""
        k = ease(min(1., t*1.65))
        self.body_pose((0, -.032*k, -.024*k), 9+31*k, 5, -6, 2, -2, 10+12*k)
        self.leg(1, -68+18*k, 43-14*k, 35-12*k, 6)
        self.leg(-1, 7+8*k, 67-18*k, 61-4*k, 7)
        self.arm_pose(1, mix(30,77,k), mix(24,10,k), 36-16*k, -6, -6, .44)
        self.arm_pose(-1, mix(-56,60,k), mix(55,20,k), 48-25*k, 4, -5, .44)
        self.fabric(2*t, .86+1.12*ease(t))

    def roll(self, t):
        """前滚翻。先蜷身再过肩，在后背触地时收紧披帛，末段支撑起身。"""
        roll, fold, arm = curve(t, (
            (0, 0, 0, -30), (.095, 9, .60, -47), (.19, 42, .91, -16),
            (.29, 100, 1, 10), (.44, 166, 1, 28), (.59, 234, 1, 27),
            (.71, 297, .96, 18), (.81, 338, .87, -16), (.91, 356, .53, -41),
            (1, 360, 0, 14)))
        fold = sat(fold)
        # 以前髋屈超过 120° 时会把大腿压进腰甲。把收紧动作分给胸椎、小腿与脚踝，
        # 蜷起时双膝略分开，保持过肩旋转的节拍和原地接地求解。
        self.body_pose((-.058*sin(t*2*pi),0,-.25*fold), 17-20*fold, -4+8*t, -6*fold,
                       5*fold, pitch=6+fold*34, curl=fold*60, roll=roll, tilt=12*fold)
        for s in (1,-1):
            stance = s*(1-2*t)
            self.leg(s, mix(-25+stance*21,-76-s*3,fold),
                     mix(25+stance*19, 66-s*5,fold), mix(20+stance*18, 41,fold), 3+9*fold)
            self.arm_pose(s, arm+(7*s+25*(1-fold)*stance), 36+18*fold, 19+13*fold, 5, -9,.48)
        self.fabric(2*pi*t, .72*(1-fold), 0, fold)

    def land(self, t):
        compress = sin(pi*t**.67)
        self.body_pose((0,0,-.052-.107*compress), 16+13*compress, 5, -6, -3, pitch=6+8*compress)
        self.plant(-1, -.23+.47*t, .086+.027*t, 14*t, 3, -10*t)
        self.leg(1, 8-71*t, 50+13*t, 56+7*t, 6)
        self.arm_pose(1, -30+94*t, 77-18*t, 23+9*compress)
        self.arm_pose(-1, 44-71*t, 58+35*t, 21+10*compress)
        self.fabric(t*pi, 1.18-.36*t)

    def stumble(self, t):
        """受挫后站稳喘气，结算时保留收势姿态。"""
        recoil, sink, breath = curve(t, (
            (0, 12, .05, 0), (.16, -15, .09, .3), (.42, 31, .19, .7),
            (.66, 21, .09, .85), (.84, 24, .10, .92), (1, 21, .09, 1)))
        self.body_pose((.038*breath, 0, -sink), recoil, -6, 6, 4, -6, 27*breath)
        self.plant(1,-.20,.083,0,6)
        self.plant(-1,.19,.117,22,7,-20)
        self.arm_pose(1, mix(-32,-10,breath), 49-33*breath, 32-15*breath, grip=.35)
        self.arm_pose(-1, mix(34,-5,breath), 53-31*breath, 28-12*breath, grip=.35)
        self.fabric(2*pi*t, .84*(1-breath))

    def side_hair(self, s, bends, spreads):
        """头侧每段都相对头部设角，避免逐节累积让发梢折回肩甲。"""
        letter = 'L' if s > 0 else 'R'
        for j, (bend, spread) in enumerate(zip(bends, spreads), 1):
            name = f'Bone_HairSB{j:02d}_{letter}' if self.alt else f'HairS_{letter}_B{j:02d}'
            self.bone(name, self.head_q @ ry(-s*spread) @ rx(bend))

    def front_skirt(self, s, front, flank, rise=0, flare=0):
        """复地重天的裙腰连在上身，沿用腰部扭转并向髋部过渡。左右前襟在原模型上分属 FA / FB。"""
        letter, panel = ('L', 'FA') if s > 0 else ('R', 'FB')
        # 提膝时下摆减少随髋部转动的幅度，侧片轻轻向外撑开。
        hem = self.hips.slerp(self.basis, .48*rise)
        waist = self.desired[self.names['Spine']].slerp(hem, .35+.6*rise)
        for j, base in enumerate((waist, hem, hem)):
            edge = (3, 6, 7)[j] + (12, 3, 14)[j]*rise
            side = (4, 6, 7)[j] + (1., .8, .45)[j]*flare
            self.bone(f'Bone_Skirt{panel}{j+1:02d}_{letter}', base @ ry(-s*edge) @ rx(front[j]))
            self.bone(f'Bone_SkirtSS{j+1:02d}_{letter}', base @ ry(-s*side) @ rx(flank[j]))

    def fabric(self, phase, wind, sidewind=0, tuck=0):
        """上部缎带随肩运动，波形沿骨链递延。前裙响应抬膝，后摆让开蹬地腿。"""
        wave = sin(phase*2-.3)
        # 按头部相对胸口的俯角让开围巾。卷身和起身时向内收发，避开抬起的前臂。
        bend = max(0., degrees((self.torso.inverted() @ self.head_q).to_euler('XYZ').x))
        fan = -18*sin(pi*tuck)
        mid = -bend + 2*sin(phase-.6)
        tip = -bend + 3*sin(phase-1.3)
        for s, letter in ((1, 'L'), (-1, 'R')):
            count = 5 if self.alt else 18
            for j in range(count):
                u = j/(count-1)
                key = f'Bone_AmiceA{j+1:02d}_{letter}' if self.alt else f'Ribbon_{letter}_{j}_1'
                flow = (3+wind*(40+8*sin(2*phase-u*4-.4*s)) + 4*sin(phase-4*u+s*.5))
                x = mix(flow, 53-133*u, tuck)
                spread = 4+7*wind+(4+4*wind)*sin(phase-3*u+.8*s)
                q = self.basis @ ry(-s*spread-sidewind*(5+u*16)) @ rx(x)
                self.bone(key, q)
            if self.alt:
                self.side_hair(s, (-7-bend*.45, -17+mid, -18+tip), (2+fan*.6, fan, 1+fan))
                self.bone('Bone_HairBA02_'+letter, self.head_q @ rx(8*wind+5*wave))
            else:
                self.side_hair(s, (-8-bend*.45, -18+mid, -20+tip, -20-bend+4*sin(phase-2)),
                               (2+fan*.6, 1+fan, 1+fan, 1+fan))
                self.bone('HairB_'+letter+'_A02', self.head_q @ rx(10*wind+4*wave))
        if self.alt:
            self.bone('Bone_SkirtBB02_M', self.basis @ rx(mix(19*wind+3*wave, -4, tuck)))
            high = max(0., -min(self.pitch.values()))
            for s, letter in ((1, 'L'), (-1, 'R')):
                # 前襟共用一条中缝，另一侧提膝时要一起抬起；侧片主要随同侧大腿摆动。
                up = max(0., -self.pitch[s])
                lift = mix(up, high, .82)
                outer = up + min(10., .15*(high-up))
                self.front_skirt(s, (-max(7, .51*lift), -max(14, 1.17*lift), -max(17, .84*lift)),
                                 (-max(5, .25*outer), -max(8, .74*outer), -max(10, outer)),
                                 sat((up-30)/50), .25*up)
                for j in range(3):
                    self.bone(f'Bone_SkirtSB{j+1:02d}_{letter}', self.basis @ ry(-s*(6+7*wind)) @ rx(wing_angle(wind,j,wave,tuck)))
                for j in (3,4):
                    self.bone(f'Bone_SkirtBB{j:02d}_{letter}', self.basis @ rx(mix(27*wind+4*wave, -54, tuck)))
        else:
            for i in range(10):
                polar = i*pi/5
                s = 1 if i < 5 else -1
                up = min(0, self.pitch[s]+11)
                if i == 0:
                    up = min(0, min(self.pitch.values())+14)
                front = sat((cos(polar)-.03)*1.45)
                back = sat((-cos(polar)+.12)*1.4)
                for j in range(7):
                    weight = min(1., (.09,.36,.91,1.06,1.,.94,.9)[j])
                    trailing = mix(wind*28+3*sin(phase*2-j*.5), -10-87*(j/6)**1.5, tuck)
                    x = (up*front+trailing*back)*weight
                    y = -sin(polar)*(wind*7+tuck*4+1.8*sin(phase*2-j*.32))*weight
                    self.bone(f'Skirt_{j}_{i}', self.basis @ ry(y) @ rx(x))

    def insert(self, frame):
        """从期望的世界朝向逆推出每根骨骼的局部四元数，再校正相邻帧的符号。"""
        inherited = {}
        for b in self.bones:
            parent = inherited[b.parent.name] if b.parent else Quaternion()
            name = b.name
            q = inherited[name] = self.desired.get(name, parent)
            if name not in self.desired:
                continue
            pb = self.arm.pose.bones[name]
            r = self.rest[name]
            local = (r.inverted() @ parent.inverted() @ q @ r).normalized()
            if name in self.prev and local.dot(self.prev[name]) < 0:
                local.negate()
            self.prev[name] = local.copy()
            pb.rotation_quaternion = local
            pb.keyframe_insert('rotation_quaternion', frame=frame, group=name)
        self.set_offset(self.offset, frame)

    def set_offset(self, offset, frame):
        root = self.arm.pose.bones[self.names['Hips']]
        root.location = self.rest[root.name].inverted() @ offset
        root.keyframe_insert('location', frame=frame, group=root.name)

    def animate(self, clip):
        ad = self.arm.animation_data_create()
        ad.action = None
        for pb in self.arm.pose.bones:
            pb.matrix_basis = Matrix.Identity(4)
        self.prev.clear()
        act = bpy.data.actions.new(self.arm.name.split('_')[0]+'_'+clip)
        act.use_fake_user = True
        act['traveler_clip'] = clip
        ad.action = act
        count = LENGTHS[clip]
        # 使用一致的通道集合。缺少的通道以绑定姿态写入，防止换动作时沿用上一帧。
        poses = []
        for i in range(count+1):
            self.desired = {}
            t = i/count
            if clip == 'Idle':
                self.idle(t)
            elif clip == 'Showcase':
                from showcase import present
                present(self, t)
            elif clip == 'Run':
                self.stride(t)
            elif clip in ('Left', 'Right'):
                self.lane(t, 1 if clip == 'Left' else -1)
            else:
                getattr(self, clip.lower())(t)
            poses.append((self.desired.copy(), self.offset.copy()))
        for frame, (self.desired, self.offset) in enumerate(poses, 1):
            self.insert(frame)
        if clip in ('Roll', 'Stumble', 'Land'):
            self.solve_contact(clip, poses)
        return act

    def solve_contact(self, clip, poses):
        """用变形后的网格做接地二次求解，翻滚时支点依次越过脚、肩背和脚。"""
        import numpy as np
        vertices = np.empty(len(self.body.data.vertices)*3, dtype=np.float32)
        graph = bpy.context.evaluated_depsgraph_get()
        for f, (_, offset) in enumerate(poses, 1):
            bpy.context.scene.frame_set(f)
            self.body.evaluated_get(graph).data.vertices.foreach_get('co', vertices)
            xyz = vertices.reshape(-1, 3)
            point = offset.copy()
            point.z += .008-float(xyz[:, 2].min())
            if clip == 'Roll':
                center = float(np.quantile(xyz[:, 1], .5))
                point.y -= center*min(1., sin(pi*(f-1)/(len(poses)-1))*3)
            self.set_offset(point, f)


def wing_angle(wind, j, wave, tuck):
    return mix(13*wind+j*5+wave*2, -15*j, tuck)

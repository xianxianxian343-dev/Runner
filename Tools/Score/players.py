"""《风递来一封信》的演奏层。乐谱仍按八分音符书写，只有这里把音符变成录音帧。"""

from collections import defaultdict
from fractions import Fraction
from functools import lru_cache
from io import BytesIO

import numpy as np
import soundfile as sf
from scipy import signal

from library import read_index
from render import ring_add
from score import LENGTH, RATE


# 弦乐的 p / s / t 分别是拨弦、跳弓、颤弓。木管的 s 是短吐，n 是直音。
BOW = {'db', 'vc', 'va', 'vn', 'vct', 'vnt'}
WIND = {'fl', 'fln', 'flx', 'cl', 'ob', 'obn', 'bn', 'hn', 'rec', 'recv', 'ten',
        'tenv', 'pip', 'organ'}
SUSTAIN = BOW | WIND | {'solo'}
CLIPPED = {'dbs', 'vcs', 'vas', 'vns', 'solos', 'hns', 'fls', 'obs', 'cls',
           'bns', 'recs', 'tens', 'pips'}
PLUCK = {'dbp', 'vcp', 'vap', 'vnp', 'harp', 'strum', 'folk', 'piano', 'kawai'}
RING = {'bell', 'chime', 'glock', 'timp', 'troll', 'cym', 'wind', 'swell'}


def curve(position):
    x = np.clip(position, 0., 1.)
    return x*x*(3.-2.*x)


@lru_cache(256)
def edge(frames):
    return curve(np.linspace(0., 1., frames, dtype=np.float32))


def ramp(data, length, begin):
    count = min(len(data), max(3, round(length*RATE)))
    if begin:
        data[:count] *= edge(count)[:, None]
    else:
        data[-count:] *= edge(count)[::-1, None]


def filter_low(kind, pitch):
    # 只清理话筒和演奏厅低频。不要把低音提琴的 D2 或定音鼓的音高一起切掉。
    if kind in ('bd', 'timp', 'troll', 'frame', 'db', 'dbs', 'dbp'):
        return 32
    if not pitch:
        return 110 if kind in ('tap', 'damp', 'drum') else 410
    return min(210, max(35, int(440 * 2.**((pitch-69.)/12.) * .49)))


def resonant_eq(freq, q, db):
    """二阶峰形均衡，音色过亮时轻收一个频带，避免把高音区全部截掉。"""
    a = 10.**(db/40.)
    w = 2.*np.pi*freq/RATE
    u, v = np.sin(w)/(2.*q), -2.*np.cos(w)
    return np.array([(1.+u*a, v, 1.-u*a, 1.+u/a, v, 1.-u/a)])/(1.+u/a)


def studio_tone(data, kind, pitch):
    stages = [signal.butter(2, filter_low(kind, pitch), 'highpass', fs=RATE, output='sos')]
    if kind in ('solo', 'solos', 'vn', 'vns', 'vnt', 'ob', 'obn', 'obs'):
        stages.append(resonant_eq(2910., .92, -2.7))
    if kind in ('rec', 'recv', 'recs', 'pip', 'pips', 'ten', 'tens', 'tenv'):
        stages.append(resonant_eq(1310., .81, -2.))
    if kind in ('strum', 'drum', 'wood', 'tamb', 'shake', 'cym'):
        stages.append(resonant_eq(6050., .83, -3.3))
    if kind in ('vc', 'va', 'db', 'hn', 'organ', 'piano', 'kawai', 'bn'):
        stages.append(resonant_eq(298., .78, -1.55))
    return signal.sosfilt(np.vstack(stages).astype(np.float32), data, axis=0)


def played_level(data, start, length, kind):
    """以发音后的有效段标定力度，避免长尾压低拨弦、气息和轻弓被自动放得过响。"""
    if kind in SUSTAIN:
        chosen = min(.94, max(.07, length*.85))
    elif kind in RING:
        chosen = .44
    elif kind in PLUCK:
        chosen = .235
    else:
        chosen = .108
    count = min(len(data)-start, round(chosen*RATE))
    body = data[start:start+count]
    # 中心声像占主要权重。双话筒的差分信号只保留为侧向空间。
    mid = np.mean(body[:, 0]**2)
    side = np.mean(body[:, 1]**2)
    rms = np.sqrt(mid + side)
    limit = .25 if kind in SUSTAIN else .118
    return max(1.e-6, rms, np.max(np.abs(data))*limit)


class Orchestra:
    """每组奏法分音区与力度，连续同音轮换实录。缓存只在一次离线制作期间有效。"""

    def __init__(self, folder):
        self.folder = folder
        self.seats = defaultdict(list)
        for take in read_index():
            self.seats[take.section].append(take)
        self.recorded = set()
        self.counter = defaultdict(int)
        self.shifts = defaultdict(float)
        self.raw = lru_cache(56)(self._raw)
        self.playback = lru_cache(96)(self._playback)

    def take(self, kind, key, layer):
        choices = self.seats.get(kind)
        if not choices:
            raise ValueError(f'采样表缺少奏法 {kind}')
        # 先匹配音区、再匹配力度。力度层之间音域不完全相同，优先少做移调。
        def cost(t):
            return (abs(round(t.root)-key) + .68*abs(t.layer-layer),
                    abs(t.layer-layer), round(t.root))
        first = min(choices, key=cost)
        group = (kind, round(first.root), first.layer)
        same = [t for t in choices if round(t.root) == group[1] and t.layer == group[2]]
        chosen = same[self.counter[group] % len(same)]
        self.counter[group] += 1
        self.recorded.add(chosen.source)
        self.shifts[kind] = max(self.shifts[kind], abs(round(chosen.root)-key))
        return chosen

    def _raw(self, take):
        # 文件先验散列再交给解码器。通道保留原始相位，合并为中、侧两路。
        source, sr = sf.read(BytesIO(take.load(self.folder)), dtype='float32',
                             always_2d=True, frames=5*48000)
        if source.shape[1] != 2:
            raise ValueError(f'采样需要双声道 {take.source}')
        left, right = source.T
        ensemble = take.section in BOW or take.section in ('piano', 'kawai', 'harp')
        width = .74 if ensemble else .44
        # 单支独奏以近麦为主。异相录音保住一个主通道，手机单扬声器也听得到基音。
        end = min(len(source), round(1.3*sr))
        x, y = left[:end], right[:end]
        if (x*x).mean() < (y*y).mean():
            left, right = right, left
        mono = ((x+y)**2).mean()/max(.00000001, 2*((x*x).mean()+(y*y).mean()))
        weight = .82 if mono < .40 else .56 if ensemble else .67
        primary = weight*left + (1.-weight)*right
        side = width*.5*(source[:,0]-source[:,1])
        return np.column_stack((primary, side)).astype(np.float32), sr

    def _playback(self, take, pitch):
        source, sr = self.raw(take)
        # 原库有 44.1 kHz 和 48 kHz 两类。一次多相滤波同时做采样率和音准转换。
        ratio = RATE/sr * 2.**((take.root-pitch)/12.)
        fraction = Fraction(ratio).limit_denominator(2100)
        speed = (fraction.numerator, fraction.denominator)
        cue = round(take.cue*.001*sr*float(fraction))
        count = round((cue+RATE*3.65)/ratio)
        if take.section not in SUSTAIN | RING:
            count = round((cue+RATE*2.6)/ratio)
        wave = signal.resample_poly(source[:count], *speed, axis=0, window=('kaiser', 9.))
        data = studio_tone(wave, take.section, pitch if take.root else 0)
        if not 0 <= cue < len(data)-32:
            raise ValueError(f'录音起点越界 {take.source}')
        return data, cue

    def play(self, event):
        kind, pitch, length = event.kind, event.midi, event.length
        rand = np.random.default_rng(event.seed)
        take = self.take(kind, pitch, event.layer)
        # 无固定音高的打击乐有不同的落点。每次轻微换一个击打位置，长音不作此处理。
        variation = .135*int(rand.integers(-2, 3)) if pitch == 0 and kind not in RING else 0.
        data, cue = self.playback(take, pitch + variation)
        hold = length
        if kind in SUSTAIN:
            pad = kind in BOW
            # 连奏使用已发声的琴弦或气柱。新弓则保留一小段擦弦，落拍对齐到发声处。
            if event.linked:
                cue += round(rand.uniform(.115, .235)*RATE)
            elif pad:
                cue += round(rand.uniform(.0, .043)*RATE)
            before = (.152 if pad else .038 if kind != 'hn' else .072)
            before = min(before, .41*length)
            attack = before*(1.21 if event.linked or pad else .49)
            release = min(.38 if pad else .148, length*.6)
            tail = release*(.62 if pad or event.linked else .41)
        elif kind in CLIPPED:
            before, attack = .059, .004
            release = min(.13, .77*length)
            tail = .62*release
        else:
            before, attack = .044, .0012
            if kind in RING:
                release, tail = (.77, .55) if kind not in ('timp', 'troll') else (.39, .23)
            elif kind in PLUCK:
                release, tail = (.39, .27) if kind in ('piano', 'kawai', 'harp', 'folk') else (.22, .13)
            else:
                release, tail = .115, .064
        lead = min(cue, round(before*RATE))
        start = cue-lead
        sample = data[start:cue+round((hold+tail)*RATE)].copy()
        if len(sample) < lead + 36:
            raise ValueError(f'演奏长度不足 {take.source}')
        ramp(sample, min(attack, lead/RATE + .032), True)
        ramp(sample, min(release, (len(sample)-lead)/RATE*.74), False)
        ref = played_level(sample, lead, length, kind)
        sample *= event.level/ref
        if kind in ('wind', 'swell', 'troll'):
            # 连续滚奏随乐句渐强。金属起音较慢，电平参考整段而非最初的摩擦声。
            u = np.linspace(0., 1., len(sample), dtype=np.float32)
            sample *= (.18 + .96*curve(u))[:,None]
        elif kind in SUSTAIN:
            # 弧形力度与谱面上的开合相乘，保留录音自己的揉弦、擦弦和气息起伏。
            u = np.linspace(0., 1., len(sample), dtype=np.float32)
            swell = rand.uniform(.19, .34) if kind in BOW else rand.uniform(.07, .17)
            sample *= ((1.-swell*(2*u-1.)**2) *
                       (1.+event.lean*(curve(u)-.5)))[:,None]
        return sample, lead

    def perform(self, events, frames):
        self.counter.clear()
        output = np.zeros((4, frames), dtype=np.float32)
        for e in sorted(events, key=lambda ev:ev.start):
            if frames < LENGTH and e.start >= frames/RATE:
                continue
            stereo, lead = self.play(e)
            offset = round(e.start*RATE)-lead
            mid, side = stereo.T
            angle = (e.pan+1.)*np.pi*.25
            left = (mid+side)*np.cos(angle)
            right = (mid-side)*np.sin(angle)
            ring_add(output[0], offset, left)
            ring_add(output[1], offset, right)
            ring_add(output[2], offset, left*e.room)
            ring_add(output[3], offset, right*e.room)
        return output

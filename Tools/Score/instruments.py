"""离线合成的音色。所有激励来自正弦分音、弦的衰减模态与带限噪声，不读取外部采样。"""

from functools import lru_cache

import numpy as np
from scipy import signal

from score import RATE


TAU = np.float32(2 * np.pi)
TABLE = 8192
PLUCKS = {
    # 拨弦点至琴码距离比例、刚度、基频衰减时间、泛音强度、音板共鸣。
    'harp':    (.184, .000084, .74, .84, (230., 515., 1210.)),
    'lute':    (.147, .000062, .32, 1.04, (202., 406., 940.)),
    'pizz':    (.247, .000201, .196, .94, (208., 570., 1020.)),
    'bass':    (.222, .000139, .41, .78, (109., 222., 463.)),
    'dulcimer':(.094, .00025, .50, .87, (315., 875., 1600.)),
}
WINDS = ('flute', 'reed', 'horn', 'whistle')
DRUMS = ('skin', 'heel', 'brush', 'jingle', 'twig', 'rain', 'swell', 'tom', 'frame', 'gust')


def pitch(midi):
    return 440. * 2. ** ((midi - 69) / 12.)


def seconds(duration):
    return np.arange(max(1, round(RATE * duration)), dtype=np.float32) / RATE


def smooth(t):
    v = np.clip(t, 0., 1.)
    return v*v*(3.-2.*v)


def gate(t, attack, hold, release):
    return smooth(t / attack) * smooth((hold + release - t) / release)


@lru_cache(None)
def band(lo, hi):
    return signal.butter(2, (lo, hi), btype='bandpass', fs=RATE, output='sos')


def hiss(t, rand, lo, hi):
    """以指定均方根输出带限的摩擦声或气流声。"""
    src = rand.standard_normal(len(t), dtype=np.float32)
    y = signal.sosfilt(band(lo, hi), src).astype(np.float32)
    return y / max(np.sqrt(np.mean(y*y)), .001)


def motion(t, rand, freq=22.):
    """吹气、运弓不可能每秒完全相同，故把少量随机控制点平滑插值。"""
    n = int(float(t[-1]) * freq) + 3
    u = t * freq
    i = u.astype(np.int32)
    points = rand.standard_normal(n, dtype=np.float32)
    return points[i] + smooth(u - i.astype(np.float32)) * (points[i+1] - points[i])


def resonance(frequency, modes, width=.19):
    """将琴箱的主共鸣峰固定在物理频率上，与随旋律上下移动的基频分开。"""
    result = np.zeros_like(frequency)
    for f, gain in modes:
        result += gain * np.exp(-.5 * (np.log(frequency / f) / width) ** 2)
    return result


@lru_cache(1024)
def wave_table(kind, midi, voice, bright):
    # 频率高于 16 kHz 的分音舍去，让滑音和颤音也不越过奈奎斯特频率。
    f = pitch(midi)
    h = np.arange(1, min(80, int(16000 / f)) + 1, dtype=np.float64)
    freq = f*h
    rand = np.random.default_rng(1871 + midi * 111 + voice * 13 + sum(map(ord, kind)))
    if kind in WINDS:
        harmonics = {
            'flute':   (1, .365, .116, .074, .037, .026, .017, .010, .006),
            'whistle': (1, .112, .237, .031, .082, .021, .032, .009, .010),
            'reed':    (1, .18, .46, .081, .26, .12, .146, .078, .088, .031, .055, .03),
            'horn':    (.91, 1, .58, .36, .28, .18, .122, .087, .044, .027, .024, .012),
        }[kind]
        amp = np.zeros_like(h)
        amp[:min(len(h), len(harmonics))] = harmonics[:len(h)]
        if kind in ('flute', 'whistle'):
            amp[1:] *= 1. - .34 * np.clip((midi - 65) / 17, -.7, 1.)
        if kind == 'horn':
            amp *= .77 + resonance(freq, [(375, .46), (930, .60)], .34)
    else:
        # 模拟弓弦的粘滑运动。弓压影响高次谐波，琴箱形状决定不同音区的音色。
        wood = {'strings': [(278, .62), (465, .78), (615, .48), (1040, .43), (1610, .4), (2450, .75)],
                'fiddle': [(298, .46), (488, .75), (754, .53), (1130, .46), (1802, .58), (2775, .83)],
                'cello': [(112, .66), (199, .7), (291, .5), (450, .67), (930, .6), (1620, .7)]}[kind]
        bow = (.093, .129, .087, .116, .16)[voice % 5]
        amp = (.43 + resonance(freq, wood)) * (.65 + .5*np.sin(np.pi*bow*h)**2)
        amp /= h ** (1.01 if kind == 'fiddle' else 1.1)
        amp *= .93 + resonance(freq, [(2180.,.22), (3540.,.19)], .24)
        amp[0] *= 1.08
        amp[1] *= 1.17
    amp *= rand.uniform(.78, 1.18, len(h)) / (1 + (freq / 4760) ** 2)
    amp[1:] *= (1.26 if bright else .50) * np.power(h[1:], .14 if bright else -.27)
    # 各声部各自的共鸣相位，防止合奏时出现单一锯齿波般的音头。
    phases = rand.uniform(-np.pi, np.pi, len(h))
    spectrum = np.zeros(TABLE//2 + 1, dtype=complex)
    spectrum[1:len(h)+1] = amp * np.exp(1j*phases)
    data = np.fft.irfft(spectrum, TABLE)
    data *= .55 / np.sqrt(np.mean(data*data))
    return data.astype(np.float32)


def sustained(kind, midi, length, rand, linked=False):
    wind = kind in WINDS
    soft = kind in ('strings', 'cello', 'horn')
    f = pitch(midi)
    attack = .125 if soft else .08 if kind == 'fiddle' else .049
    if linked:
        attack *= .39
    attack = min(attack, .29 * length) * rand.uniform(.72, 1.28)
    release = min(length*.5, .237 if soft else .151 if not wind else .119)
    t = seconds(length + release)
    env = gate(t, attack, length, release)
    # 换气时先咬字、再送气，长音在末尾轻收；每个乐句的气流不是等幅的。
    swell = np.sin(np.pi * np.clip(t/length, 0., 1.))
    env *= .61 + .39*swell + .235 * np.exp(-t/.119) + .029*motion(t, rand, 10.)
    env *= 1. + .068 * motion(t, rand, 3.8)
    if wind:
        env *= 1. - .26 * smooth((t / length - .60) / .40)
        # 演奏者对长句的轻重处理。气压峰值会随音符前后挪动，不让每颗音都像同样的起伏。
        delay = rand.uniform(-.28, .28)
        breath_arc = np.sin(TAU*np.clip(t / length - delay, 0., 1.))
        env *= 1. + rand.uniform(.055,.134) * breath_arc
    count = {'strings': 5, 'cello': 3, 'fiddle': 3, 'horn': 2}.get(kind, 1)
    audio = np.zeros_like(t)
    for voice in range(count):
        # 气柱与弓速的小幅变化。颤音在长音中途进入，短促的经过音保留清晰的音高。
        depth = (9.5 if wind else 15.9) * rand.uniform(.65, 1.40)
        rate = rand.uniform(4.63, 5.83)
        vibrato = np.sin(TAU * rate*t + rand.uniform(0, 6.28) + .35*motion(t, rand, 2.8))
        detune = (voice - (count-1)*.5) * (5.3 if count > 2 else 6.3)
        cents = detune + depth * vibrato * smooth((t-.062)/.19)
        cents += 2.7 * motion(t, rand, 9.) + 1.3*motion(t, rand, 42.)
        cents -= (rand.uniform(3.,9.) if linked else rand.uniform(10.,31.)) * np.exp(-t/.033)
        if not wind and not linked:
            cents -= float(rand.uniform(5.,17.)) * np.exp(-t/.069)
        cents += .77*motion(t,rand,118.)
        if wind:
            cents -= (9. if linked else 14.) * smooth((t/length-.72)/.35)
        rate_ratio = 1 + cents * (np.log(2.) / 1200.)
        phase = (np.cumsum(rate_ratio, dtype=np.float64) * (f*TABLE/RATE) + rand.integers(TABLE)).astype(np.int64)
        phase &= TABLE - 1
        a = wave_table(kind, midi, voice, False)[phase]
        b = wave_table(kind, midi, voice, True)[phase]
        strength = np.clip(.17 + .42*swell + .34*np.exp(-t/.07) + .145*motion(t, rand, 6.) + .067*vibrato, 0., 1.)
        tone = a + strength * (b-a)
        audio += tone * (1 + .055 * vibrato + .044 * motion(t, rand, 14.))
    audio *= 1 / np.sqrt(count)
    if wind:
        # 气流沿管腔共鸣。吐音先于基频一点点，收音时再露出较浅的呼气声。
        breath = hiss(t, rand, 1350, 8150)
        air = hiss(t, rand, max(235, f*1.47), min(11400, f*5.19))
        jet = hiss(t, rand, f*1.76, f*2.24)
        amount = .022 if kind in ('horn','reed') else .05
        air_speed = .95+.21*motion(t, rand, 9.)+.23*vibrato
        audio += amount*air_speed*(.62*breath+.48*air+.58*jet)
        if not linked:
            onset = (.55*breath + .41*jet) * np.exp(-t/.046) * smooth(t/.004)
            audio += (.095 if soft else .152)*onset / np.maximum(env,.23)
    else:
        # 松香颗粒和擦弦的气声分成远近两层，高频摩擦在起弓后迅速回落。
        friction = hiss(t, rand, 1580, 7060)
        wood = hiss(t, rand, 440, 1640)
        audio += (.025+.088*np.exp(-t/.063))*(.75*friction+.44*wood)
    return audio * env


@lru_cache(800)
def resonator(kind, midi, variant):
    """逐根求拨弦响应。拨弦点决定谐波缺口，弦的刚度使高次分音略微偏高并提前消散。"""
    pos, stiff, decay, brightness, modes = PLUCKS[kind]
    f = pitch(midi)
    rand = np.random.default_rng(midi*572 + variant*11 + sum(map(ord, kind)))
    pos *= (.9, 1., 1.11)[variant]
    tau = decay * np.clip((300./f)**.22, .72, 1.28)
    t = seconds(5.5*tau)
    signal_sum = np.zeros_like(t)
    h = np.arange(1, min(28, int(12300/f)) + 1)
    freq = f*h*np.sqrt((1. + stiff*h*h)/(1.+stiff))
    amp = np.sin(h*pos*np.pi) / (h**1.44 * np.sin(pos*np.pi))
    amp[1:] *= brightness
    amp *= (.58 + resonance(freq, [(modes[0],.58), (modes[1],.73), (modes[2],.52)], .21))
    amp *= rand.uniform(.81, 1.21, len(h))
    if kind == 'bass':
        amp[0] *= 1.33
    amp *= .94 / np.linalg.norm(amp)
    tension = .00019 if kind == 'bass' else .000098
    # 弦从侧向偏移中释放出来，最初几十毫秒内张力逐渐回落。
    adjusted = t + tension * (1 - np.exp(-t/.024))
    second = {'dulcimer': .41, 'lute': .36, 'harp': .16}.get(kind, .09)
    detune = rand.uniform(1.0012,1.0027)
    for n, fn, gain in zip(h, freq, amp):
        fade = (1 + .16*(n-1.)**1.38) / tau
        active = t[:round(7.2*RATE/fade)]
        phase = float(fn)*TAU*adjusted[:len(active)] + rand.uniform(-1.37,1.37)
        wave = np.sin(phase)
        if n < 9:
            # 两根复弦有小于五音分的差异，余音会自然拍动。
            wave = (1.-second)*wave + second*np.sin(phase*detune + rand.uniform(-1.3,1.3))
        partial = np.exp(-float(fade)*active)
        if n > 1:
            # 敲击后的快速亮音与琴弦稳定后的柔和余振分别衰减。
            partial *= .76 + .57*np.exp(-active/.043)
        signal_sum[:len(active)] += float(gain)*partial*wave
    # 琴身由琴桥耦合激发。木料的短共鸣决定音头，琴弦保留较长的音高辨识线索。
    for j, center in enumerate(modes):
        duration = .038 + .012*j
        band = t[:round(RATE*duration*6)]
        freq = center*rand.uniform(.982,1.018)
        response = np.sin(TAU*freq*band + rand.uniform(-1.,1.)) * np.exp(-band/duration)
        signal_sum[:len(band)] += (.097-.017*j)*response
    signal_sum *= smooth(t / (.0038 if kind != 'bass' else .007)) * smooth((t[-1]-t)/.058)
    return signal_sum


def pluck(kind, midi, hold, rand):
    body = resonator(kind, midi, int(rand.integers(3)))
    release = .24 if kind == 'harp' else .14
    cut = min(len(body), round((hold + release)*RATE))
    t = np.arange(cut, dtype=np.float32)/RATE
    y = body[:cut] * smooth((hold+release-t)/release)
    width = min(len(t), round(RATE*.069))
    ts = t[:width]
    rattle = .071 if kind in ('pizz', 'lute', 'bass') else .047
    y[:width] += rattle * smooth(ts/.0013) * hiss(ts, rand, 1150, 7450) * np.exp(-ts/.016)
    # 指腹松开时音板的短促共振，能分辨小节里的左右手交替。
    reson = 171. if kind == 'bass' else 384. if kind == 'lute' else 583.
    y[:width] += .055 * smooth(ts/.001) * np.sin(ts*reson*TAU) * np.exp(-ts/.009)
    return y


def bell(midi, hold, rand, large=False):
    """小钢片琴的敲击与古塔钟身的弯曲模态。虚拟钟槌采用软毡，控制 4 kHz 以上的能量。"""
    f = pitch(midi)
    t = seconds(hold+.5)
    env = gate(t, .008 if large else .0038, hold, .5)
    modes = [(1, 1, .72), (2.008, .32, .33), (2.73, .073, .17), (4.09, .068, .14), (5.68, .055, .1)]
    if large:
        modes = [(.5, .19, 1.2), (1., 1., 1.23), (1.006, .28, .67), (2., .38, .85),
                 (2.985, .105, .37), (3.92, .1, .32), (5.241, .072, .22), (6.27, .04, .18)]
    audio = np.zeros_like(t)
    for ratio, amp, tau in modes:
        if f * ratio < 14200:
            audio += amp*np.sin((TAU*f*ratio)*t + rand.uniform(-.25,.25))*np.exp(-t/tau)
    return audio * env * .81


def strike(kind, hold, rand):
    """膜鼓、木块、沙锤和铃鼓均从振动模态与噪声合成。"""
    t = seconds(hold)
    if kind == 'gust':
        # 沿湖掠过的风。两条互相错开的窄频带轻轻起伏，从两侧错时经过听者。
        low = hiss(t, rand, 365, 1030)
        high = hiss(t, rand, 1670, 5300)
        u = t / hold
        rising = smooth(u/.57) * smooth((1.-u)/.57)
        y = (.34*low*(.76+.16*motion(t, rand, 2.4)) +
             .27*high*(.72+.19*motion(t, rand, 4.1))) * rising
    elif kind == 'frame':
        # 大框鼓的边击。木框的短音和膜面下沉的共鸣分开，避免强拍全压在低频。
        f = 153 * rand.uniform(.951, 1.043)
        phase = TAU*f*(t+.005*(1.-np.exp(-t/.012)))
        y = np.zeros_like(t)
        for ratio, level, decay in [(1.,.62,.126), (1.594,.39,.076), (2.266,.29,.094),
                                    (3.153,.22,.053), (4.64,.124,.021)]:
            y += level*np.sin(phase*ratio)*np.exp(-t/decay)
        y += .24*hiss(t, rand, 460, 4830)*np.exp(-t/.016)
        y += .075*hiss(t, rand, 250, 1580)*np.exp(-t/.073)
    elif kind in ('tom', 'skin'):
        low = kind == 'tom'
        f = (73 if low else 112) * rand.uniform(.975, 1.025)
        phase = TAU*f*(t + .012*(1.-np.exp(-t/.015)))
        body = np.sin(phase)*np.exp(-t/(.21 if low else .13))
        body += .54*np.sin(phase*1.59)*np.exp(-t/.088)
        body += .22*np.sin(phase*2.138)*np.exp(-t/.058)
        snap = .17 * hiss(t, rand, 320, 2080)*np.exp(-t/.018)
        y = body*.71 + snap
    elif kind in ('heel', 'twig'):
        f = (735 if kind == 'twig' else 411) * rand.uniform(.92, 1.08)
        y = np.zeros_like(t)
        for ratio, gain, decay in [(1.,.64,.025), (1.62,.28,.017), (2.72,.31,.027), (3.94,.11,.012)]:
            y += gain * np.sin(TAU*ratio*f*t) * np.exp(-t/decay)
        y += .19*hiss(t, rand, 900, 6200)*np.exp(-t/.014)
    elif kind == 'swell':
        y = .29*hiss(t, rand, 830, 9500) * smooth(t/(hold*.86))**2 * smooth((hold-t)/.23)
    else:
        noise = hiss(t, rand, 2200 if kind != 'brush' else 920, 10750)
        if kind == 'jingle':
            y = np.zeros_like(t)
            for f in (3521., 5747., 8109., 9253.):
                y += .105*np.sin(TAU*f*rand.uniform(.94, 1.06)*t)*motion(t, rand, 58.)
            y = (.27*noise + y) * np.exp(-t/.095)
        else:
            slow = kind == 'brush'
            y = .46*noise*np.exp(-t/(.073 if slow else .047))*smooth(t/(.006 if slow else .016))
            if slow:
                y += .23*hiss(t, rand, 240, 940)*np.exp(-t/.036)
    return y * smooth(t/.0022) * smooth((hold-t)/.022)


def voice(kind, midi, hold, seed, linked=False):
    rand = np.random.default_rng(seed)
    if kind in PLUCKS:
        return pluck(kind, midi, hold, rand)
    if kind in ('chime', 'bell'):
        return bell(midi, hold, rand, kind == 'bell')
    if kind in DRUMS:
        return strike(kind, hold, rand)
    return sustained(kind, midi, hold, rand, linked).astype(np.float32)

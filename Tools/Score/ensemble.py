"""四首循环的室内乐编配。各声部只移动自己的落点，换区与星币仍沿用 score 的小节。"""

from dataclasses import dataclass, replace
from math import pi, sin
from random import Random
from zlib import crc32

from arrange import HARP
from score import (ANSWER, BARS, CANOPY, CHANGES, ENERGY, MARKET, MORNING, ROAD,
                   TOWER, UNIT, harmony, note, parse)


@dataclass(frozen=True)
class Gesture:
    start: float
    kind: str
    midi: int
    length: float
    level: float
    pan: float
    room: float
    seed: int
    linked: bool
    layer: int
    lean: float


class Part:
    def __init__(self, name, swing=0.):
        self.rng = Random(crc32(name.encode('utf8')))
        self.events = []
        self.swing = swing

    def add(self, bar, at, kind, key, hold, level, pan=0., room=.38, *,
            layer=1, linked=False, delay=0., lean=0., jitter=.009):
        if level <= 0.:
            return
        n = note(key) if isinstance(key, str) else key
        # 重拍归位，反拍有一点弹性。演奏偏差在本音符上结清，整首不会逐拍走慢。
        offset = .010*sin(pi*at*.25) + self.swing*sin(pi*at*.5)**2
        offset += delay + self.rng.triangular(-jitter, jitter)
        start = (bar*8+at)*UNIT + offset
        vol = level * self.rng.uniform(.942, 1.052)
        self.events.append(Gesture(start, kind, n, UNIT*hold, vol, pan, room,
                                   self.rng.randrange(2**31), linked, layer, lean))

    def line(self, bar, line, kind, level, pan, room=.41, *, octave=0, gate=.97,
             delay=0., layer=1, grace=False, short=None, from_at=0., until=8.):
        """谱面连线换成同一口气，重音与短音分别控制发力和奏法。长音略向后推。"""
        joined = False
        notes = tuple(parse(line[bar]))
        for i, (at, key, hold, mark) in enumerate(notes):
            if not from_at <= at < until:
                continue
            pitch = key + 12*octave
            weight = 1.08 if mark == '!' else .84 if hold < 1 else .94 if hold < 1.5 else 1.
            weight *= .86 if pitch >= 79 else .94 if pitch >= 74 else 1.
            if at == 0.:
                weight *= 1.035
            elif at + hold >= 8:
                weight *= .935
            if grace and i == 0 and hold >= 1.45:
                # 倚音只借前面不足 60 ms。固定每一乐句的位置，不会消耗下一拍。
                below = 1 if pitch % 12 in (2, 7) else 2
                self.add(bar, at-.235, kind, pitch-below, .22, level*.46,
                         pan, room, linked=True, delay=delay, layer=layer)
                joined = True
            ratio = .59 if mark == '.' else 1.015 if mark == '~' else gate
            ratio *= self.rng.uniform(.963, 1.019)
            # 一串八分音符中只在弱拍离弦。连奏中的音保留气柱，不反复重新吐音。
            light = hold <= 1. and mark != '~' and (at % 2 == 1 or kind in ('bn', 'va'))
            staccato = short and not joined and (mark == '.' or light)
            if short == 'fls' and pitch < 69:
                staccato = False
            sound = short if staccato else kind
            bow = .255 if hold >= 2.5 else -.16
            self.add(bar, at, sound, pitch, hold*ratio, level*weight, pan, room,
                     layer=layer, linked=joined, lean=bow, jitter=.011,
                     delay=delay+.007*sin(bar+at*1.36)-(.012 if joined else 0.))
            joined = mark == '~' or (not staccato and mark != '.' and gate >= .948
                                    and i+1 < len(notes) and notes[i+1][0] == at+hold
                                    and key != notes[i+1][1] and hold <= 3.)

    def beats(self, bar, kind, hits, level, pan, room=.26, layer=1):
        for at, strength, duration in hits:
            self.add(bar, at, kind, 0, duration, level*strength, pan, room, layer=layer)


def bow_chord(p, b, level, *, tops=0, swell=.28, strong=False, start=0., seats=(0, 1, 2)):
    """按声部连弓。遇到半小节和弦，只让真正变化的音换弓。"""
    front, back = harmony(b)[1], harmony(b, 1)[1]
    for i in seats:
        name, pan, weight = (('vc', .39, 1.), ('va', .09, .78), ('vn', -.46, .81))[i]
        a, z = front[i], back[i]
        if i == 2:
            a += tops
            z += tops
        # 第二小提琴不越过空弦 G3。中提琴接住较低的和声。
        if name == 'vn' and min(a, z) < 55:
            name = 'va'
        layer = 2 if strong else 1
        segs = [(start, a, 7.76-start)] if a == z else [(start, a, 3.77-start), (4., z, 3.75)]
        for at, key, length in segs:
            p.add(b, at, name, key, length, weight*level, pan, .52,
                  lean=swell, linked=at == 4., layer=layer, delay=.018*i-.012, jitter=.024)


def ripple(p, b, shape, level, kind='harp', pan=-.36, sparse=False, lift=0):
    for i, (at, index) in enumerate(HARP[shape % 8]):
        if sparse and i % 3 == 2:
            continue
        key = harmony(b, at >= 4)[0][index]+lift
        hold = 6.1 if kind in ('piano', 'kawai', 'harp') else 3.15 if kind == 'folk' else 1.91
        if '/' in CHANGES[b] and at < 4:
            hold = min(hold, 4.16-at)
        weight = (1.09 if at in (0., 4.) else .79 if i % 2 else .92)
        p.add(b, at, kind, key, hold, weight*level, pan+.042*(index-3), .39, jitter=.012)


def sweep(p, b, at, level, pan, indices, spacing=.26, kind='harp'):
    """竖琴按实际拨弦方向扫过和弦，越靠高音收得越轻。"""
    for i, index in enumerate(indices):
        pos = at + i*spacing
        seq = harmony(b, pos >= 4)[0]
        key = seq[abs(index) % 6] + 12*(index//6)
        p.add(b, pos, kind, key, 4.72, level*(1.-.064*i), pan+.055*i, .51, jitter=.004)


def morning():
    p = Part('晨信 · 湖心的小船')
    # 开头的空拍让钢琴与竖琴先响。十六小节后，近处的木管慢慢退到提琴后面。
    for b, energy in enumerate(ENERGY):
        section, i = divmod(b, 8)
        root, voices = harmony(b)
        solo = ('fl', 'solo', 'cl', 'kawai', 'vn', 'fl')[section]
        if b in (0, 1, 2, 3, 42, 45, 47):
            solo = 'flx'
        if b in (4, 5, 6, 7, 28, 29, 30, 31):
            solo = 'obn'
        if b in (20, 21, 22, 23):
            solo = 'vc'
        octave = -1 if solo in ('cl', 'vc') else 0
        if solo == 'solo' and i < 4:
            octave = -1
        if solo == 'kawai':
            # 此处完全撤去弓和鼓，钢琴带踏板说四小节悄悄话。
            for at, key, hold, _ in parse(MORNING[b]):
                p.add(b, at, 'kawai', key, hold+2.36, .126*energy, .10, .58,
                      delay=.014, jitter=.016)
        else:
            pan = {'flx':-.12, 'fl':-.12, 'obn':.13, 'cl':.08, 'solo':-.16, 'vn':-.18, 'vc':.19}[solo]
            vol = {'flx':.111, 'fl':.107, 'obn':.070, 'cl':.113, 'solo':.084, 'vn':.079, 'vc':.117}[solo]
            p.line(b, MORNING, solo, vol*energy, pan, .53, octave=octave, gate=.99,
                   grace=b in (4, 10, 40), layer=2 if section == 4 else 1,
                   from_at=3. if b == 1 else 0.)
            if b == 0:
                # 开头相邻小节的两个 E5 只换和声，长笛保持一口气，避免再吐一次音。
                first = p.events[-1]
                p.events[-1] = replace(first, length=4*UNIT, lean=.13)
        if b in (2, 3, 7, 8, 9, 10, 14, 15, 28, 29, 31, 42, 43, 46):
            # 以低音区答句补足长笛换气。第二次不照搬开头，交换和声与旋律位置。
            p.line(b, ANSWER, 'vc' if b < 16 else 'cl', .043*energy, .33, .54,
                   octave=-1 if b in (8, 9, 10) else 0, delay=.032)
        if section == 2 and i in (1, 3, 4, 5, 6):
            p.line(b, ANSWER, 'fl', .042*energy, -.32, .58,
                   octave=1 if i in (1, 3, 4, 6) else 0, delay=.027)
        if section == 4:
            p.line(b, ANSWER, 'hn', .051*energy, .23, .48, octave=-1, delay=.034)
            if i in (1, 3, 4, 5, 7):
                p.line(b, MORNING, 'fl', .036*energy, -.04, .49, from_at=2., delay=.044)
        if b not in (0, 1, 16, 24, 25, 26, 27, 47):
            strength = (.030, .037, .026, .030, .048, .03)[section]*energy
            bow_chord(p, b, strength, swell=.51 if i in (1, 3, 5, 6) else -.11,
                      seats=(1, 2) if solo == 'vc' or b == 2 else (0, 1, 2))
        if section == 4 or b in (6, 11, 12, 13, 14, 22, 29, 30, 42, 43, 44):
            p.add(b, 0, 'db', root[0], 7.46, .051*energy, .17, .39, lean=.34)
        # 竖琴和钢琴交替承担分解和弦，降低踏板跨和弦的混浊。
        if section in (0, 2, 5):
            ripple(p, b, i + 3*section, .058*energy, sparse=i in (0, 2, 5, 7))
        elif section == 3 and i < 4:
            p.add(b, 0, 'harp', root[1], 6.7, .063*energy, -.31, .6)
            if i in (0, 2):
                sweep(p, b, 4.1, .043*energy, -.29, (2, 3, 4, 5), .79)
        else:
            ripple(p, b, i + 3*section, .052*energy, 'piano', .16, sparse=section != 4)
        if b not in (25, 26):
            p.add(b, 0, 'piano', root[0], 7.52, .079*energy, .07, .44, delay=.013)
        if i in (0, 2, 4, 5, 7) and not 24 <= b <= 27:
            for j, at in enumerate((2.96, 4.12)):
                p.add(b, at, 'kawai' if section in (0, 2, 5) else 'harp',
                      harmony(b, j)[0][j+3]+12, 4.2, (.049-.01*j)*energy, .31, .53)
        if b == 0:
            sweep(p, b, .045, .098, -.38, (8, 9, 10, 11), .47)
        if b in (7, 15, 23, 31, 39):
            sweep(p, b, 4.75, .088, -.41, (3, 4, 5, 10, 11), .61)
        if b in (0, 6, 8, 15, 23, 28, 32, 40, 46):
            p.add(b, 0 if i != 6 else 4, 'chime', root[4]+12, 6., .024*energy, .34, .66)
    # 湖风只擦过两次金属风铃。尾音与弦乐的吸气一起回到主句。
    for b in (6, 30):
        p.add(b, 2.6, 'wind', 0, 13.15, .0064, -.51, .62)
    return p.events


def path():
    """三条跑道共用这一次演奏。相邻区域交接时低音的相位、鼓皮的余响也完全相同。"""
    p = Part('行旅 · 巡风的脚步')
    for b, e in enumerate(ENERGY):
        _, i = divmod(b, 8)
        bass, closing = harmony(b)[0], harmony(b, 1)[0]
        quiet = b in (15, 25, 26, 27, 47)
        # 低音提琴用手指拨出舞步。大提琴在第三拍奏五度，末拍偶尔轻轻接回下一小节。
        p.add(b, 0., 'dbp', bass[0], 3.31, .124*e, .07, .25,
              layer=3 if i in (0, 4, 6) else 1, jitter=.004)
        third = closing[0] if '/' in CHANGES[b] else bass[1]
        p.add(b, 4., 'vcp', third, 2.66, .081*e, .18, .31, layer=2, jitter=.005)
        if i in (1, 4, 6):
            p.add(b, 7., 'vcp', closing[0]+12, .92, .049*e, .19, .29)
        if i in (1, 2, 5) and not quiet:
            p.add(b, .03, 'vc', bass[0], 3.61, .029*e, .13, .39, linked=True)
        # 每条旋律都能接到的重音。乐句末的竖琴拾起共同动机，轻轻送入新段。
        for at, key, hold, _ in parse(ROAD[b]):
            if at in (0., 4.) or (i in (3, 7) and at >= 5.):
                p.add(b, at, 'harp', key-12 if i != 7 else key, min(3.86, hold+2.1),
                      .039*e, -.17, .37)
        if not quiet:
            p.beats(b, 'frame', [(0, 1., 2.46), (4, .7, 1.95)], .064*e, -.06, .27, layer=2)
        if i not in (3, 7):
            p.beats(b, 'sand', [(j+.02, .86 if j in (3, 7) else 1., .91)
                                 for j in (1, 3, 5, 7)], .0046*e, .29, .25)
        if i in (0, 4):
            p.add(b, .04, 'chime', bass[5]+12, 5.85, .016*e, .29, .54)
        if i == 7 and b != 15:
            p.add(b, 7.97, 'cym', 0, 5.21, (.009 if b == 47 else .016)*e, -.31, .49)
    return p.events


def town():
    p = Part('街角乐队', .017)
    # 一边是广场的竖笛，一边是小提琴手。二人交换领奏，在第五段合上弦乐队。
    for b, e in enumerate(ENERGY):
        section, i = divmod(b, 8)
        kind = ('rec', 'solo', 'cl', 'solo', 'vn', 'rec')[section]
        if b in (3, 7, 12, 13, 14, 15, 43, 47):
            kind = 'solo' if section != 1 else 'rec'
        register = -1 if kind in ('solo', 'cl', 'vn') and section != 3 else 0
        bow = {'solo':'solos', 'rec':'recs', 'cl':'cls', 'vn':'vns'}[kind]
        level = {'solo':.088, 'rec':.092, 'cl':.114, 'vn':.096}[kind]
        voice = 'recv' if kind == 'rec' and i in (0, 4, 6) else kind
        p.line(b, MARKET, voice, level*e, .135 if kind in ('rec', 'cl') else -.15,
               .412, octave=register, gate=.951, short=None if kind == 'solo' and i in (3, 7) else bow,
               layer=2 if kind == 'vn' else 1,
               grace=b in (8, 20, 32, 44), delay=.005)
        if b not in (0, 8, 16, 17, 24, 25, 26, 27, 40):
            # 中声部的短弓和巴松不跟主旋律挤在一起，分别回答句尾的长音。
            counter = 'va' if kind == 'rec' else 'bn'
            p.line(b, ANSWER, counter, .043*e, -.31 if counter == 'va' else .33,
                   .39, octave=0 if counter == 'va' else -1, gate=.85,
                   short='vas' if counter == 'va' else 'bns', delay=.023)
        if section == 4 or (section == 5 and i in (2, 4, 5)):
            p.line(b, MARKET, 'fl', .039*e, .14, .35, gate=.883, from_at=2.,
                   short='fls', delay=.026)
        if section in (1, 4) or i > 4:
            bow_chord(p, b, .029*e, swell=.42, seats=(0, 1) if section == 4 else (0, 1, 2))
        elif section in (0, 5) or i in (2, 4):
            bow_chord(p, b, .023*e, swell=.54, seats=(0, 2))
        if section in (0, 5) and i in (0, 1, 2, 4, 5):
            p.line(b, MARKET, 'solo', .035*e, -.28, .47, octave=-1, gate=.968,
                   delay=.019, until=5. if i == 2 else 8.)
        if b in (25, 26):
            ripple(p, b, i, .068*e, 'folk', -.34, sparse=True)
            continue
        # 三弦拨弦琴回扫，错开十余毫秒，让每根弦的触弦声都能听清。
        for j, at in enumerate((1., 3., 5., 7.) if i not in (3, 7) else (1., 5.)):
            chord = harmony(b, at >= 4)[0]
            order = (2, 3) if j % 2 == 0 else (4, 3)
            for k, index in enumerate(order):
                p.add(b, at, 'strum', chord[index]+12, 1.41 if not j%2 else .93,
                      (.022 if not j%2 else .014)*e, -.34, .25, delay=.015*k)
        # 中提琴与小提琴的轻短和弦。用一次留白替代每拍都填满的扫弦。
        hits = ((2., 6.), (2., 5.5, 7.), (2., 5., 6.5), (2., 6.))[i % 4]
        for at in hits:
            chord = harmony(b, at >= 4)[0]
            for j, index in enumerate((2, 3, 4) if at < 4. else (5, 4, 3)):
                key = chord[index]
                seat = 'va' if key < 55 else 'vn'
                art = 's' if section in (1, 4, 5) and at != 7. else 'p'
                p.add(b, at, seat+art, key, 1.18, .030*e*(1.-.11*j), .32-.14*j, .35,
                      delay=.012*j, layer=2 if at in (2., 6.) else 1)
        if i not in (3, 7):
            ripple(p, b, b+section*2, .038*e, 'folk', .35, sparse=section != 4)
        if b in (0, 9, 14, 30, 32, 36, 40, 46):
            sweep(p, b, .03, .059*e, .22, (9, 10, 11), .95, 'harp')
        p.beats(b, 'tap', [(2., .84, 1.36), (6., 1., 1.41)], .033*e, .18, layer=2)
        if i not in (3, 7):
            strikes = [(5.96, 1., 1.36)]
            if i in (0, 2, 4):
                strikes.insert(0, (1.94, .75, 1.15))
            p.beats(b, 'tamb', strikes, .013*e, -.37)
        else:
            p.beats(b, 'damp', [(4.99, .68, 1.2), (6., .84, 1.), (7.48, .65, .83)],
                    .034*e, -.2, layer=2)
        if i in (0, 3, 4, 7):
            p.beats(b, 'wood', [(3.08, .86, .61), (3.55, .58, .48)], .015*e, .38)
        if section in (1, 4, 5) and i in (1, 2, 5, 6):
            p.beats(b, 'shake', [(.99, .69, .86), (4.99, .64, .83)], .013*e, .29)
    return p.events


def grove():
    p = Part('树荫下的泉水', .007)
    for b, e in enumerate(ENERGY):
        section, i = divmod(b, 8)
        # 长笛站在左岸。中段木管位置改变，远处的应答总从另一侧传来。
        solo = ('fln', 'cl', 'fl', 'tenv', 'ob', 'fln')[section]
        if section == 3 and i < 4:
            solo = 'cl'
        if section == 5 or (section == 0 and i in (3, 5, 7)):
            solo = 'fl'
        if b in (0, 3, 16, 22, 42):
            solo = 'flx'
        if b in (12, 13, 14, 15, 36, 37, 38, 39):
            solo = 'solo'
        position = -.21 if solo in ('fl', 'flx', 'fln', 'tenv', 'solo') else .19
        lower = solo in ('cl', 'solo')
        weight = {'flx':.107, 'fln':.109, 'fl':.104, 'cl':.115, 'tenv':.082,
                  'ob':.072, 'solo':.071}[solo]
        p.line(b, CANOPY, solo, weight*e, position, .57, octave=-1 if lower else 0,
               gate=.986, grace=b in (6, 21, 34, 46), delay=-.008)
        if i in (2, 3, 5, 6, 7) or section in (2, 4):
            # 一问一答用同一份对旋律，留下啁啾声与泉水的缝隙。
            answering = 'fln' if lower else 'cl'
            if section == 4 and not lower:
                answering = 'va'
            p.line(b, ANSWER, answering, .046*e, -.31 if position > 0. else .32,
                   .54, octave=1 if lower else 0, gate=.942, delay=.039)
        if i in (1, 4) and section != 4:
            # 很短的上行回音由高音木笛实吹。转弯时让半音级进顺应 D 大调。
            top = harmony(b, 1)[0][4]+24
            low = top-(1 if top % 12 in (2, 7) else 2)
            for j, at in enumerate((5.69, 5.99, 6.37)):
                p.add(b, at, 'pips', (top, low, top)[j], (.27, .23, .53)[j],
                      (.029-.003*j)*e, .59 if i == 1 else -.57, .76,
                      jitter=.009)
        if b not in (0, 15, 16, 25, 26, 27, 47):
            bow_chord(p, b, (.035 if section in (1, 2, 4) else .026)*e,
                      swell=.54 if i in (1, 2, 4, 6) else -.27, start=.61 if i == 3 else 0.)
        if section in (2, 4) and i in (0, 2, 3, 5, 6):
            p.add(b, 0, 'db', harmony(b)[0][0], 7.35, .041*e, .12, .39, lean=.23)
        if section == 3 and i in (1, 2, 3):
            # 半程停一下，钢琴和泛音钟在树影里交替出现，再把拍点让给弦乐。
            for j, at in enumerate((0., 2.48, 4., 5.5)):
                p.add(b, at, 'kawai', harmony(b, at >= 4)[0][(1, 4, 2, 3)[j]]+12,
                      5.33, (.074-.007*j)*e, -.28+.15*j, .54)
        else:
            ripple(p, b, i*3+section, .064*e, 'harp', .31, sparse=i in (2, 6, 7))
        if i in (0, 1, 3, 5, 6, 7):
            sweep(p, b, 4.03, .061*e, -.38, (8, 9, 10, 11), 2./3.,
                  'folk' if section % 2 else 'harp')
        if i in (0, 2, 6):
            for j, at in enumerate((.03, 2.94)):
                p.add(b, at, 'chime', harmony(b)[0][(3, 5)[j]]+12, 4.1,
                      (.026-.007*j)*e, -.32+.67*j, .64)
        if i in (3, 7):
            p.add(b, 5.34, 'glock', harmony(b, 1)[0][4]+24, 3.55,
                  .016*e, -.44, .72)
        if i in (2, 5, 6):
            p.add(b, 6.32, 'vnp', harmony(b, 1)[0][4], 1.22, .035*e, .36, .45)
        p.beats(b, 'wood', [(2., .84, .75), (3.5, .48, .55), (6.02, 1., .83)],
                .017*e, -.42, .49)
        if section in (1, 3, 4) and i not in (3, 7):
            p.beats(b, 'sand', [(1.32, .6, .91), (3.34, .82, .81),
                                (5.37, .83, .78), (7.32, .65, .72)], .006*e, -.32, .43)
    for b in (13, 37):
        p.add(b, 4.1, 'wind', 0, 10.34, .0057, .61, .72)
    return p.events


def belfry():
    p = Part('风蚀的钟楼')
    for b, e in enumerate(ENERGY):
        section, i = divmod(b, 8)
        seq, voices = harmony(b)
        root = seq[0]
        # 圆号守在中低音域，第二组弦乐隔一个八度接它的后半句。
        # 低声部取同一动机的另一个音区，跨区时仍可直接叠合。
        lead = ('hn', 'vn', 'vc', 'hn', 'vn', 'hn')[section]
        main = {'hn':.125, 'vn':.102, 'vc':.111}[lead]*e
        # 展开段把主线交给上方的小提琴，低两个八度的圆号仍接住原来的动机。
        register = -2 if lead == 'hn' else 0 if section == 4 else -1
        p.line(b, TOWER, lead, main*(.82 if section == 4 else 1.), -.11 if lead != 'vc' else .22, .51,
               octave=register, layer=2 if section != 3 else 1,
               delay=.013, gate=.982)
        if lead == 'hn':
            if b not in (25, 26, 27):
                p.line(b, TOWER, 'vn', .058*e, -.28, .54, octave=-1,
                       from_at=0. if section == 5 or i in (0, 4, 6) else 3., delay=.041)
            if i in (1, 3, 6, 7):
                p.line(b, ANSWER, 'obn', .041*e, .28, .54, delay=.032)
        elif section == 4:
            p.line(b, TOWER, 'hn', .072*e, .23, .49, octave=-2, layer=2, delay=.015)
            p.line(b, ANSWER, 'obn', .036*e, .29, .52, from_at=2.)
        else:
            p.line(b, ANSWER, 'hn', .059*e, .25, .55, octave=-1, delay=.023)
        if i in (0, 4, 6) or b in (23, 31, 47):
            # 管钟的次泛音很长，弱拍不复击，空出高频给游戏中的琉璃与委托声。
            p.add(b, .03, 'bell', root+24, 9.46, .065*e, -.34, .68, delay=.028)
            if i == 6:
                p.add(b, 4., 'bell', seq[1]+24, 5.21, .032*e, .38, .61)
        if b in (6, 30, 38):
            p.add(b, 3.71, 'swell', 0, 12.38, .0135, -.45, .61)
        if b in (16, 17, 19, 20, 23, 24, 25, 26, 27, 29, 30):
            # 石拱下的八尺管风琴，保留五度，第三音让给独奏声部。
            for j, index in enumerate((0, 1)):
                p.add(b, .08, 'organ', seq[index], 7.91, (.045-.012*j)*e,
                      -.29+.55*j, .69, lean=.46, delay=.028*j)
        if b not in (25, 26):
            bow_chord(p, b, (.033 if section == 2 else .038)*e, swell=.46,
                      seats=(1, 2) if lead == 'vc' else (0, 1, 2),
                      strong=section in (4, 5) and i > 2)
        if i in (1, 5, 6, 7) and section != 2:
            p.add(b, 3.88, 'vnt', harmony(b, 1)[1][2]+12, 3.81, .025*e, -.44, .54,
                  lean=.94)
        if section in (1, 4) or i in (0, 5):
            ripple(p, b, i+5, .039*e, 'harp', .31, sparse=True)
        if b in (25, 26, 27):
            continue
        # 前景是三、三、二，低音弦的切分与鼓点错开。第八小节回到四拍准备下一句。
        end = i in (3, 7)
        heavy = section in (0, 3, 4, 5)
        for j, at in enumerate((0., 1.5, 3., 4., 5.5, 7.)):
            chord = harmony(b, at >= 4)[0]
            pitch = chord[(2, 1, 3, 2, 4, 3)[j]]
            kind = 'vcs' if pitch < 51 else 'vas' if pitch < 60 else 'vns'
            level = .061 if j % 3 == 0 else .042
            p.add(b, at, kind, pitch, 1.21, level*e, .33 if j % 2 else -.26, .39,
                  layer=2 if j in (0, 2) and heavy else 1)
        accents = (0., 4., 7.) if end else (0., 3., 6.)
        for j, at in enumerate(accents):
            chord = harmony(b, at >= 4)[0]
            key = chord[0] if j != 1 else chord[1]
            p.add(b, at, 'dbs', key, 1.39, (.061-.005*j)*e, .10, .33, delay=-.016)
            # 真实定音鼓只在附近音域内变调。把过低的低音移到上一个八度。
            kettle = key+12 if key < 39 else key
            p.add(b, at, 'timp', kettle, (2.81, 1.92, 1.85)[j],
                  (.088 if heavy else .058)*e*(1.-.094*j), -.16, .40,
                  layer=3 if heavy and j == 0 else 1)
        if heavy:
            p.beats(b, 'bd', [(0., 1., 4.6), (6., .71, 2.55)], .065*e, .06, .36, 3)
            p.beats(b, 'tap', [(2.66, .69, .87), (3.03, 1., 1.18), (6.05, .88, 1.67)],
                    .041*e, .31, .39, 3)
        if i in (2, 4, 6) and section != 2:
            p.beats(b, 'drum', [(2.9, .63, 1.01), (6., .84, 1.23)], .024*e, -.31, .34)
        if end and section != 2:
            key = harmony(b, 1)[0][0]
            p.add(b, 5.1, 'troll', key+12 if key < 39 else key, 2.75,
                  .054*e, -.27, .39, layer=3)
            p.beats(b, 'cym', [(7.95, 1., 6.53)], .017*e, .32, .53, 2)
    return p.events

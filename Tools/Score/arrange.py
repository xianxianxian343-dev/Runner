"""把分谱配给不同乐器。所有跑道共用同一组基础声部，彼此可以在任意采样点淡入交接。"""

from dataclasses import dataclass
from math import sin, pi
from random import Random
from zlib import crc32

from score import ANSWER, BARS, CANOPY, CHANGES, ENERGY, MARKET, MORNING, ROAD, TOWER, UNIT, harmony, note, parse


@dataclass(frozen=True)
class Event:
    start: float    # 秒，可略早于零；混音时回绕到末尾
    kind: str
    midi: int
    length: float
    level: float
    pan: float
    reverb: float
    seed: int
    linked: bool


class Book:
    """时间单位同谱面。演奏偏差以秒为单位单独叠加，不改小节总长。"""

    def __init__(self, name):
        self.rows = []
        self.swing = .021 if name == '街角乐队' else .009 if name == '树荫下的泉水' else .0
        self.rng = Random(crc32(name.encode('utf8')))

    def add(self, bar, at, kind, nt, hold, level, pan=0., room=.25, late=0., jitter=.008, linked=False):
        pitch = note(nt) if isinstance(nt, str) else nt
        offset = self.rng.triangular(-jitter, jitter) + late
        # 跨小节的流动呼吸，所有跑道用相同的位移曲线，强拍回到网格。
        drift = .010 * sin(2*pi*((bar*8+at) % 8)/8.) + self.swing * sin(pi*at*.5)**2
        when = (bar*8 + at)*UNIT + drift + offset
        strength = level * self.rng.uniform(.934, 1.055)
        seed = self.rng.randrange(2**31)
        self.rows.append(Event(when, kind, pitch, hold*UNIT, strength, pan, room, seed, linked))

    def line(self, bar, spec, kind, level, pan, room, octave=0, shift=0., legato=.91,
             lift_first=False, offset=0.):
        """连音提前换气，句中使用轻微渐强。重音偏向长音，装饰短音略收。"""
        link = False
        for at, p, length, mark in parse(spec[bar]):
            pitch = p + 12*octave
            strong = 1.09 if mark == '!' else .92 if length < 1.35 else 1.
            pulse = (1.05 if at == 0 else 1.01 if at == 4 else .97)
            gain = level * strong * pulse * (.94 + .08*sin(pi*at/8))
            if pitch >= 78:
                gain *= .9
            ratio = .56 if mark == '.' else 1.02 if mark == '~' else legato
            nudge = -.013 if link else .001
            if lift_first and at == 0 and length >= 2:
                # 木管在强拍前轻轻倚向相邻音。倚音不延长当前小节。
                neighbor = pitch - (1 if pitch % 12 in (2, 7) else 2)
                self.add(bar, at-.22, kind, neighbor, .2, gain*.60, pan, room, late=offset)
                link = True
            # 轻重音不只改变力度。慢句会在句尾稍稍放宽，急奏弱音先离弦。
            ratio *= self.rng.uniform(.91, 1.035) if mark != '~' else 1.
            self.add(bar, at+shift, kind, pitch, length*ratio, gain, pan, room,
                     late=nudge+offset+.009*sin(at*1.5+bar), jitter=.014, linked=link)
            link = mark == '~'

    def pulse(self, bar, kind, rhythm, gain, pan=.0, room=.16):
        for at, level, hold in rhythm:
            self.add(bar, at, kind, 0, hold, level*gain, pan, room, jitter=.010)


def strings(book, bar, level, wide=.36, kind='strings', duration=1., room=.34):
    """分声部拉奏。换半小节和弦时，同音保持，变化音单独换弓。"""
    left, right = harmony(bar)[1], harmony(bar, 1)[1]
    for i, (a, b) in enumerate(zip(left, right)):
        pan = (wide, -.11, -wide)[i]
        gain = level * (.91, 1., .84)[i]
        if a == b:
            book.add(bar, 0, kind, a, 7.81*duration, gain, pan, room, late=-.061+.015*i, linked=True)
        else:
            book.add(bar, 0, kind, a, 3.79*duration, gain, pan, room, late=-.055+.01*i)
            book.add(bar, 4, kind, b, 3.86*duration, gain*.98, pan, room, late=-.032, linked=True)


# 竖琴的触弦次序与落点。每组一个小节，数字是当前和弦开放排列中的弦序。
HARP = (
    ((0,1), (1,2), (2,4), (3,5), (4,3), (5,2), (6,4), (7,3)),
    ((0,1), (1.5,3), (2,4), (3,2), (4,3), (5,5), (6.5,4), (7,2)),
    ((0,1), (1,3), (2,5), (3,4), (4.5,2), (5,3), (6,4), (7,5)),
    ((0,1), (2,3), (3,4), (5,2), (6,4), (7,5)),
    ((0,2), (.55,4), (1,5), (2.5,3), (4,2), (5,3), (6,5)),
    ((0,1), (2,4), (3.5,3), (4,1), (5.5,2), (6,3), (7,4)),
    ((0,1), (1,3), (2,2), (2.52,4), (3,5), (4,4), (5,3), (6,2), (7,3)),
    ((0,1), (1,2), (2,5), (4,2), (5,3), (5.5,4), (6,5)),
)


def strings_of_harp(book, bar, gain, pattern, kind='harp', pan=-.29, relaxed=False):
    for i, (at, index) in enumerate(HARP[pattern]):
        notes, _ = harmony(bar, at >= 4)
        p = notes[index]
        if relaxed and i % 3 == 2 and pattern not in (2, 6):
            continue
        duration = 5.6 if kind == 'harp' else 2.4
        if '/' in CHANGES[bar] and at < 4:
            duration = min(duration, 4.2-at)
        weight = 1.15 if at in (0,4) else .81 if i % 2 else 1.
        book.add(bar, at, kind, p, duration, gain*weight, pan+(index-3)*.055, .30)


def chimes(book, bar, figure, kind, gain, pan, room=.45):
    for j, (at, key, octave) in enumerate(figure):
        p = harmony(bar, at >= 4)[0][key] + octave*12
        book.add(bar, at, kind, p, 5.8, gain*(1.-j*.12), pan-.08*j, room, late=.011)


def morning():
    sheet = Book('清晨窗前的风')
    ripple = Book('窗前的水光')
    # 两岸错开的风声接起句间停顿。第一阵从最后一个小节起，跨过循环接点。
    for j, bar in enumerate((47, 6, 13, 21, 24, 30, 38, 42)):
        side = -.60 if j%2 else .60
        ripple.add(bar, .7, 'gust', 0, 14.3, .023, side, .44)
        ripple.add(bar, 4.9, 'gust', 0, 12.7, .017, -side, .44)
        if j in (0,2,3,5,7):
            # 水光只出现在转句处，延迟数十毫秒的高泛音给柔和琴音勾边。
            target = (bar + 1) % BARS
            for i, at in enumerate((.32, 1.11, 1.75)):
                p = harmony(target)[0][(1,2,4)[i]] + 24
                ripple.add(target, at, 'chime', p, 5.3, .033-.003*i, side*.6-i*.09, .80)
    for bar in range(BARS):
        part, local = divmod(bar, 8)
        eng = ENERGY[bar]
        bass, chord = harmony(bar)
        # 先让近处听清单支木管与手拨琴弦，第三乐句以低音簧管作远处的回话。
        main = ('flute', 'flute', 'reed', 'flute', 'flute', 'flute')[part]
        octave = (0, -1, -1, -1, 0, 0)[part]
        if bar in (4, 5, 6, 7, 36, 37, 38, 39):
            octave = -1
        sheet.line(bar, MORNING, main, .169*eng, -.07, .54, octave,
                   legato=.992, lift_first=bar in (4, 10, 32, 40))
        if part in (1, 4) or local in (2, 4, 7):
            sheet.line(bar, ANSWER, 'cello' if part < 4 else 'strings', .058*eng, .30, .46,
                       -1 if octave < 0 else 0, legato=.96, offset=.026)
        strings_of_harp(sheet, bar, (.114 if local in (0,3,7) else .133)*eng,
                        (local + part*3) % 8, pan=-.42, relaxed=part in (0,2,3,5))
        root_level = .054 if bar in (0,1,7,24,25,26,27,47) else .113
        sheet.add(bar, 0, 'bass', bass[0], 7.2, root_level*eng, .08, .31, late=.017)
        if local not in (3, 7) or '/' in CHANGES[bar]:
            b = harmony(bar, 1)[0]
            sheet.add(bar, 4, 'harp', b[0] if '/' in CHANGES[bar] else b[1], 3.6, .092*eng, .21, .44)
        if local in (0,2,4,5,7):
            # 钢弦回声不跟随长笛齐奏，落在相邻音之间的空拍上。
            chimes(sheet, bar, [(2.96, 3, 1), (4.1, 4, 1)], 'harp', .079*eng, .43, .49)
        if bar == 0:
            for i, key in enumerate(('D4','F#4','A4','D5')):
                sheet.add(bar, .04+.47*i, 'harp', key, 6., .119-.008*i, -.30+.19*i, .55)
        if bar not in (0, 1, 16, 25, 26, 47):
            strings(sheet, bar, (.031, .044, .028, .030, .053, .033)[part]*eng, wide=.49, room=.53)
        if local in (0,3,6):
            chimes(sheet, bar, [(0 if local == 0 else 5, 4, 1)], 'chime', .069*eng, .36, .51)
        if bar in (7, 15, 23, 31, 39):
            chimes(sheet, bar, [(4.87, 2, 1), (5.55, 3, 1), (6.18, 4, 1), (7.04, 5, 1)], 'harp', .096, .36)
        if bar in (7, 23, 31, 39):
            sheet.add(bar, 2, 'swell', 0, 6.4, .057, .29, .37)
        if part in (1, 4):
            sheet.pulse(bar, 'brush', [(2, .7, 1.3), (6,.95,1.3)], .034*eng, .35, .45)
    return sheet.rows + ripple.rows


def road_core():
    # 这里的乐器在三首跑道曲中逐采样对齐。音区变化只发生在句子的开头。
    book = Book('同一段向前的风')
    for bar in range(BARS):
        part, local = divmod(bar, 8)
        eng = ENERGY[bar]
        bass = harmony(bar)[0]
        coda = harmony(bar, 1)[0]
        # 留下共同的主题重音与弱起，不用整段齐奏覆盖各地独奏。
        for at, p, length, accent in parse(ROAD[bar]):
            if at in (0., 4.) or (local in (3,7) and at >= 5.):
                timbre = 'harp' if local != 7 else 'flute'
                book.add(bar, at, timbre, p-12 if part != 4 else p,
                         2.92 if timbre == 'harp' else length*.88, .093*eng, -.06, .29)
        if local in (1, 2, 5):
            book.add(bar, .018, 'cello', bass[0], 3.63, .049*eng, .15, .25, linked=True)
        book.add(bar, 0, 'bass', bass[0], 3.5, .234*eng, 0., .12, jitter=.004)
        middle = coda[0] if '/' in CHANGES[bar] else bass[1]
        book.add(bar, 4, 'pizz', middle, 2.55, .164*eng, .11, .14, jitter=.005)
        if local in (1, 4, 6):
            book.add(bar, 7, 'pizz', bass[0]+12, .83, .098*eng, -.07, .20)
        if bar not in (15, 25, 26, 27, 47):
            book.pulse(bar, 'skin', [(0, 1., 2.3), (4, .74, 2.15)], .137*eng)
        if bar % 4 == 3:
            book.pulse(bar, 'twig', [(5.5,.68,.43), (6.,.8,.57)], .052, .23, .26)
        if local not in (3, 7):
            for at in (1,3,5,7):
                book.add(bar, at+.017, 'rain', 0, .86, .043*eng, .27, .13)
        if bar in (7, 15, 23, 31, 39, 47):
            book.add(bar, 4, 'swell', 0, 4.6, .076*eng, -.18, .34)
        if local in (0, 4):
            chimes(book, bar, [(.05, 5, 1)], 'chime', .059, .30)
    return book.rows


def town():
    sheet = Book('街角乐队')
    taps = Book('广场上的脚步')
    # 小提琴应答竖笛，鲁特琴在弱拍回扫。每个新段落改变一次拨弦顺序。
    for bar in range(BARS):
        part, local = divmod(bar, 8)
        eng = ENERGY[bar]
        lead = ('whistle', 'fiddle', 'reed', 'fiddle', 'fiddle', 'whistle')[part]
        reg = (0, -1, -1, 0, -1, 0)[part]
        if local in (3, 7) and part in (3,5):
            lead, reg = 'fiddle', -1
        sheet.line(bar, MARKET, lead, (.140 if reg == 0 else .171)*eng, .13, .30, reg, legato=.876,
                   offset=.008, lift_first=bar in (8,20,32,44))
        if bar not in (0,1,8,16,17,24,25,26,27,40,41):
            sheet.line(bar, ANSWER, 'fiddle' if part in (0,3,5) else 'cello', .064*eng, -.31, .25,
                       -1 if part in (1,2,4) else 0, legato=.84, offset=.025)
        if part in (1, 4) or local > 4:
            strings(sheet, bar, .036*eng)
        strings_of_harp(sheet, bar, .145*eng, (bar + 2*part) % 8, 'lute', -.32)
        hits = ((2., 6.), (2., 5.5, 7.), (1., 3.5, 6.), (2., 6.))[local % 4]
        for at in hits:
            chord = harmony(bar, at >= 4)[0]
            order = (2,3,4) if at < 4 else (5,4,3)
            if at == 7.:
                order = (2,4)
            for i, key in enumerate(order):
                sheet.add(bar, at, 'pizz', chord[key], 1.02, .081*eng*(1-.095*i), .31, .23,
                          late=.013*i, jitter=.006)
        # 回扫时拨起较高的两根复弦，形成市集特有的跳拍。
        for j, at in enumerate((1., 3., 5., 7.) if local not in (3,7) else (1., 5.)):
            chord = harmony(bar, at>=4)[0]
            order = (2,3) if j%2 == 0 else (4,3)
            for k, key in enumerate(order):
                p = chord[key]+12
                sheet.add(bar, at, 'lute', p, .74 if j%2 else 1.2, (.057 if j%2 else .094)*eng,
                          .26, .17, late=.014*k)
        if bar not in (25,26):
            # 市集的小铃鼓先摆，脚跟跟上第二、第四拍。句间有另一组脚步和鼓刷回应。
            sheet.pulse(bar, 'brush', [(2,.9,1.3), (6,1.,1.4)], .086*eng, .22)
            sheet.pulse(bar, 'heel', [(2.,.81,.67), (6.,.94,.66)], .122*eng, .19)
            if local not in (3,7):
                sheet.pulse(bar, 'jingle', [(1.96,.81,1.42), (5.95,1.,1.34)], .110*eng, -.33)
            if local in (0,3,4,7):
                taps.pulse(bar, 'heel', [(3.1,.66,.54),(3.55,.52,.48)], .108*eng, -.27, .23)
            if local in (1,5,6):
                taps.pulse(bar, 'brush', [(3.52,.54,.8), (6.55,.49,.8)], .105*eng, -.31, .31)
            if part in (0,1,4,5) and local not in (3,7):
                taps.pulse(bar, 'jingle', [(1.04,.44,.77), (5.04,.54,.82)], .093*eng, .45, .19)
                if local in (1,2,5):
                    taps.pulse(bar, 'frame', [(2.05,.55,.98),(6.05,.70,1.03)], .121*eng, -.16, .16)
        if local in (3,7):
            sheet.pulse(bar, 'skin', [(5,.53,1.3),(6.,.67,1.6),(7.5,.42,1.1)], .115*eng, -.17)
        if bar in (0, 9, 14, 30, 32, 36, 40, 46):
            chimes(sheet, bar, [(0,3,1),(1,4,1),(2,5,1)], 'dulcimer', .092*eng, .32)
    return sheet.rows + taps.rows


def grove():
    sheet = Book('树荫下的泉水')
    # 竖琴高低交错，拍内偶尔分成三份，低木管与钢片琴之间留下可听见的空隙。
    for bar in range(BARS):
        part, local = divmod(bar, 8)
        eng = ENERGY[bar]
        main = ('flute', 'reed', 'flute', 'reed', 'reed', 'flute')[part]
        reg = (0, -1, 0, -1, -1, 0)[part]
        sheet.line(bar, CANOPY, main, .166*eng, -.16, .47, reg,
                   legato=.992, lift_first=bar in (6, 21, 34, 46), offset=-.006)
        if local in (1, 4) and part != 4:
            # 雀鸣由三颗短促的和弦内音组成，左右交替，不需要录音素材。
            upper = harmony(bar, 1)[0][4] + 24
            for j, step in enumerate((.0,.31,.68)):
                p = upper + (0,-2,0)[j]
                sheet.add(bar, 5.71+step, 'whistle', p, (.25,.21,.43)[j], (.052-.005*j)*eng,
                          .49 if local == 1 else -.49, .61, jitter=.016, linked=True)
        if local in (2,3,5,6,7) or part in (2, 4):
            sheet.line(bar, ANSWER, 'reed' if reg == 0 else 'flute', .064*eng, .31, .37,
                       -1 if reg == 0 else 0, legato=.96, offset=.036)
        if bar not in (0, 1, 15, 16, 25, 26, 47):
            strings(sheet, bar, .042*eng, .43, room=.42)
        strings_of_harp(sheet, bar, .155*eng, (3*local+part) % 8, pan=.31)
        if local in (0,1,3,5,6,7):
            j = ((4.,2,1), (4.+2/3,3,1), (5.+1/3,4,1), (6.,5,1))
            chimes(sheet, bar, j, 'harp', .118*eng, -.22, .49)
        if local in (0,2,6):
            chimes(sheet, bar, [(0.,3,1),(2.94,5,1)], 'chime', .086*eng, -.27, .51)
        sheet.pulse(bar, 'twig', [(2.,1.,.72), (3.5,.58,.55), (6.,.9,.6)], .096*eng, -.33, .42)
        if local not in (3,7):
            sheet.pulse(bar, 'brush', [(2.,.81,1.), (6.,1.,1.1)], .055*eng, .18, .32)
        if part in (1, 3, 4) and local not in (3, 7):
            sheet.pulse(bar, 'rain', [(1.+1/3,.65,.89),(3.+1/3,.7,.83),(5.+1/3,.81,.78),(7.+1/3,.69,.78)],
                        .054*eng, -.27, .32)
        if bar in (6, 14, 22, 30, 38, 46):
            sheet.add(bar, 4, 'swell', 0, 5.8, .091, .32, .44)
    return sheet.rows


def belfry():
    sheet = Book('风蚀的钟楼')
    echo = Book('钟塔的鼓手')
    for bar in range(BARS):
        part, local = divmod(bar, 8)
        eng = ENERGY[bar]
        # 钟声在段首交棒给圆号。中部减去鼓组，让原动机在低音弦上再出现。
        kind = ('horn', 'fiddle', 'cello', 'horn', 'fiddle', 'horn')[part]
        sheet.line(bar, TOWER, kind, (.177 if kind == 'horn' else .148)*eng, .07, .41,
                   -1, legato=.98, offset=.009)
        if part in (0, 3, 5):
            # 号角换气时让短弓用同一旋律的尾声回应。避免满编制持续铺满整个循环。
            for at, p, length, mark in parse(ROAD[bar]):
                if at < 4. or local in (2, 4, 6):
                    continue
                sheet.add(bar, at, 'strings', p, length*.76, .077*eng, .30, .42, late=.018)
        if part in (1, 2, 4) or local in (1,3,6,7):
            counter = 'horn' if kind != 'horn' else 'cello'
            sheet.line(bar, ANSWER, counter, .093*eng, -.25, .36, -1,
                       legato=.94, offset=.012)
        strings(sheet, bar, (.049 if part == 2 else .057)*eng, .41, room=.39)
        if local in (0, 4, 6) or bar in (23, 31, 47):
            chord = harmony(bar)[0]
            sheet.add(bar, 0., 'bell', chord[0]+24, 8.7, .173*eng, -.23, .51, late=.024)
            if local == 6:
                sheet.add(bar, 4., 'bell', chord[1]+24, 5.8, .104*eng, .38, .49)
        if part in (1, 4) or local in (0, 5):
            strings_of_harp(sheet, bar, .112*eng, (local+5)%8, 'dulcimer', .27, relaxed=True)
        for j, at in enumerate((.0,1.5,3.,4.,5.5,7.)):
            c = harmony(bar, at >= 4)[0]
            pitch = c[(2,1,3,2,4,3)[j]]
            sheet.add(bar, at, 'pizz', pitch, 1.2, (.125 if j%3 == 0 else .09)*eng, -.33, .31)
        if part in (0,1,4) and local not in (3,7):
            for j, at in enumerate((0.,3.,6.)):
                c = harmony(bar, at >= 4)[0]
                sheet.add(bar, at, 'cello', c[(1,2,1)[j]], 1.08, (.093-.007*j)*eng,
                          -.17, .34, late=-.022)
        if bar in (25,26,27):
            continue
        # 低鼓把八分音符分成三、三、二，和城市的强反拍相区别。鼓点只在乐句收束时回到平拍。
        end = local in (3,7)
        heavy = part in (0, 3, 4, 5)
        beat = [(0.,1.,3.2), (3.,.88,2.9), (6.,.94,2.6)] if not end else [
            (0.,1.,3.2), (4.,.87,2.6), (7.,.69,1.9)]
        sheet.pulse(bar, 'tom', beat, (.225 if heavy else .165)*eng, .03, .34)
        sheet.pulse(bar, 'brush', [(3.,.72,1.4), (6.,.78,1.7)], .073*eng, -.15, .31)
        if local % 2 == 1:
            sheet.pulse(bar, 'skin', [(5.5,.50,1.4), (6.,.75,1.8), (7.25,.68,1.)], .153*eng, .25, .25)
        if heavy and not end:
            # 左右鼓轮流接力。轻轻的预击加重下一个低鼓，但不盖住号角。
            echo.pulse(bar, 'frame', [(.04,.90,1.7), (2.55,.34,.81), (3.04,1.,1.9)], .222*eng, -.31, .35)
            echo.pulse(bar, 'frame', [(5.63,.39,.81), (6.04,.97,1.7)], .217*eng, .32, .34)
        if end and part != 2:
            for j in range(6):
                echo.add(bar, 6.1+j*.337, 'frame', 0, 1.17, (.052+.021*j)*eng,
                         .27 if j%2 else -.25, .29)
        if local in (3, 7):
            sheet.pulse(bar, 'swell', [(4.,1.,4.77)], .104*eng, .22, .41)
    return sheet.rows + echo.rows


ORCHESTRATION = {'Morning': morning, 'Town': town, 'Grove': grove, 'Belfry': belfry}

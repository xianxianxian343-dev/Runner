"""委托用的四个短音。与配乐同调、同空间，但分别收尾，适合在任意一拍触发。"""

import argparse
from pathlib import Path

import numpy as np
from scipy import signal

from instruments import seconds, smooth, voice
from render import db, gain, hall, peak, save
from score import RATE, note


# 总时长、峰值上限、尾音淡出时间。频繁的命中声略轻，保证连续拾取时仍能听见音乐。
CUES = {
    'QuestStart':   (1.00, -5.3, .34),
    'QuestHit':     ( .32, -7.7, .15),
    'QuestDone':    (1.30, -4.9, .42),
    'QuestPerfect': (1.60, -4.3, .49),
}


def cue(name):
    duration, ceiling, decay = CUES[name]
    n = round(RATE*duration)
    mix = np.zeros((n, 2), dtype=np.float32)
    room = np.zeros(n, dtype=np.float32)
    rng = np.random.default_rng(31415 + list(CUES).index(name))

    def add(kind, when, key, hold, level, pan=0., send=.29):
        """单次播放的尾音只向后延续，播放完毕后归零。"""
        start = round(when*RATE)
        pitch = note(key) if key else 0
        y = voice(kind, pitch, hold, rng.integers(2**31))[:n-start] * level
        angle = (1. + pan) * np.pi/4
        mix[start:start+len(y), 0] += y*np.cos(angle)
        mix[start:start+len(y), 1] += y*np.sin(angle)
        room[start:start+len(y)] += y*send

    if name == 'QuestStart':
        # 鲁特琴先打招呼，木管接一个轻巧的反问，最后落在主和弦三音。
        add('brush', .0, None, .23, .16, -.15)
        for j, key in enumerate(('D5', 'A5', 'B5', 'F#5')):
            add('lute', (.0,.082,.175,.318)[j], key, .26, .40-.046*j, -.31+.18*j)
        add('chime', .087, 'A5', .24, .14, .18)
        add('whistle', .30, 'F#5', .31, .32, .07, .45)
        add('harp', .313, 'D4', .47, .29, -.28)
        add('harp', .339, 'A4', .47, .24, -.06)
        add('chime', .36, 'F#6', .25, .14, .33)
    elif name == 'QuestHit':
        # 短木声给出触点，空五度和弦留出干净的空隙，不会连成连续高频声。
        add('twig', .0, None, .067, .22)
        add('pizz', .001, 'D5', .14, .35, -.13)
        add('chime', .014, 'D6', .12, .31, -.15, .15)
        add('dulcimer', .048, 'A5', .146, .35, .23, .21)
        add('chime', .052, 'A5', .093, .18, .12, .17)
    elif name == 'QuestDone':
        # 完成用下行终止，短暂的上方回声留给界面动效收尾。
        add('jingle', .002, None, .31, .19, -.27)
        add('pizz', .003, 'D4', .23, .28, -.25)
        for j, key in enumerate(('A5','F#5','E5','D5')):
            at = (.0, .097, .181, .308)[j]
            add('dulcimer', at, key, .39, (.37, .30, .28, .36)[j], .22-.14*j)
            add('chime', at+.005, key, .30, .16, .17-.1*j)
        add('harp', .318, 'D3', .69, .34, -.16)
        add('harp', .352, 'A4', .55, .29, .32)
        add('harp', .387, 'F#4', .55, .23, -.31)
        add('flute', .303, 'D5', .43, .24, .14, .42)
        add('chime', .513, 'D6', .36, .17, .24, .44)
    elif name == 'QuestPerfect':
        # 完美完成让铃音与弦声同时上行，再用主音高八度作答。
        add('frame', .0, None, .35, .27, -.10)
        add('swell', .0, None, .46, .16, .23)
        for j, key in enumerate(('D5','F#5','A5','B5','D6')):
            at = (.0, .084, .164, .244, .396)[j]
            add('harp', at, key, .51, (.38, .29, .32, .25, .34)[j], -.38+.17*j)
            add('chime', at+.007, key, .31, .19, -.27+.15*j)
        add('jingle', .393, None, .44, .18, -.28)
        add('bass', .40, 'D3', .81, .37)
        add('strings', .382, 'F#4', .62, .22, -.36, .40)
        add('flute', .399, 'A5', .51, .19, .08, .38)
        add('chime', .48, 'A5', .49, .21, .24, .41)
        add('chime', .605, 'D6', .50, .18, -.16, .43)
        add('chime', .731, 'F#6', .32, .098, .32, .44)

    for side in (0,1):
        mix[:,side] += signal.oaconvolve(room, hall(side))[:n]
    mix = signal.sosfilt(signal.butter(2, 95, 'highpass', fs=RATE, output='sos'), mix, axis=0)
    t = seconds(duration)
    mix *= (smooth(t/.002) * smooth((duration-t)/decay))[:,None]
    mix *= gain(ceiling-peak(mix))
    return mix.astype(np.float32)


def render_effects(destination):
    destination.mkdir(parents=True, exist_ok=True)
    for i, name in enumerate(CUES):
        audio = save(destination/(name+'.wav'), cue(name), 2601+i)
        print(f'{name}  {len(audio)/RATE:.2f} 秒  {peak(audio):.2f} dBTP  '
              f'{db(np.sqrt(np.mean(audio**2))):.2f} dBFS RMS')


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('directory', type=Path, help='输出 WAV 文件的目录')
    render_effects(p.parse_args().directory)

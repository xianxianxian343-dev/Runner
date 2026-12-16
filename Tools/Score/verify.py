"""从磁盘回读成品，检查同步、循环边界和混音余量。可另外生成一条转场试听带。"""

import argparse
from pathlib import Path

import numpy as np
import soundfile as sf

from effects import CUES
from instruments import smooth
from render import db, loudness, peak
from score import LENGTH, RATE, TRACKS, check_score


def read(directory, name, frames):
    target = directory / (name+'.wav')
    info = sf.info(target)
    if (info.format, info.subtype, info.samplerate, info.channels, info.frames) != (
            'WAV', 'PCM_16', RATE, 2, frames):
        raise ValueError(f'{name} 的编码或样本数有误\n{info}')
    return sf.read(target, dtype='float32')[0]


def segment(wave, center, before, after):
    """从周期音频中任取一段，开头或结尾均可跨越循环接点。"""
    start = round((center-before)*RATE)
    length = round((before+after)*RATE)
    return wave[np.arange(start, start+length) % len(wave)]


def audition(tracks, destination):
    # 依次四处首尾衔接、三处跨区，再接上一轮跑道的最后一拍回到第一拍。
    destination.parent.mkdir(parents=True, exist_ok=True)
    strips = []

    def append(wave):
        edge = np.linspace(0, 1, round(.08*RATE), dtype=np.float32)[:,None]
        wave[:len(edge)] *= smooth(edge)
        wave[-len(edge):] *= smooth(1.-edge)
        strips.append(wave)
        strips.append(np.zeros((round(.20*RATE),2), dtype=np.float32))

    for name in TRACKS:
        append(segment(tracks[name], 0., 2.1, 2.1))
    for i, j, center in (('Town','Grove',12.3), ('Grove','Belfry',33.7),
                         ('Belfry','Town',70.1), ('Belfry','Town',96.0)):
        a = segment(tracks[i], center, 2.9, 2.9)
        b = segment(tracks[j], center, 2.9, 2.9)
        t = np.arange(len(a), dtype=np.float32) / RATE
        amt = smooth((t-2.)/1.8)[:,None]
        append(a*(1.-amt) + b*amt)
    sf.write(destination, np.concatenate(strips), RATE, subtype='PCM_16')


def verify(directory, preview=None):
    check_score()
    tracks = {}
    for name in TRACKS:
        x = read(directory, name, LENGTH)
        level, top = loudness(x), peak(x)
        seam = np.abs(x[0]-x[-1])
        # 无缝音频首尾无需都是零。检查接缝两侧的采样差是否超过曲内正常的快速变化。
        threshold = np.quantile(np.abs(np.diff(x, axis=0)), .999, axis=0)
        if np.any(seam > threshold) or abs(level+17.) > .6 or top > -1.50:
            raise ValueError(f'{name} 接缝、响度或峰值超限，{seam} / {level:.2f} / {top:.2f}')
        print(f'{name}  {len(x)} 帧  {level:.2f} LUFS  {top:.2f} dBTP  '
              f'接缝差 {seam.max():.5f}  曲内差第 99.9 百分位 {threshold.max():.5f}')
        tracks[name] = x
    for name, (duration, ceiling, _) in CUES.items():
        x = read(directory, name, round(duration*RATE))
        if np.abs(x[[0,-1]]).max() > 2/32768 or abs(peak(x)-ceiling) > .05:
            raise ValueError(f'{name} 尾音或峰值有误')
        print(f'{name}  {len(x)} 帧  {peak(x):.2f} dBTP  {db(np.sqrt((x*x).mean())):.2f} dBFS RMS')
    # 三对跑道都在同一时刻取样，在交接点各以一半幅度叠加。检查反相抵消和混合电平。
    for first, second in (('Town','Grove'), ('Grove','Belfry'), ('Belfry','Town')):
        x, y = tracks[first], tracks[second]
        cross = (x+y)*.5
        level, top = loudness(cross), peak(cross)
        coeff = float((x*y).mean()/np.sqrt((x*x).mean()*(y*y).mean()))
        if level < -20.5 or top > -1.5:
            raise ValueError(f'{first} 和 {second} 叠加有异常')
        print(f'{first} → {second}  线性混合中点 {level:.2f} LUFS  {top:.2f} dBTP  相关系数 {coeff:.3f}')
    if preview:
        if preview.resolve() in {(directory/(name+'.wav')).resolve() for name in (*TRACKS, *CUES)}:
            raise ValueError('试听带路径不能覆盖配乐或提示音')
        audition(tracks, preview)
        print(f'已导出试听带 {preview}')


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('directory', type=Path, help='配乐和四条提示音所在目录')
    p.add_argument('--preview', type=Path, help='可选的试听带 WAV 路径，应放在 Assets 目录之外')
    args = p.parse_args()
    verify(args.directory, args.preview)

"""按总谱离线录制实录管弦乐版，制作和循环用同一采样时钟。"""

import argparse
from functools import lru_cache
from pathlib import Path
from time import perf_counter

import numpy as np
from scipy import ndimage, signal

from ensemble import belfry, grove, morning, path, town
from players import Orchestra, curve, resonant_eq
from render import circular_filter, gain, loudness, peak, ring_add, save
from score import BARS, LENGTH, RATE, TRACKS, check_score


PARTS = {'Morning': morning, 'Town': town, 'Grove': grove, 'Belfry': belfry}


@lru_cache(4)
def hall_response(source, ear):
    """近墙反射保留乐器方位，后厅散射在左右耳间错开。低音与高频有不同的衰减时间。"""
    rng = np.random.default_rng(3108 + source*37 + ear)
    t = np.arange(round(2.82*RATE), dtype=np.float32)/RATE
    ir = np.zeros_like(t)
    # 每路噪声在带通前归一，避免窄频带压过木管。第一排和弦乐保留直达声。
    for low, high, t60, level in ((98, 355, 2.30, .61), (344, 1520, 2.21, .93),
                                   (1490, 4430, 1.97, .86), (4330, 10900, 1.39, .71)):
        diffuse = rng.standard_normal(len(t), dtype=np.float32)
        diffuse *= curve((t-.038)/.052) * np.exp(-6.908*t/t60)
        diffuse /= np.linalg.norm(diffuse)
        filt = signal.butter(2, (low, high), btype='bandpass', fs=RATE, output='sos')
        ir += signal.sosfilt(filt, diffuse) * level
    if source == ear:
        delays = ((.015, .34), (.023, .26), (.037, -.205), (.064, .17), (.087, .129))
    else:
        delays = ((.022, .24), (.034, -.193), (.043, .158), (.071, .15), (.109, -.11))
    for delay, level in delays:
        i = round((delay + rng.uniform(-.0024, .0024))*RATE)
        ir[i:i+4] += level*np.array([.11, .48, .32, .09])
    return ir*(.886 if source == ear else .697)


def space(stems):
    stereo = stems[:2].copy()
    for ear in range(2):
        for seat in range(2):
            echo = signal.oaconvolve(stems[2+seat], hall_response(seat, ear))
            ring_add(stereo[ear], 0, echo)
    return stereo.T.copy()


def level_curve(samples):
    # 每 5 ms 测一次能量。卷积和插值都跨接点，末拍不会突然改变增益。
    blocks = len(samples)*200//RATE
    indices = np.rint(np.arange(blocks+1)*RATE/200.).astype(int)
    power = np.add.reduceat((samples**2).mean(axis=1), indices[:-1])/np.diff(indices)
    body = ndimage.gaussian_filter1d(power, 26., mode='wrap')
    release = ndimage.gaussian_filter1d(power, 133., mode='wrap')
    # 缓缓托起弱奏，仍让桥段和合奏之间有足够的落差。
    trim = np.maximum(.28, (.56*body+.44*release)/np.mean(body))**(-.183)
    return np.interp(np.arange(len(samples)), indices[:-1]+110, trim,
                     period=len(samples)).astype(np.float32)


def master(samples, target=-17., ceiling=-2.7):
    stages = [signal.butter(2, 34., btype='highpass', fs=RATE, output='sos'),
              resonant_eq(274., .82, -1.63), resonant_eq(1160., .79, -.48),
              resonant_eq(7650., .55, 2.14)]
    data = circular_filter(samples, np.vstack(stages))
    data *= level_curve(data)[:,None]
    data *= gain(target-loudness(data))
    # 只在极短的拨弦、鼓点上收峰。约 5 ms 预读与平滑增益代替逐样本硬截断。
    crest = np.max(np.abs(data), axis=1)
    margin = ndimage.maximum_filter1d(crest, size=449, mode='wrap')
    scale = np.minimum(1., gain(ceiling)/np.maximum(.001, margin))
    smooth = np.hanning(423).astype(np.float32)
    reduction = signal.fftconvolve(np.pad(scale, 211, mode='wrap'),
                                   smooth/smooth.sum(), mode='valid')
    data *= reduction[:,None]
    data *= gain(min(target-loudness(data), ceiling+.08-peak(data)))
    return data


def render(library, destination, tracks=TRACKS, bars=BARS):
    check_score()
    dest = Path(destination)
    dest.mkdir(parents=True, exist_ok=True)
    ensemble = Orchestra(library)
    frames = LENGTH*bars//BARS
    pulse = None
    for name in tracks:
        start = perf_counter()
        mix = ensemble.perform(PARTS[name](), frames)
        if name != 'Morning':
            if pulse is None:
                pulse = ensemble.perform(path(), frames)
            mix += pulse
        data = master(space(mix))
        result = save(dest/(name+'.wav'), data, 800+TRACKS.index(name))
        level, top = loudness(result), peak(result)
        print(f'{name}  {len(result)} 帧  {level:.2f} LUFS  {top:.2f} dBTP  '
              f'用时 {perf_counter()-start:.1f} 秒', flush=True)
        if not np.isfinite(result).all() or top > -1.50 or abs(level+17.) > .6:
            raise ValueError(f'{name} 母带电平超出预期')
    return ensemble


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('library', type=Path, help='实录采样库根目录')
    p.add_argument('output', type=Path, help='输出 WAV 目录')
    p.add_argument('--tracks', choices=TRACKS, nargs='+', default=TRACKS)
    p.add_argument('--bars', type=int, choices=range(4, BARS+1), default=BARS)
    args = p.parse_args()
    render(args.library, args.output, args.tracks, args.bars)

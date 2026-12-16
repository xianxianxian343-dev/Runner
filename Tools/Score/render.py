"""离线渲染。以同一采样时钟构建四首无缝立体声循环，并校验长度、响度和真实峰值。"""
import argparse
from pathlib import Path
from functools import lru_cache
from time import perf_counter

import numpy as np
import pyloudnorm as pyln
import soundfile as sf
from scipy import signal

from arrange import ORCHESTRATION, road_core
from instruments import seconds, smooth, voice
from score import BARS, LENGTH, RATE, TRACKS, check_score


def db(value):
    return 20*np.log10(max(value, 1e-9))


def gain(decibels):
    return 10.**(decibels/20.)


def ring_add(dst, offset, wave):
    """音符可以提前发音，尾音也能越过小节。超出的音频绕回开头，保持真正的周期。"""
    start = offset % len(dst)
    first = min(len(dst)-start, len(wave))
    dst[start:start+first] += wave[:first]
    if first < len(wave):
        dst[:len(wave)-first] += wave[first:]


def perform(events, frames):
    # 立体声直达声，第三轨送入同一间虚拟演奏厅。
    mix = np.zeros((3, frames), dtype=np.float32)
    for event in events:
        start = round(event.start * RATE)
        if frames < LENGTH and start >= frames - round(.10*RATE):
            continue
        tone = voice(event.kind, event.midi, event.length, event.seed, event.linked)
        tone *= event.level
        pan = (event.pan + 1.) * np.pi/4.
        ring_add(mix[0], start, tone*np.cos(pan))
        ring_add(mix[1], start, tone*np.sin(pan))
        ring_add(mix[2], start, tone*event.reverb)
    return mix


@lru_cache(None)
def hall(channel):
    """独立随机的散射尾声与左右相互呼应的早期反射。高频的衰减快于中低频。"""
    rand = np.random.default_rng(15601+channel)
    t = seconds(2.17)
    late = np.zeros_like(t)
    for lo, hi, time60, level in [(240,980,1.93,.197), (940,3510,1.74,.391), (3300,9600,1.07,.36)]:
        raw = rand.standard_normal(len(t), dtype=np.float32)
        filtered = signal.sosfilt(signal.butter(2,(lo,hi),btype='bandpass',fs=RATE,output='sos'),raw)
        tail = filtered * np.exp(-6.908*t/time60) * smooth((t-.025)/.071)
        late += level*tail / np.linalg.norm(tail)
    for j, (delay, level) in enumerate(((.013,.28),(.023,.22),(.037,.15),(.048,.13),(.066,.11),(.079,.084))):
        start = round((delay + rand.uniform(-.003,.003))*RATE)
        late[start:start+3] += level * np.array([.18,.62,.2]) * (1 if j%3 else -1)
    return late


def ambience(mix):
    output = mix[:2].copy()
    for c in (0,1):
        reflections = signal.oaconvolve(mix[2], hall(c))
        ring_add(output[c], 0, reflections)
    return output.T.copy()


def circular_filter(samples, coeff):
    n = min(len(samples), round(.45*RATE))
    src = np.concatenate([samples[-n:], samples], axis=0)
    return signal.sosfilt(coeff, src, axis=0)[n:].astype(np.float32)


def peak(audio):
    """四倍过采样检查可能出现在相邻采样间的尖峰。分块保留边缘，避免占用整首四倍内存。"""
    largest = 0.
    for start in range(0, len(audio), 8*RATE):
        segment = audio[max(0,start-48):start + 8*RATE + 48]
        up = signal.resample_poly(segment, 4, 1, axis=0, window=('kaiser', 8.))
        largest = max(largest, float(np.max(np.abs(up))))
    return db(largest)


def loudness(audio):
    return float(pyln.Meter(RATE).integrated_loudness(audio.astype(np.float64)))


def master(audio, goal=-17.):
    # 首尾相位连续的低切与中频修整。保留拨弦和换弓时的小动态，只轻收最响的片段。
    data = circular_filter(audio, signal.butter(2, 39., 'highpass', fs=RATE, output='sos'))
    # 木质共鸣较强时给拨弦与气流留出空间。窄一些的高频提升只落在声部的存在感频段。
    low_mid = circular_filter(data, signal.butter(1, (235., 680.), 'bandpass', fs=RATE, output='sos'))
    air = circular_filter(data, signal.butter(1, (1860., 8990.), 'bandpass', fs=RATE, output='sos'))
    data += .27*air - .196*low_mid
    length = len(data)
    bins = data.reshape(-1, 441, 2)
    power = np.mean(bins*bins, axis=(1,2))
    k = np.hanning(57)
    env = np.convolve(np.pad(power, 28, mode='wrap'), k/k.sum(), mode='valid')
    change = np.maximum((env+1e-8) / (np.mean(env)*1.17), 1.)**-.154
    positions = np.arange(len(env))*441+220
    factor = np.interp(np.arange(length), positions, change, period=length)
    data *= factor.astype(np.float32)[:,None]
    data *= gain(goal - loudness(data))
    # 软限幅只接管个别重音。测真峰后留出设备重采样余量。
    sign = np.sign(data)
    knee = .615
    data = np.minimum(np.abs(data), knee) + .17 * np.tanh(np.maximum(np.abs(data)-knee, 0.)/.17)
    data *= sign
    data *= gain(min(goal-loudness(data), -1.86-peak(data)))
    return data


def save(filename, audio, seed):
    rng = np.random.default_rng(seed)
    # 在 16 位量化前加三角分布抖动，避免尾音出现规则的量化噪声。
    noise = (rng.random(audio.shape, dtype=np.float32)-rng.random(audio.shape, dtype=np.float32)) / 65536.
    pcm = np.rint((audio + noise)*32768).clip(-32768,32767).astype(np.int16)
    sf.write(filename, pcm, RATE, subtype='PCM_16')
    y, sr = sf.read(filename, dtype='float32')
    assert sr == RATE and y.shape == audio.shape
    return y


def render(destination, bars=BARS, tracks=TRACKS):
    check_score()
    destination.mkdir(parents=True, exist_ok=True)
    frames = LENGTH*bars//BARS
    core = None
    for name in tracks:
        start = perf_counter()
        mix = perform(ORCHESTRATION[name](), frames)
        if name != 'Morning':
            if core is None:
                core = perform(road_core(), frames)
            mix += core
        output = master(ambience(mix))
        wav = save(destination/(name+'.wav'), output, 340+TRACKS.index(name))
        level, ceiling = loudness(wav), peak(wav)
        jump = abs(wav[0]-wav[-1]).max()
        print(f'{name}  {len(wav)} 帧  {level:.2f} LUFS  {ceiling:.2f} dBTP  '
              f'接缝 {jump:.5f}  渲染用时 {perf_counter()-start:.1f} 秒', flush=True)
        assert np.isfinite(wav).all() and ceiling < -1.50 and abs(level+17.) < .6


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('directory', type=Path, help='将输出的声轨写入此目录')
    p.add_argument('--tracks', choices=TRACKS, nargs='+', default=TRACKS)
    p.add_argument('--bars', type=int, choices=range(4, BARS+1), default=BARS)
    args = p.parse_args()
    render(args.directory, args.bars, args.tracks)

"""把四首曲子在一条时间线上交给下一站，制作带独立终止式的短版试听。"""
import argparse
from pathlib import Path

import numpy as np
import soundfile as sf

from concert import master, space
from ensemble import Part, morning
from players import Orchestra
from render import loudness, peak, save
from score import BARS, LENGTH, RATE
from verify import compensation, crossfade, read as read_clip

ASSETS = Path(__file__).resolve().parents[2] / 'Assets'
SCORE = ASSETS / 'Art/WindScore'


def homecoming():
    # 在原曲最后的弱起 A4 之后，长笛终于吹到 D5。钢琴隔开双手，竖琴的泛音引出琉璃音。
    p = Part('收信 · 湖面最后一圈波纹')
    p.add(BARS, 0, 'flx', 'D5', 4.66, .075, -.15, .65, lean=-.58, delay=.015)
    p.add(BARS, 0, 'vc', 'D3', 5.30, .039, .25, .57, lean=-.72, delay=.019)
    p.add(BARS, 0, 'va', 'F#4', 4.86, .021, -.22, .61, lean=-.57, delay=.028)
    for i, key in enumerate(('D2', 'A2', 'A3', 'F#4')):
        p.add(BARS, .083*i, 'piano', key, 9.4-i*.7, .058-i*.003, .10, .60, jitter=.005)
    for at, key, level in ((.1,'D3',.049),(.47,'A3',.051),(.9,'D4',.053),(1.4,'F#4',.048),
                          (2.06,'A4',.039),(3.03,'D5',.032),(4.14,'F#5',.024),(5.13,'A5',.019)):
        p.add(BARS, at, 'harp', key, 6.2, level, -.33, .77)
    return p.events


def medley(library, destination):
    if destination.resolve().is_relative_to(ASSETS.resolve()):
        raise ValueError('串听版另存到工程 Assets 以外')
    if destination.exists() or destination.suffix.lower() != '.wav':
        raise ValueError('请选择新的 .wav 路径')

    # 先留出混响衰减的时间。演奏数据重排只作用于试听版的最后一句，四条游戏循环保持原样。
    total = LENGTH+4*RATE
    tail = Orchestra(library).perform(morning()+homecoming(), total+2*RATE)
    end = master(space(tail))
    stamp, rate = sf.read(ASSETS / 'Audio/Wind/Wish.wav', dtype='float32')
    if rate != RATE or stamp.ndim != 1:
        raise ValueError('需要与游戏相同的单声道 D6 星币录音')
    at = LENGTH+round(1.51*RATE)
    end[at:at+len(stamp)] += stamp[:,None]*np.array([.16,.21], dtype='float32')

    # 所有曲目从第一个采样起同步，切入的声部继续演奏当前乐句。湖畔不共用跑道低音。
    factors = compensation()
    post = np.zeros((total, 2), dtype=np.float32)
    post[:LENGTH] = read_clip(SCORE, 'Morning', LENGTH)
    last = 'Morning'
    for mark, name in [(16, 'Town'), (32, 'Grove'), (56, 'Belfry'), (80, 'Morning')]:
        left, right = (mark-1)*RATE, (mark+1)*RATE
        fresh = end if name == 'Morning' else read_clip(SCORE, name, LENGTH)
        t = np.linspace(0., 1., right-left, dtype=np.float32)[:,None]
        post[left:right] = crossfade(post[left:right], fresh[left:right], t, factors.get((last, name), .07))
        post[right:LENGTH] = fresh[right:LENGTH]
        last = name
    post[LENGTH:] = end[LENGTH:total]
    post[:2205] *= np.linspace(0., 1., 2205, dtype=np.float32)[:,None]
    post[-RATE:] *= np.linspace(1., 0., RATE, dtype=np.float32)[:,None]
    if peak(post) > -1.5:
        raise ValueError('请降低试听版的交接峰值')
    destination.parent.mkdir(parents=True, exist_ok=True)
    pcm = save(destination, post, 20261217)
    print(f'串听版 {len(pcm)/RATE:g} 秒  {loudness(pcm):.2f} LUFS  {peak(pcm):.2f} dBTP')


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('library', type=Path, help='实录采样库根目录')
    cli.add_argument('destination', type=Path, help='输出到新的 WAV 文件')
    args = cli.parse_args()
    medley(args.library, args.destination)

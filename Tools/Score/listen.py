"""把游戏配乐、旧合成版和星币声打包成一个无需服务器的对听页面。"""
import argparse
from base64 import b64encode
import io
import json
from pathlib import Path
import subprocess
import tempfile

import numpy as np
import soundfile as sf

from pickups import row, sheet
from score import BARS, BPM, LENGTH, PERIOD, RATE, TRACKS
from verify import compensation

HERE = Path(__file__).resolve().parent
ASSETS = HERE.parents[1] / 'Assets'


def template(name):
    return (HERE / 'Listening' / name).read_text(encoding='utf-8')


def envelope(path):
    """每一拍取一个真实的双声道能量值。两版共用标尺，拖动进度时不造假波形。"""
    samples, rate = sf.read(path, dtype='float32', always_2d=True)
    if samples.shape != (LENGTH, 2) or rate != RATE:
        raise ValueError(f'请提供完整的 {PERIOD:g} 秒立体声母带 {path}')
    energies = np.mean(np.square(samples).reshape(BARS * 4, -1), axis=1)
    return np.clip(np.rint(526 * np.sqrt(energies)), 3, 98).astype(int).tolist()


def encode(path, executable):
    # MP3 的 Xing 信息需要一个能回写文件头的输出，管道会丢掉首尾的编码延迟说明。
    with tempfile.TemporaryDirectory() as work:
        dest = Path(work) / 'listen.mp3'
        subprocess.run([executable, '-v', 'error', '-nostdin', '-i', str(path), '-map_metadata', '-1',
                        '-c:a', 'libmp3lame', '-b:a', '256k', '-write_xing', '1', str(dest)], check=True)
        data = dest.read_bytes()
    info = sf.info(io.BytesIO(data))
    if (info.frames, info.channels, info.samplerate) != (LENGTH, 2, RATE):
        raise ValueError(f'试听编码长度异常 {path}')
    return data


def publish(previous, views, dest, ffmpeg):
    if dest.exists() or dest.suffix.lower() != '.html':
        raise ValueError('请选择新的 .html 路径')
    if (ASSETS / 'Scripts/Journey/CoinNotes.cs').read_text(encoding='utf-8-sig') != sheet():
        raise ValueError('星币分谱需要先与总谱同步')
    payloads, amplitudes = [], {}

    def embed(key, content):
        # 每曲一份，只在用户点播时解码。HTML 用 file:// 打开时也不需要网络权限。
        encoded = b64encode(content).decode('ascii')
        payloads.append(f'<script id="audio-{key}" type="application/octet-stream">{encoded}</script>')

    for version, folder in [('new', ASSETS / 'Art/WindScore'), ('old', previous)]:
        for track in TRACKS:
            key = version + track
            master = folder / (track + '.wav')
            amplitudes[key] = envelope(master)
            embed(key, encode(master, ffmpeg))
            print('已校验', key, flush=True)
    embed('coin', (ASSETS / 'Audio/Wind/Wish.wav').read_bytes())
    images = []
    for i, view in enumerate(views):
        art = view.read_bytes()
        if art[:4] != b'RIFF' or art[8:12] != b'WEBP':
            raise ValueError(f'请使用 WebP 格式的游戏画面 {view}')
        encoded = b64encode(art).decode('ascii')
        show = ' class="show"' if not i else ''
        images.append(f'<img{show} src="data:image/webp;base64,{encoded}" alt="">')

    notes = [list(map(int, row(b, h).split(','))) for b in range(BARS) for h in range(2)]
    # 换区中点与游戏共用三组标定值。反向试听使用相同的系数。
    shared = {''.join(sorted(str(TRACKS.index(t)) for t in pair)): value
              for pair, value in compensation().items()}
    score = dict(tracks=TRACKS, bpm=BPM, rate=RATE, period=PERIOD,
                 notes=notes, waves=amplitudes, shared=shared)
    html = template('index.html')
    for tag, value in [('/* DESIGN */', template('style.css')), ('/* DATA */{}', json.dumps(score)),
                       ('/* LISTEN */', template('player.js')), ('<!-- VIEWS -->', '\n'.join(images)),
                       ('<!-- AUDIO -->', '\n'.join(payloads))]:
        if html.count(tag) != 1:
            raise ValueError(f'找不到唯一插入点 {tag}')
        html = html.replace(tag, value)
    dest.parent.mkdir(parents=True, exist_ok=True)
    with dest.open('x', encoding='utf-8', newline='\n') as page:
        page.write(html)
    print('已生成', dest)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('previous', type=Path, help='原合成版的四首 WAV 所在目录')
    cli.add_argument('destination', type=Path, help='另存为新的 HTML')
    cli.add_argument('--ffmpeg', default='ffmpeg', help='带有 libmp3lame 的 FFmpeg 路径')
    cli.add_argument('--views', nargs='+', type=Path, default=[HERE / 'Listening' / (t + '.webp') for t in TRACKS],
                     help='可另选一张通用背景或按曲目顺序提供四张 WebP')
    args = cli.parse_args()
    if len(args.views) not in (1, len(TRACKS)):
        cli.error('背景图请提供一张或四张')
    publish(args.previous, args.views, args.destination, args.ffmpeg)

"""只在离线制作用到的实录采样。按上游 Git 对象和固定版本校验，游戏不读取原始音源。"""

import argparse
import csv
import hashlib
from http.client import HTTPException
from concurrent.futures import ThreadPoolExecutor
from dataclasses import dataclass
from pathlib import Path, PurePosixPath
from time import sleep
from urllib.parse import quote
from urllib.request import urlopen


REVISIONS = {
    'VSCO-2-CE': '440300901dfe9275fd84e0b7763af1f8443ae62e',
    'VCSL': 'c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e',
}
INDEX = Path(__file__).with_name('takes.csv')


@dataclass(frozen=True)
class Take:
    section: str
    root: float       # 实录的基音，单位为 MIDI 半音，包含音准校正的小数部分
    layer: int        # 力度层。相同音高、相同力度的不同文件交替演奏
    cue: int          # 原始音频的落拍位置，毫秒。慢弓、气柱和击弦分别校准
    size: int
    blob: str
    source: str

    def check(self, content):
        # Git blob 号用来逐个比对上游版本，下载不完整时不会覆盖本地文件。
        if len(content) != self.size or hashlib.sha1(
                f'blob {len(content)}\0'.encode() + content).hexdigest() != self.blob:
            raise ValueError(f'采样长度或版本不符 {self.source}')

    def load(self, folder):
        path = folder / self.source
        if not path.is_file():
            raise FileNotFoundError(f'缺少 {path}，请先运行 library.py 下载或解压离线音源包。')
        content = path.read_bytes()
        self.check(content)
        return content


def read_index():
    result = []
    seen = set()
    with INDEX.open(encoding='utf8', newline='') as handle:
        for row in csv.DictReader(handle):
            path = row['source']
            parts = PurePosixPath(path).parts
            if (not parts or parts[0] not in REVISIONS or '..' in parts or '\\' in path
                    or ':' in path or path in seen or not path.endswith('.wav')):
                raise ValueError(f'采样路径重复或无效 {path}')
            seen.add(path)
            result.append(Take(row['section'], float(row['root']), int(row['layer']),
                               int(row['cue_ms']), int(row['bytes']), row['blob'], path))
    if not result:
        raise ValueError('空采样表')
    return result


def prepare(folder, check_only=False):
    def acquire(take):
        path = folder / take.source
        if check_only or path.exists():
            take.load(folder)
            return
        repo, name = take.source.split('/', 1)
        url = f'https://raw.githubusercontent.com/sgossner/{repo}/{REVISIONS[repo]}/{quote(name)}'
        path.parent.mkdir(exist_ok=True, parents=True)
        for attempt in range(6):
            try:
                with urlopen(url, timeout=55) as request:
                    content = request.read(take.size + 1)
                take.check(content)
                break
            except (HTTPException, OSError, ValueError) as error:
                if attempt == 5:
                    raise RuntimeError(f'下载失败，请重试 {take.source}') from error
                sleep(min(10, 2 ** attempt))
        temp = path.with_suffix('.part')
        temp.write_bytes(content)
        temp.replace(path)

    takes = read_index()
    # 已有文件只做读取校验。若中途掉线，下一次从缺失的采样接着取。
    with ThreadPoolExecutor(4) as workers:
        for i, _ in enumerate(workers.map(acquire, takes), 1):
            if i % 20 == 0 or i == len(takes):
                print(f'校验通过 {i}/{len(takes)}', flush=True)
    print(f'{len({t.section for t in takes})} 组奏法，{sum(t.size for t in takes)/1e6:.1f} MB')


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('directory', type=Path, help='采样库根目录，请放在 Unity 工程之外或 Temp 下')
    p.add_argument('--check', action='store_true', help='离线核验所有采样，禁止联网')
    args = p.parse_args()
    prepare(args.directory, args.check)

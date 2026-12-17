"""离线手记打包工具。媒体来自同版本的成品页面或解出的素材目录，只依赖 Python 标准库。"""
import argparse
import base64
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parent
MIME = {'.webp': 'image/webp', '.mp3': 'audio/mpeg', '.mp4': 'video/mp4'}


def text(name):
    return (ROOT / name).read_text(encoding='utf-8-sig')


def inventory(cues):
    # 在生成前核对页面引用，避免换图或改名时出现空白页。
    files = {
        'Amber', 'AmberFull', 'Chime', 'CrownEquip', 'End_1', 'End_2', 'Festival',
        'Goal_2', 'Light', 'LightFull', 'Market', 'Medals', 'Nine', 'Pause',
        'Result', 'Trial', 'WindFolios', 'lake',
    }
    files.update('City' + str(n) for n in range(5))
    for tag, clip in cues.items():
        times = [t for t, _ in clip['times']]
        if (not re.fullmatch(r'[A-Za-z]+', tag) or not times or times[0] != 0
                or times != sorted(set(times)) or times[-1] >= clip['seconds']):
            raise ValueError('示范时间点或名字有误 ' + tag)
        files.add('Quest0_' + tag + '_0')
    types = {n: '.webp' for n in files}
    types.update({n: '.mp3' for n in ('Belfry', 'Grove', 'Morning', 'Town')})
    types.update({n + '_run': '.mp4' for n in cues})
    return {n: types[n] for n in sorted(types, key=lambda key: (key + types[key]).casefold())}


def media_from(source, names):
    # 只读取白名单中的媒体节点，不执行页面中的 JS，也不使用页面内容构造文件名。
    content = None if source.is_dir() else source.read_bytes()
    for name, ext in names.items():
        if content is None:
            data = (source / (name + ext)).read_bytes()
        else:
            token = (f'<script id="media-{name}" type="application/octet-stream">'
                     f'data:{MIME[ext]};base64,').encode('ascii')
            pos = content.find(token)
            if pos < 0:
                raise ValueError('页面缺少原件 ' + name)
            pos += len(token)
            end = content.index(b'</script>', pos)
            data = base64.b64decode(content[pos:end], validate=True)
        if not data:
            raise ValueError('媒体为空 ' + name)
        yield name, ext, data


def build(source, target, names, cues):
    # 拆分媒体节点后，浏览器无需把整册 Base64 当作一段 JS 进行编译。
    refs = []
    for name, ext, data in media_from(source, names):
        payload = base64.b64encode(data).decode('ascii')
        refs.append(f'<script id="media-{name}" type="application/octet-stream">'
                    f'data:{MIME[ext]};base64,{payload}</script>')
    css = '\n'.join(text(f) for f in ('style.css', 'mobile.css', 'demo.css'))
    code = '\n'.join(text(f) for f in ('guide.js', 'demo.js'))
    captions = json.dumps(cues, separators=(',', ':'), ensure_ascii=False).replace('<', '\\u003c')
    loader = """{cues:%%CUES%%};
const tracksById=[...document.querySelectorAll('[id^="media-"]')];
for (const element of tracksById) {
  const name=element.id.slice(6);
  Object.defineProperty(assets,name,{get:()=>element.textContent});
}
""".replace('%%CUES%%', captions)
    page = text('handbook.html')
    for tag, value in (('/* STYLE */', css), ('/* GUIDE */', code),
                       ('<script>\nconst assets=', '\n'.join(refs) + '\n<script>\nconst assets='),
                       ('/* ASSETS */{};', loader)):
        if page.count(tag) != 1:
            raise ValueError('请核对手记模板中的替换位置 ' + tag)
        page = page.replace(tag, value, 1)
    target.parent.mkdir(exist_ok=True, parents=True)
    with target.open('xb') as output:
        output.write(page.encode('utf-8'))
    print(f'已打包 {len(names)} 份媒体　{target}')


def main():
    parser = argparse.ArgumentParser(description='从离线手记提取媒体，或按当前模板重新排版。')
    parser.add_argument('source', type=Path, help='交付的手记 HTML 或媒体目录')
    dest = parser.add_mutually_exclusive_group(required=True)
    dest.add_argument('--extract', type=Path, help='写入新建的媒体目录')
    dest.add_argument('--page', type=Path, help='写入一份新的 HTML')
    args = parser.parse_args()
    cues = json.loads(text('cues.json'))
    names = inventory(cues)
    if args.extract:
        args.extract.mkdir(parents=True)
        for name, ext, data in media_from(args.source, names):
            (args.extract / (name + ext)).write_bytes(data)
        print(f'已提取 {len(names)} 份媒体　{args.extract}')
    else:
        build(args.source, args.page, names, cues)


if __name__ == '__main__':
    main()

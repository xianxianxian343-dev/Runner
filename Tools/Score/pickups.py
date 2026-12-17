"""把《风递来一封信》的每两个拍子写成可供玩家敲响的四个和弦音。"""
from pathlib import Path
import argparse
from score import BARS, BPM, CHANGES, harmony, note


def row(bar, half):
    low, _ = harmony(bar, half)
    pitch_classes = {n % 12 for n in low}
    # 整段压在同一个音域内，连续拾取跨小节时，手势的音高走向仍然清晰。
    notes = [m for m in range(note('F#5'), note('C7')) if m % 12 in pitch_classes]
    assert len(notes) >= 4
    return ', '.join(f'{m - note("D6"):3d}' for m in notes[:4])


def sheet():
    lines = []
    for bar in range(0, BARS, 4):
        lines.append('        // ' + '  ·  '.join(CHANGES[bar:bar+4]))
        for half in (0, 1):
            part = []
            for i in range(half*2, (half+1)*2):
                part += [row(bar+i,side) for side in range(2)]
            lines.append('        ' + ',   '.join(part) + ',')
    return f"""// 由 Tools/Score/pickups.py 根据配乐总谱生成。每组四个数为相对于 D6 的半音差。
internal static class CoinNotes
{{
    public const int BeatsPerMinute = {BPM};
    public const int ChordCount = {BARS*2};
    public static readonly sbyte[] Notes =
    {{
{chr(10).join(lines)}
    }};
}}
"""


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('destination', type=Path)
    cli.add_argument('--check', action='store_true')
    args = cli.parse_args()
    if args.check:
        if args.destination.read_text(encoding='utf-8-sig') != sheet():
            raise SystemExit('星币分谱与总谱不一致，请重新生成')
    else:
        args.destination.parent.mkdir(parents=True, exist_ok=True)
        args.destination.write_text(sheet(), encoding='utf-8', newline='\n')
    print('星币分谱已核对，共', BARS*2, '组')

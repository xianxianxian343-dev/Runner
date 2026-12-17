# 《风递来一封信》管弦乐版的录音来源

本次演奏由 427 个乐器单音或演奏片段编排而成。总谱、编曲、时值、力度和演奏厅声场保存在本项目中。录音来自 Versilian Studios 的两套开放采样库，没有取用商业游戏的音轨或分轨。以下 CC0 说明仅适用于上游公开的采样。

| 来源 | 本次选用 | 版本与说明 |
| --- | --- | --- |
| [VSCO 2 Community Edition](https://versilian-studios.com/vsco-community/) | 270 条，弦乐组、独奏提琴、木管、圆号、定音鼓与大鼓 | [源文件](https://github.com/sgossner/VSCO-2-CE/tree/440300901dfe9275fd84e0b7763af1f8443ae62e) · [CC0 1.0](https://github.com/sgossner/VSCO-2-CE/blob/440300901dfe9275fd84e0b7763af1f8443ae62e/LICENSE) |
| [Versilian Community Sample Library](https://versilian-studios.com/vcsl/) | 157 条，三角钢琴、竖琴、拨弦琴、木笛、管风琴、钟与其他打击乐 | [源文件](https://github.com/sgossner/VCSL/tree/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e) · [CC0 1.0](https://github.com/sgossner/VCSL/blob/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e/LICENSE) |

感谢 Versilian Studios 及参与录音和整理的演奏家与工程师。VSCO 上游列出的录音者为 Sam Gossner 和 Simon Dalzell，采样剪辑为 Elan Hickler / Soundemote。

## 使用

游戏、Unity 导入和 Windows 构建只需要成品 WAV。重新编曲时可把交付的 **Windrise-Orchestral-Samples.zip** 解压到项目的 Temp 目录。保持 `Temp/Samples/VCSL`、`Temp/Samples/VSCO-2-CE` 两个目录相邻。也可在项目根目录运行以下命令按需下载约 650 MB 的原始 WAV。

~~~powershell
py -3.12 .\Tools\Score\library.py .\Temp\Samples
py -3.12 .\Tools\Score\library.py .\Temp\Samples --check
~~~

下载工具只通过固定版本的上游地址读取缺少的文件。网络中断可以重跑，已有文件仅做校验。校验报错时请把对应文件移出目录再重试。带 `--check` 时完全离线。不要将原始录音放入 Assets。

## 校音与复演

[takes.csv](takes.csv) 每行对应一个实际用到的录音。路径是相对采样根目录的原名，含空格、逗号或升号的路径由标准 CSV 读取器处理。脚本用原始字节数和上游 Git blob 号校验每一条录音。

- `section` 是奏法，`layer` 是对应录音的力度层。同音同层按谱面顺序轮换，重录某一条跑道也保持共同声部一致。
- `root` 以 A4 = 440 Hz、中央 C = 60 标定，包含按实际录音微调的小数。不同录音的音名标法并不统一。号角和低音弦的最强谱峰可能是泛音，需结合音域、谐波间隔和听感判断。没有固定音高的打击乐记为 0。
- `cue_ms` 是原录音中声音应到达拍点的毫秒位置。长弓和管乐可提前发声，采样率转换和移调时会将这个时间一起换算。
- `vn / va / vc / db` 是小提琴、中提琴、大提琴与低音提琴，后缀 `p / s / t` 表示拨弦、跳弓或颤弓。`solo` 是独奏小提琴。`fl / ob / cl / bn / hn` 表示长笛、双簧管、单簧管、巴松与圆号。木管的 `s` 代表短吐，`n` 代表直音，`flx` 采用渐入揉音。
- 这里保留的是四曲用到的子集。若大幅度改变调性或新增乐器，请检查移调跨度，将新采样的校音、奏法和文件校验信息一并写入清单。

# 风递来一封信 · 管弦乐版

《风起蒙德》的四首原创循环曲。保留原主题、分区应答、和声与星币分谱，重新写了乐器分工、呼吸、换弓和空间。实录来自 VSCO 2 Community Edition 与 VCSL，详见[录音清单与来源](SAMPLES.md)。Unity 只播放 **Assets/Art/WindScore** 下的成品，无需安装音源、插件或 Python。

## 从湖边到钟楼

| 文件 | 曲名 | 试听位置 | 实测真峰值 |
| --- | --- | --- | ---: |
| Morning.wav | 湖边的晨信 | 竖琴划过湖面，长笛把一句话吹过和弦变化。48 秒钢琴留白，64 秒高弦接回主旋律。 | −4.09 dBTP |
| Town.wav | 街角乐队 | 竖笛和提琴隔街应答，三弦琴反拍回扫。16 秒由小提琴领舞，32 秒换单簧管。 | −3.48 dBTP |
| Grove.wav | 树荫下的泉水 | 木管分站两岸，竖琴分成三连音。低音区和钢琴在 48 秒附近接话，尾句回到长笛。 | −4.57 dBTP |
| Belfry.wav | 风蚀的钟楼 | 圆号与管钟开场，弦乐跳弓、定音鼓分成三、三、二。32 秒听见低弦和管风琴，64 秒转入高弦。 | −4.39 dBTP |

每首为 44,100 Hz、16 位、双声道 PCM WAV，时长 96 秒，共 4,233,600 帧。4/4 拍，每分钟 120 个四分音符，六个八小节乐句，从 D 大调转入 B 小调再回归。各首综合响度均为 −17.00 LUFS。提前换弓、余音、房间反射和动态控制全部按环形时间轴处理，接缝两侧保留真实演奏信号。

## 配乐与交互

- 三条跑道在同一 DSP 时刻起拍。低音拨弦、拍点与部分竖琴只演奏一次，再混入三首。换区按距边界的距离交叉渐变，静音的分轨继续播放。暂停时一起停，恢复时仍在同一拍。
- [WindScore.cs](../../Assets/Scripts/Journey/WindScore.cs) 用两首母带的共享能量控制交接电平。蒙德城与低语森林为 0.18，低语森林与风龙废墟为 0.13，风龙废墟与蒙德城为 0.16。把完整 96 秒置于交接中点，实测响度依次为 −17.00、−17.00、−17.01 LUFS。这里是整条曲目的比较，乐句本身仍保留自然的起伏。
- 连拾星币时，游戏轮流使用五个音源给 D6 的琉璃音变调。每两拍取四个和弦音，按 0、1、2、3、2、1 依次奏响。停顿超过 0.52 秒后重新起句。密集拾取每 76 毫秒最多播放一次，得分与充能仍逐枚计算。拾取音的合成脚本在 [chimes.py](../WindTreasure/chimes.py)。
- 委托提示音保留原始合成音色与时长。QuestStart 是 1.00 秒的上行问句，QuestHit 是 0.32 秒的木声与空五度，QuestDone 是 1.30 秒的下行终止，QuestPerfect 是 1.60 秒的上行展开。
- 调整 `score.py` 中的节拍、和弦或配音后，用 `pickups.py` 检查 96 组星币音符。确实改了和弦时去掉 `--check` 可更新 C# 分谱。小节数量和速度也影响循环、交接和试听时间轴。

## 离线重建

在项目根目录打开 PowerShell。已解压离线音源包时可跳过下载命令。用项目内的 Temp 作为暂存区，确认后再替换成品，保留 Unity 的 .meta 文件和场景引用。

~~~powershell
py -3.12 -m venv .\Temp\ScoreEnv
$python = ".\Temp\ScoreEnv\Scripts\python.exe"
& $python -m pip install -r .\Tools\Score\requirements.txt
$env:PYTHONDONTWRITEBYTECODE = "1"
$env:OPENBLAS_NUM_THREADS = "1"
$env:OMP_NUM_THREADS = "1"
& $python .\Tools\Score\library.py .\Temp\Samples
& $python .\Tools\Score\library.py .\Temp\Samples --check
& $python .\Tools\Score\concert.py .\Temp\Samples .\Temp\WindScore
& $python .\Tools\Score\effects.py .\Temp\WindScore
& $python .\Tools\Score\pickups.py .\Assets\Scripts\Journey\CoinNotes.cs --check
& $python .\Tools\Score\verify.py .\Temp\WindScore --preview .\Temp\ScoreAudit.wav
~~~

**concert.py** 可追加 `--tracks Town Belfry --bars 8` 试听前八小节。正式导入请渲染 48 小节。演奏偏差和量化抖动固定随机种子。在 Windows 的相同依赖版本下，分开渲染与整套渲染可逐字节核对。

**verify.py** 检查声道、帧数、响度、四倍过采样真峰值、循环边界、三组跑道交接和提示音收尾。去掉 `--preview` 可跳过试听带。试听带前四段是四曲的循环点，后四段是城进森林、森林进废墟、废墟回城，以及跨循环点的废墟回城。

## 改写乐谱

- [score.py](score.py) 每个字符串代表一个小节。中央 C 为 C4，升号跟在字母后。默认一个八分音符。D5!:2 是重音四分音符，F#5~ 连向下一音，A4. 短奏，-:2 休止一拍。CHANGES 的斜线在第三拍换和弦，VOICES 列出低音、开放排列与三声部弦乐和声。Fm、Fm7、FA 分别指升 F 小三和弦、升 F 小七和弦与升 F 小三和弦第一转位。
- [ensemble.py](ensemble.py) 写总谱的演奏版本。Part.add 用八分音符记位置与长度，用秒记延迟和抖动。lean 控制句内力度走向，layer 选择实录的力度层。path 负责共同脉搏。各段的分工由 morning、town、grove、belfry 决定。
- [players.py](players.py) 查找最近的实录音区，轮换同音样本，按落拍时间预留弦和气柱的起音。升降调和采样率转换共用一次多相滤波。主话筒和侧向环境分开处理。
- [concert.py](concert.py) 负责左右声场、早期反射、分频衰减、跨接缝动态控制和母带输出。[render.py](render.py) 保留旧合成版供对听，并提供通用量化与响度函数。[effects.py](effects.py) 仍用原合成器生成四条独立委托提示音。

## 四曲串听

在项目根目录用前文的 Python 环境和音源目录运行以下命令。脚本从工程读取四首现有母带，只在导出的串听版中重新演奏湖畔的末句，留出四秒收尾。

~~~powershell
& $python .\Tools\Score\postcard.py .\Temp\Samples .\Temp\Letter.wav
~~~

0:00 湖畔，0:16 蒙德城，0:32 低语森林，0:56 风龙废墟，1:20 回到湖畔。1:36 的长笛从 A4 回到 D5，钢琴与竖琴收束，随后是游戏中的一枚星币。此处采用独立终止式，适合在游戏外听完。请保留 Assets 中各曲原有的 96 秒长度。

## 离线对听

打开成品《原声试听.html》，点播放或曲目。用 **V** 切换编曲，**1–4** 换曲，**空格** 暂停或继续。右侧星币可以点一下，也可以长按或按住 **C**。点击乐句标签会跳到该段，其他切换都沿用当前拍。旧版和新版都来自全长母带，以相同参数编码为 256 kbps 双声道 MP3。Unity 工程导入管弦乐版的 WAV 资源。

- 页面直接内嵌音频和四张实景图，没有远程请求。主页取自湖畔场景，三条跑道在游戏里另设机位，隐藏 HUD 与路障后取景。图片与播放器代码在 [Listening](Listening)。
- 星币读游戏的 Wish.wav 和 [pickups.py](pickups.py) 的音高表。按住时按 185 毫秒间隔模拟连续拾取。游戏内发声取决于真实拾取时机。
- [listen.py](listen.py) 从游戏脚本取三组交接系数。切换新版跑道乐曲时用 1.75 秒模拟匀速经过交界。游戏内按位置混合，冲刺时交接更快。切换同曲新旧版仅用短淡入，便于辨听演奏差异。
- 试听页用浏览器的同一音频时钟同步各曲。在 Windows 上可使用 Edge。第一次点播才开始解码，最多保留四首曲目的缓冲和一份琉璃音。

重新打包时请准备带 libmp3lame 的 FFmpeg，从项目根目录执行。第一条命令用保留的合成器生成改版前的母带，不需要额外下载旧版本。替换图片时，可在第二条命令后追加 --views 与一张通用 WebP，或依次传入湖畔、城内、森林、废墟四张 WebP。

~~~powershell
& $python .\Tools\Score\render.py .\Temp\Legacy
& $python .\Tools\Score\listen.py .\Temp\Legacy .\Temp\原声试听.html --ffmpeg ffmpeg
~~~

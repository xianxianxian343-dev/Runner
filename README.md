# 风起蒙德

以荧为主角的三车道跑酷。在实时渲染的湖畔观景台选择衣装，穿过蒙德城、低语森林和风龙废墟，收集星币并展开晨风翼。使用 Unity 2022.3.62f3 和 URP，目标平台为 Windows 64 位。

## 运行

- **试玩包**　完整解压，运行 `Windrise.exe`。保留同目录的 `Windrise_Data`、`MonoBleedingEdge` 和随附文件。无需登录即可游玩。
- **Unity 工程**　在 Unity Hub 中添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的文件夹。打开 `Assets/Scenes/StartScene.unity` 进入主页，直接运行 `Assets/Scenes/Game1.unity` 可调试跑道。
- **从 Git 获取**　仓库使用 Git LFS，首次检出后确认已执行 `git lfs pull`。交付的源码 ZIP 已包含实际 FBX 和纹理文件，无需 Git LFS。

## 第一局

在主页拖动荧旋转预览，滚轮调整远近，双击角色展示区可在全身和特写之间切换。点「开始跑酷」，跟着中道星币前进。看到矮栏时起跳，落地后准备从低门下翻滚。提前按跳会短暂缓存指令，低门下的净空不足时荧会保持低姿态。起跳后按下键可以快速下降并接翻滚。

| 操作 | 键盘 | 鼠标或触屏 |
| --- | --- | --- |
| 主页换装 | Q / E、← / →、Tab | 点击衣装名或两侧箭头 |
| 旋转与缩放 | — | 在角色区域横拖，滚轮缩放，双击切换全身和特写 |
| 开始或查看指南 | 空格 / Enter 出发，H 打开或关闭指南 | 点击「开始跑酷」或「指南」 |
| 换道 | A / D 或 ← / → | 左滑或右滑 |
| 跳跃 | 空格、W 或 ↑ | 上滑 |
| 翻滚、空中速降 | S 或 ↓ | 下滑 |
| 展翼、提前收翼 | F | 点击右下方的晨风翼 |
| 暂停、继续 | Esc | 右上角暂停，卡片上继续 |
| 暂停或结算时重开 | R | 点击「重新开始」或「再跑一局」 |
| 暂停或结算时回主页 | H，结算时也可按 Esc | 点击「返回主页」 |

仅主页可以换装。开始后衣装锁定，暂停、结算和重开均沿用本局选择。所选衣装、音量、最高星币和最远里程保存在本机。主页保留原工程的本地登录演示，该演示把口令明文存入 PlayerPrefs，请勿使用真实账号密码。

## 路线与视距

每轮 13 段，每段 40 米。表中位置从跑道起点计算，里程表从人物出生点开始，分界提示会相差约一米。

| 路段 | 区域 | 地标 |
| --- | --- | --- |
| 01–05 · 0–200 米 | 蒙德城 | 商业街、风车广场、果酒湖大桥、晨曦酒庄、城墙。商铺、花架、喷泉、帆船和葡萄棚位于道路两侧。 |
| 06–09 · 200–360 米 | 低语森林 | 林间拱门、星落浅滩、萤火桦林、风起地。穿过树冠、瀑布木桥和金色麦田。 |
| 10–13 · 360–520 米 | 风龙废墟 | 荒风关隘、千风回廊、浮空环廊、风龙高塔。石拱、浮岩与蓝色风核标记行进方向。 |

开局从商业街出发。每轮按城镇、森林、废墟的顺序游玩，城内及两个野外地区的中段会换序。切换地区时，上方短暂显示地名。环境声在边界前后各 9 米内交叉过渡。星币、道具和障碍在回收时重新布置。

跑道同时启用 7 段，共 280 米。上一段在人物越过末端 12 米后回收，前方最短约 228 米。线性雾从 67 米开始，205 米结束。修改段长、在场数量或回收距离时，先检查相机跟随距离和雾的远端，随后执行「校验资源和场景」。

## 道具与晨风翼

| 拾取物 | 规则 |
| --- | --- |
| 星币 | 每枚计 1 分，同时为晨风翼充能 1 点。 |
| 引风之羽 | 持续 8 秒，吸取 5.6 米内的星币，能跨车道拾取。 |
| 晶风护盾 | 抵挡一次地面碰撞，破盾后有 0.94 秒保护。重复拾取仍保留一面盾。 |
| 双倍星辉 | 持续 10 秒，直接拾取和吸附的星币都按双倍计分。加倍分数不增加充能。 |

三种祝福可以同时存在，重复拾取计时道具会刷新时长。开局三段依次引导风羽、护盾和双倍，之后每三段随机排列一次，跨组也避免连续出现相同祝福。前 80 米速度为 10 米/秒，随后逐渐提速，800 米时达到 12.8 米/秒。

累计拾取 **24 枚实体星币** 后，按 F 展翼，最多滑翔 5.2 秒。空中仍可左右换道，沿着 21 枚星币形成的航线收集奖励。按 S、↓ 或再次按 F 可提前下降。着地后有 0.56 秒保护。滑翔期间的星币只增加得分，不能连续为下一次飞行充能。

## 修改与构建

| 位置 | 用途 |
| --- | --- |
| `Assets/Scripts/PlayerControlScript.cs` | 物理步进、速度、换道、斜坡、跳跃与翻滚判定 |
| `Assets/Scripts/Traveler` | 衣装切换、动画采样、滑动输入与跟拍镜头 |
| `Assets/Scripts/Treasures` | 道具效果、折叠翼、飞行和空中星币 |
| `Assets/Scripts/TrackContentGenerator.cs` | 生成障碍、投放祝福和管理对象池 |
| `Assets/Scripts/Presentation` | 主页、指南、对局界面、暂停和结算肖像 |
| `Assets/Scripts/Environment` | 湖畔场景、风车、湖面、换装光效、街景配色与地区声场 |
| `Assets/Scripts/TrackManager.cs` | 每轮次序、七段循环、地区判定和声音过渡区 |
| `Assets/Art/Traveler` | 两套角色 FBX、纹理、卡通材质和预制体 |
| `Assets/Art/Treasures` | 星币、祝福、翼面、护盾与星芒 |
| `Assets/Art/Presentation` | 风翼图集、跑道天空、湖面与城市着色器 |
| `Assets/Art/Lakeside` | 观景台模型、实时水面、积云、树叶、倒影和掌心光效 |
| `Assets/Art/Streets`、`Assets/Art/Borough` | 城镇合批和街景装饰 |
| `Assets/Art/Wilds`、`Assets/Editor/Wilds` | 森林与废墟的地形、建筑、植被、着色器和生成工具 |
| `Assets/Audio/Wind`、`Assets/Audio/Soundscapes` | 13 个短音效和 4 个环境声循环 |

保存场景后，在编辑模式下选择「工具 → 风起蒙德 → 校验资源和场景」。校验会检查两个场景、衣装引用、动画顺序与循环、道具触发器、翼面、跑道拼接点、界面和音源。构建也会检查街景网格、野外地貌和材质的引用，定位到具体出错节点。选择「工具 → 风起蒙德 → 构建 Windows 64 位」，输出到 `Builds/Windows64` 下的独立时间戳目录。

也可以关闭该工程的编辑器后，从工程根目录运行以下 PowerShell 命令。按本机实际情况调整 Unity 安装位置。使用 `-runnerOutput` 时请提供一个新的或空的目录。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$target = Join-Path $PWD ('Builds\Windows64\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
& $editor -batchmode -quit -buildTarget Win64 -projectPath "$PWD" -executeMethod WindRunnerBuild.BuildWindows -runnerOutput "$target" -logFile "$PWD\BuildWindows.log"
```

## 主页、界面与跑道的美术资源

- **主页**　`StartScene` 中的 `Overlook` 是独立的三维场景。荧和城镇共用一台透视相机。风车与帆船的水下倒影复用模型和旋转时间，云、燕群、树叶和波纹持续运动。旧版背景图仍作为工程素材保留，主页没有引用它。查看 [Blender 湖畔工程](Tools/Vista/README.md)。
- **衣装**　初生之星采用略俯视的近景，右臂向镜头前伸，另一手抬到头侧。复地重天抬颏侧身，一手拂额，另一掌向侧前方展开。掌心风星随腕部运动，远景有双脚接触阴影。动作曲线在 `Tools/Traveler/showcase.py`，镜头和预览输入在 `WardrobeTurntable.cs`。
- **界面**　[风翼纹章图集](Tools/Interface/README.md)含 48 枚图案。换装页、指南、道具计时、展翼罗盘、暂停与结算共用。结算只读肖像使用独立渲染目标，关闭弹页时停用。
- **城镇**　继续在 `Assets/Prefabs/TrackSegments` 编辑前五段原件。`.avenue` 通过原件 GUID 派生合批版本，修改后 Unity 会自动重导入。风车和碰撞节点保留独立层级。独立装饰在 `Assets/Prefabs/StreetDecorations`，不添加碰撞。
- **森林和废墟**　`Assets/Editor/Wilds` 的几何脚本与 `.windscape` 种子决定八段地貌和植被。修改生成器后，先执行「工具 → 风起蒙德 → 重建野外八段跑道」再执行「重建五段城镇装饰」。这两个命令会更新对应的生成资源和预制体，手工修改生成结果前请保留副本。
- **跑道巡览**　打开 `Windrise_Routes.blend`，按空格沿 520 米路线预览。时间轴第 1、601 和 1081 帧分别到达城镇、森林和废墟。该文件是可编辑的美术副本，改动不会自动回写 Unity。生成方法见[跑道编辑副本](Tools/Routes/README.md)。
- **声音**　[环境声合成与校验](Tools/Soundscapes/README.md)记录四个独立循环的生成办法。现有主页和跑道配乐、动作音效都保留，音量沿用原设置。

游戏和 Unity 项目均可直接使用已有资源。仅在重新生成美术和声音时才需要下列外部工具。

## 重建角色与道具

游戏使用导出的 FBX。角色来自本项目提供的两套本地素材。「初生之星」对应原目录「【荧_初升之星】」，游戏里沿用需求中的显示名。「复地重天」对应「【荧-复地重天】」。角色动作重建需要这两个外部原始素材目录。

- 在 `Lumine_Actions.blend` 打开「01 · 双衣装动作连播」，按空格并排查看两套衣装。切换到「02 · 单项动作编辑」可单独调动作。「03 · 初生之星」和「04 · 复地重天」保留了两套独立展示镜头。详见 [角色动作说明](Tools/Traveler/README.md)。
- 在 `Wind_Treasures.blend` 用顶点色查看星币、风羽、护盾、双星和左右翼。展示位置在 FBX 导出后设置，翼面的原点保留在肩背转轴。

以下命令从工程根目录运行，输出到独立的临时目录。动作脚本使用 Blender 5.3，音效脚本使用 Python 3 和 NumPy。

```powershell
$blender = 'D:\Blender 5.3\blender.exe'
$dest = Join-Path $PWD ('Temp\ArtCheck\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $dest -Force
& $blender --background --factory-startup --python-exit-code 1 --python .\Tools\Traveler\build.py -- 'D:\模之屋素材' "$dest\Traveler" "$dest\Lumine_Actions.blend"
& $blender --background --factory-startup --python-exit-code 1 --python .\Tools\WindTreasure\build.py -- "$dest\Treasures" "$dest\Wind_Treasures.blend"
python .\Tools\WindTreasure\chimes.py "$dest\Audio"
```

替换资源时保留 Unity 的同名 `.meta`，并再次执行菜单校验。角色的前进、腾空与换道在 Unity 中控制，骨骼片段采用原地动作。两份绑定不同，不要互换 FBX 动作。调整祝福时长或晨风翼消耗后，同步更新 `FieldGuide.cs` 的文字。

## 自动回归检查

在工程根目录运行以下 PowerShell 命令。使用其他安装位置时，在命令末尾加 `-Editor 'Unity.exe 的完整路径'`。

```powershell
.\Tools\Verification\RunChecks.ps1
```

- 脚本将本地的 `Assets`、`Packages`、`ProjectSettings` 复制到新的临时目录。只向副本添加检查脚本，并把副本产品名改为 `WindriseVerification`，避免覆盖试玩记录。无需关闭原工程。
- 首次导入会建立独立的 Library，请预留数 GB 磁盘空间。默认路径在系统临时目录下，用 `-Output` 可指定一个尚不存在的新目录。检查完成后，日志和副本都在命令打印的路径中。
- 检查依次执行主页选装、加载、跑酷、暂停、实际撞栏、结算、重开、换道跳跃、速降接翻滚和返回主页。随后能在日志中看到 `WINDRISE PASS`。如果出现首次导入失败，脚本也会返回错误。
- 单独的调度检查使用位置标记模拟铺设 80 轮，核对七段在场、拼接、区域顺序、回收、对象池以及前方余量。模拟路长不计入玩家里程。正式游戏不包含自动操作或测试入口。

## 改动后的快速检查

1. 主页选择复地重天，拖动旋转，打开指南后进入跑道，确认衣装带入。
2. 沿中道先跳矮栏再翻滚过低门。重开后尝试站立通过，确认有碰撞。
3. 起跳、滑翔和暂停时按 Tab，确认衣装始终锁定。回到主页再切换，检查下一局的外观。
4. 开启晨风翼后更换车道，测试自动收翼和提前速降。落地后观察充能重新开始。
5. 跑过 200、360 和 520 米附近，检查区域地名、脚下接缝、场景视距和声音过渡。
6. 从暂停和结算界面分别重开，回到主页检查两项纪录与上次衣装。

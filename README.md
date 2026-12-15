# 风起蒙德

以荧为主角的三车道跑酷。沿商业街、风车广场、果酒湖大桥、晨曦酒庄和城墙换道、翻滚、收集星币，集满能量后可以展开晨风翼。使用 Unity 2022.3.62f3 和 URP，目标平台为 Windows 64 位。

## 运行

- **试玩包**　完整解压，运行 `Windrise.exe`。保留同目录的 `Windrise_Data`、`MonoBleedingEdge` 和随附文件。无需登录即可游玩。
- **Unity 工程**　在 Unity Hub 中添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的文件夹。打开 `Assets/Scenes/StartScene.unity` 进入主页，直接运行 `Assets/Scenes/Game1.unity` 可调试跑道。
- **从 Git 获取**　仓库使用 Git LFS，首次检出后确认已执行 `git lfs pull`。交付的源码 ZIP 已包含实际 FBX 和纹理文件，无需 Git LFS。

## 第一局

在主页拖动荧旋转预览，滚轮调整远近，双击角色展示区可在全身和特写之间切换。点「开始跑酷」，跟着中道星币前进。看到矮栏时起跳，落地后准备从低门下翻滚。提前按跳会短暂缓存指令，低门下的净空不足时荧会保持低姿态。起跳后按下键可以快速下降并接翻滚。

| 操作 | 键盘 | 鼠标或触屏 |
| --- | --- | --- |
| 主页换装 | Q / E、← / →、Tab | 点击衣装名或两侧箭头 |
| 旋转预览 | — | 在角色区域横拖 |
| 开始或查看指南 | 空格 / Enter 出发，H 打开或关闭指南 | 点击「开始跑酷」或「玩法指南」 |
| 换道 | A / D 或 ← / → | 左滑或右滑 |
| 跳跃 | 空格、W 或 ↑ | 上滑 |
| 翻滚、空中速降 | S 或 ↓ | 下滑 |
| 展翼、提前收翼 | F | 点击右下方的晨风翼 |
| 暂停、继续 | Esc | 右上角暂停，卡片上继续 |
| 暂停或结算时重开 | R | 点击「重新开始」或「再跑一局」 |

仅主页可以换装。开始后衣装锁定，暂停、结算和重开均沿用本局选择。所选衣装、音量、最高星币和最远里程保存在本机。主页保留原工程的本地登录演示，该演示把口令明文存入 PlayerPrefs，请勿使用真实账号密码。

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
| `Assets/Scripts/Environment` | 跑道配色、风车转动和飘落花瓣 |
| `Assets/Art/Traveler` | 两套角色 FBX、纹理、卡通材质和预制体 |
| `Assets/Art/Treasures` | 星币、祝福、翼面、护盾与星芒 |
| `Assets/Art/Presentation` | 标题场景原画、天空、湖面与城市着色器 |
| `Assets/Audio/Wind` | 10 段新动作与道具提示音 |

保存场景后，在编辑模式下选择「工具 → 风起蒙德 → 校验资源和场景」。校验会检查两个场景、衣装引用、动画顺序与循环、道具触发器、翼面、跑道拼接点、界面和音源。选择「工具 → 风起蒙德 → 构建 Windows 64 位」，输出到 `Builds/Windows64` 下的独立时间戳目录。

也可以关闭该工程的编辑器后，从工程根目录运行以下 PowerShell 命令。按本机实际情况调整 Unity 安装位置。使用 `-runnerOutput` 时请提供一个新的或空的目录。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$target = Join-Path $PWD ('Builds\Windows64\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
& $editor -batchmode -quit -buildTarget Win64 -projectPath "$PWD" -executeMethod WindRunnerBuild.BuildWindows -runnerOutput "$target" -logFile "$PWD\BuildWindows.log"
```

## 重建美术资源

游戏使用导出的 FBX。运行和构建游戏均不依赖 Blender。角色来自本项目提供的两套本地素材。「初生之星」对应原目录「【荧_初升之星】」，游戏里沿用需求中的显示名。「复地重天」对应「【荧-复地重天】」。角色动作重建需要这两个外部原始素材目录。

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

## 改动后的快速检查

1. 主页选择复地重天，拖动旋转，打开指南后进入跑道，确认衣装带入。
2. 沿中道先跳矮栏再翻滚过低门。重开后尝试站立通过，确认有碰撞。
3. 起跳、滑翔和暂停时按 Tab，确认衣装始终锁定。回到主页再切换，检查下一局的外观。
4. 开启晨风翼后更换车道，测试自动收翼和提前速降。落地后观察充能重新开始。
5. 从暂停和结算界面分别重开，回到主页检查两项纪录与上次衣装。

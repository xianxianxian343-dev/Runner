# 荧的动作工程

游戏直接使用 `Assets/Art/Traveler` 中的两个 FBX 和七张颜色贴图。更新动作时请将现有的 .meta 和 FBX 一起保留，避免更换 GUID。复制新 FBX 前请先在临时目录回读，核对两套模型各有 10 个同名动画片段。

## 重建

在 Blender 5.3 的独立后台进程中执行。以下命令以工程根目录为工作路径，最后三个参数是用户素材目录、导出的临时目录、可编辑工程路径。

```powershell
New-Item -ItemType Directory -Force .\Temp\Traveler
& 'D:\Blender 5.3\blender.exe' --background --factory-startup --python-exit-code 1 --python .\Tools\Traveler\build.py -- 'D:\模之屋素材' '.\Temp\Traveler' '.\Temp\Traveler\Lumine_Actions.blend'
```

- `prepare.py` 读取【荧_初升之星】的荧.fbx 和【荧-复地重天】目录下的 FBX。前者游戏显示名依项目要求为「初生之星」。只处理导入后的副本，统一朝向与单位，合并材质、整理表情通道、清理共面三角形。
- `motion.py` 中的 `Performer` 根据两个绑定姿势分别求解。Run、Idle、Glide 含一帧重复首帧，Unity 导入设置仅这三段勾选 Loop Time。与物理同步的动作以归一化时间采样，前进、腾空和横移由游戏控制。
- `build.py` 用临时 NLA 轨分别导出 Idle、Run、Left、Right、Jump、Dive、Roll、Land、Stumble、Glide。Unity 使用 Generic 骨架并保留自定义法线和表情。两套骨架不互换动画文件。
- 在并排预览工程中选择对应的 Rig，在动作编辑器切换 FirstStar 或 NewWorld 前缀的动作。用视口右上角的叠加层开关显示骨架。预览工程中的左右间距仅用于查看，导出时骨架均在原点。

## 资产检查

| 游戏显示名 | 顶点权重上限 | 三角面 | 骨骼 | 网格 | 材质 | 绑定姿态尺寸（米，宽 × 深 × 高） |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| 初生之星 | 4 | 17,419 | 194 | 1 | 3 | 1.050 × 0.489 × 1.542 |
| 复地重天 | 4 | 41,547 | 149 | 1 | 4 | 0.831 × 0.545 × 1.569 |

两套模型均保留了贴图镜像、独立材质共用的 UV 区域、分离顶点和双面发片等源资产细节。请勿全局合并重合点，或将现有 UV 当作唯一光照烘焙图集。原始资源由项目持有人提供，原文件仍在素材目录。

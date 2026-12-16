# 驿站商队 · 跑道障碍

九件障碍沿用原有的预制体、碰撞体、标签和运动组件。改造只替换模型与材质。八件静物各用一个网格，迎面驿车用车身和前后轮组三个网格。整套共 29,010 个三角形，11 个材质槽都指向 `M_WanderGoods`。

| 路上看到的标记 | 玩家操作 | 对应模型 |
| --- | --- | --- |
| 琥珀双羽向上 | 跳跃 | 单道矮栏、双道矮栏、麦捆 |
| 蓝色双羽向下 | 下滑翻滚 | 限高门 |
| 朱红交叉封签 | 换道躲避 | 木箱、酒桶、织物货车、迎面驿车 |
| 青色羽纹逐段亮起 | 正面跑上斜坡 | 木跳台 |

## 重新出图

使用 Blender 5.3。在工程根目录开启 PowerShell，运行下列命令。输出文件夹需为空，脚本在独立后台进程创建场景。

```powershell
& 'D:\Blender 5.3\blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/Caravan/caravan.py -- "$PWD\Temp\CaravanExport"
```

生成器先导出九个 FBX，保存可编辑的 `Windrise_Caravan.blend`，再逐一回读 FBX。全部检查通过才写出 `caravan-counts.json`。更新 Unity 工程时，只替换生成目录 `Assets/Art/Models/Mondstadt` 下对应的 FBX。保留仓库里的同名 `.meta`、材质和着色器，避免破坏现有预制体的引用。

## 调整造型

- `atelier.py` 提供木板、金属箍、铆钉和切面轮廓。每个构件在网格内保留独立连通分量，方便在 Blender 编辑模式中选中整件。
- `markers.py` 绘制珐琅扣和箭头，搭建矮栏与限高门。`road.py` 控制麦捆和坡板。`freight.py` 搭建货箱与桶架。`wagons.py` 搭建货车、驿车和轮辐。
- `Palette` 存放 sRGB 顶点颜色。`Pigment` 是第一个 UV 通道，横坐标编码表面工艺，纵坐标记录接缝遮蔽。请勿重新展开这个 UV。Unity 的 `WanderGoods.shader` 额外绘制木纹、布纤维、暖色车灯与坡板的流动羽光。
- `caravan.py` 维护生成顺序、原始外形尺寸、FBX 坐标系与轮轴层级。`proof.py` 回读文件并检查材质、网格标识、通行净空、坡向与车轮旋转余量。

## 回归要点

限高门中心净空为 1.25 米。斜坡从近端贴地升至远端 1.85 米，长 3.8 米。移动驿车两根轴在 Unity 本地坐标的位置分别是 `(0, 0.42, -1.25)` 与 `(0, 0.42, 1.25)`。保留 `Wheels_Front`、`Wheels_Rear` 这两个直接子节点。轮缘半径 0.42 米，轮组绕 X 轴旋转。排除穿过轴承的轴杆后，轮组全角度扫过的区域和车身至少相隔约 20 毫米。

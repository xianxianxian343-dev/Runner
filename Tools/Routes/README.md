# 风起蒙德 · 跑道编辑副本

`ExportRoutes.cs` 在独立 Unity 进程中读取 `Game1` 的实际路段和调色板。`routes.py` 依据导出的网格、贴图与参数，在 Blender 中创建一轮连续 520 米的三维场景。跑道仍由 Unity 工程内的预制体和着色器生成，游戏和正常构建都不依赖本目录。

## 打开与预览

打开 `Windrise_Routes.blend`，按空格查看巡览。按小键盘 0 进出相机视角。视图右上角的「显示叠加层」控制网格和选择轮廓。查看叶片剪影、半透明投影和光效时，用材质预览或渲染模式。实体模式可用顶点色检查造型，叶片会显示成未剪裁的卡片。

| 路段 | 区域 | 时间轴 | 主要地标 |
| --- | --- | --- | --- |
| 01–05 | 蒙德城 | 1–600 帧 | 商业街、风车广场、果酒湖大桥、晨曦酒庄、城墙 |
| 06–09 | 低语森林 | 601–1080 帧 | 林间拱门、星落浅滩、萤火桦林、风起地 |
| 10–13 | 风龙废墟 | 1081–1560 帧 | 荒风关隘、千风回廊、浮空环廊、风龙高塔 |

- 1 个 Blender 单位代表 1 米。正 Y 为前进方向，正 Z 为高度。按预制体编号每 40 米放置一段。时间轴上每 120 帧一个标记。镜头以每秒 10 米匀速前进，30 帧/秒，全程 52 秒。日照方向和垂直视角来自游戏场景。
- 在大纲视图展开地区和路段集合。每段都有「起点」空物体，移动它可整体调整该段。前五段能分别隐藏原街区与装饰。「下一圈远景」引用同一组城镇，方便在尾段看清衔接。需要只看单圈时隐藏这个集合。
- 选择风车叶片、浮石、飞燕、秋千或星盘，用曲线编辑器调整位移和旋转。树冠、飘带、蝶翼和植被的运动还使用形态键。局部动作根据 `WildsSurface.hlsl`、`Windbloom.shader` 和 `Airglow.shader` 的相位及权重生成，无须脚本驱动播放。
- Blender 材质重建了分阶受光、贴图剪裁、接触阴影、远雾和车道纹饰。天空、反射、流水、光带与微小笔触作了简化。挪动主光时可同步调整「晨光 · 色阶和远雾」节点组的点积方向。视觉与性能验收仍以 Unity 为准。
- 副本用于改造型、研究动效和制作分镜。游戏中的随机换序、星币、障碍、碰撞体、角色和界面留在 Unity。编辑 `.blend` 不会覆盖原始预制体。需要改动游戏时，按「工程中的原件」一节找到相应生成代码。

## 从 Unity 工程重建

推荐 Unity 2022.3.62f3 与 Blender 5.3。使用独立的临时 Unity 工程，在 PowerShell 切换到其根目录。工程需包含完整的 `Assets`、`Packages`、`ProjectSettings`、`Tools` 及 Git LFS 实体资源，且没有被其他 Unity 进程打开。把下面两行可执行程序的路径改为本机安装位置。

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe'
$blender = 'D:\Blender 5.3\blender.exe'
$root = $PWD.Path
$work = Join-Path ([IO.Path]::GetTempPath()) ('Windrise-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$inputDir = Join-Path $work 'Geometry'
$blend = Join-Path $work 'Windrise_Routes.blend'
$log = Join-Path $work 'ExportRoutes.log'
$script = Join-Path $root 'Tools\Routes\routes.py'
$helper = Join-Path $root 'Assets\Editor\ExportRoutes.cs'
if (Test-Path -LiteralPath $helper) { throw '临时工程里已存在同名脚本，请先核对。' }
Copy-Item -LiteralPath '.\Tools\Routes\ExportRoutes.cs' -Destination $helper -ErrorAction Stop
$argsUnity = '-batchmode -nographics -quit -projectPath "' + $root + '" -executeMethod Mondstadt.Tools.ExportRoutes.Run -routeOut "' + $inputDir + '" -logFile "' + $log + '"'
$build = Start-Process -FilePath $editor -ArgumentList $argsUnity -WindowStyle Hidden -Wait -PassThru
if ($build.ExitCode -ne 0 -or !(Test-Path -LiteralPath (Join-Path $inputDir 'routes.json'))) { throw "请检查 $log" }
& $blender --background --factory-startup --python-exit-code 1 --python "$script" -- --input "$inputDir" --output "$blend"
if ($LASTEXITCODE -ne 0) { throw 'Blender 生成失败' }
& $blender --background --factory-startup "$blend" --python-exit-code 1 --python "$script" -- --input "$inputDir" --verify
if ($LASTEXITCODE -ne 0) { throw 'Blender 复读校验失败' }
Write-Output $blend
```

导出器接收新目录或空目录，最后写入 `routes.json`。若原街区不在本次工作范围，可在 Unity 参数末尾加 `-routeNoCity`，保留八段野外和五套装饰。此时预览从第 601 帧开始，前五段只有装饰。每次生成 Blender 文件都要传入新的输出路径，并放在输入目录和 Unity 资源目录之外。只需修改材质或动画脚本时，可复用已有的 `Geometry` 文件夹。

普通 Python 3.12 加 NumPy 也能离线检查输入文件，不会打开或写入任何 Blender 文件。

```powershell
python "$script" --input "$inputDir" --check
```

## 网格与通道

| 名称 | 数据与用途 |
| --- | --- |
| `Pigment` | 点域 8 位 sRGB。野外与街景装饰的 A 保存表面分类。城镇依据 `WindCity` 调色板还原设色，正式着色颜色仍由各色板材质决定。 |
| `UV0.xy` | 植被图集坐标、合批色板位置或着色器原始参数。不是统一的烘焙展开。 |
| `UV0.zw` | 野外与街景装饰的风动、漂浮、遮蔽、相位和转轴参数。 |
| `WindZ`、`WindW` | 上一行的逐点副本，便于在几何节点中读取。形态键是生成时算好的结果，改这些属性不会重算已有动画。 |
| `UnitySurface` | 面域整数。原街区为色板序号，野外与装饰为表面编号。 |
| `UnityTwoSided` | 面域布尔值，只在有严格反绕副本的网格上创建。用于标记合并后的双面。 |
| `PartID`、`Source`、`UnityShader` | 物体自定义属性，可追踪分组编号、资产路径与绘制类别。 |

- `Windbloom.png` 以 sRGB 读取，Alpha 低于 0.46 的像素被剪去。`Patina.png` 是独立通道数据，按非颜色方式读取。两张贴图嵌入 `.blend`。
- 本版完整输入含 100 个渲染网格、2,141,308 个顶点和 1,159,432 个三角形。重建时拆出不同材质与动画转轴，共 502 个可编辑网格物体。364 个严格反向的同材质三角形副本合为双面，留下 1,159,068 个三角面。森林中的叶片、飘带和燕翼有意使用开口网格。导出器不会改动游戏的渲染或碰撞数据。
- `--verify` 供首次生成后使用。它对照原始网格逐件检查几何、索引绕序、自定义法线是否存在、UV、色值、双面标记和点属性，并检查贴图内嵌、动画与镜头。手工编辑后再次校验时，预期会报告差异。

## 工程中的原件

- 原街区在 `Assets/Prefabs/TrackSegments`，静态合批资产位于 `Assets/Art/Streets`，色板在 `Game1` 的 `WindCity` 组件。
- 五套装饰在 `Assets/Editor/Borough`、`Assets/Art/Borough` 和 `Assets/Prefabs/StreetDecorations`。
- 八段野外由 `Assets/Editor/Wilds` 中的脚本及 `Assets/Art/Wilds` 下的 `.windscape` 输入生成。详见 [工程说明](../../README.md)。

# 湖畔观景台

主页的城镇、草坡、积云和湖面共用一台透视相机。模型在 Blender 内生成，Unity 播放时不需要 Blender。

## 重建

在工程根目录执行以下 PowerShell 命令。修改 Blender 安装路径后，使用一个新的输出目录。脚本会检查独立后台环境，避免清空当前打开的文件。

```powershell
& 'D:\Blender 5.3\blender.exe' --background --factory-startup --python-exit-code 1 --python Tools/Vista/vista.py -- "$PWD\Temp\Windrise"
```

- 脚本先核验三座磨坊的转动净空。可转帆的外圈与周围建筑、树木、吊藤均按 360 度投影计算，并预留最强风动的位移。结果写入 `sail-clearance.json`。转轴与中心铜盖的接触面属于轮毂组件，不计入帆叶。修改磨坊比例时，请同步调整 `sail_sweep.py` 里的内圈尺寸。
- 在 Blender 打开 `Temp/Windrise/Windrise_Lakeside.blend` 查看 32 组场景网格、预览相机和风车转轴。工作台预览读取顶点色。按空格查看 60 秒的镜头运动、三架风车、积云、帆船与飞燕。波纹、倒影、草叶风动和后期柔光由 Unity 实时绘制。
- 将 `Dawn.fbx` 覆盖到 `Assets/Art/Lakeside`，保留项目里的 `.meta`。导入器保留法线与顶点色，禁用材质导入、动画和切线。
- 在 Unity 编辑模式执行「工具 / 风起蒙德 / 重建湖畔观景台」，检查控制台模型分组，再执行「校验资源和场景」。场景引用 `Overlook.prefab`，重建时保留原 GUID。

## 美术与运行时约定

- `forms.py` 定义几何、顶点色、受光预计算及 UV。颜色的透明度通道保存天空可见度，第一组 UV 的横坐标是表面类型，纵坐标是风动或拍翼权重。模型不使用贴图坐标展开，导入时不要自动生成替代 UV。
- `island.py`、`roofs.py` 和 `belfry.py` 搭建城墙、桥、民居、尖顶与风车。`pasture.py` 制作近景枝叶和草花，`skies.py` 生成山丘和积云。积云的 UV 纵坐标单独保存透光权重，负值是薄卷云。积云沿三条入射方向积分求出冷暖明暗，Unity 再按光线方向混入同一片天空。调整风车轴向时，同步更新 `vista.py` 和 `LakesideBuilder.cs` 的方位参数。
- `overlook_motion.py` 在 FBX 导出完成后为镜头、远景物体和燕子形态键生成曲线。燕子的拍翼和收翼由模型已有的 UV 权重决定。形态键只在 Blender 中预览，游戏由顶点程序驱动，不重复叠加动画。
- 水面以世界高度 0 为基准。水下只映射可见的岸上网格，和岸上共用模型数据。三组帆叶和两艘帆船分别用本地枢轴旋转。船的原点落在水线，倒影在镜面节点下共用船身的姿态及位移。URP 相机颜色纹理同时用于柔光和湖面取样，衣装在湖面之后绘制。
- 主页的光心在画面横向 73.4% 处，`WardrobeTurntable` 负责人物构图，`LakesideStage` 负责镜头平移和宽屏补偿。调整取景时同时复核两套衣装的近景、旋转和全身视图。

# 风翼纹章图集

`windprint.cjs` 用 SVG 路径绘制标题、星盘、手记纸张、金边、书签、翼纹、道具和交互图标。游戏读取预先生成的透明图集和坐标表，打开项目及构建均无需 Node.js。

## 重建

在工程根目录执行。当前图集使用 Node.js 26.13.1 与 sharp 0.35.5 生成。下面用临时目录安装依赖，避免把 node_modules 带入工程。

```powershell
$deps = Join-Path $env:TEMP 'Windrise-Atlas'
npm install --prefix "$deps" --no-save --no-package-lock sharp@0.35.5
$env:NODE_PATH = Join-Path $deps 'node_modules'
node Tools/Interface/windprint.cjs
```

生成器会覆盖以下两个文件。请成对提交，保留 Unity 的同名 .meta。

- `Assets/Art/Presentation/Resources/WindFolios.png` 是 2048 × 2048 的 RGBA 图集，当前有 48 枚图案。
- `Assets/Scripts/Presentation/WindAtlas.cs` 提供 `WindPrint` 枚举、坐标与九宫切片边界。运行时按需创建精灵，随后复用。

## 修改图案

1. 在 `windprint.cjs` 里修改图元或用 `add` 加入新的图案。名称需要能用作 C# 标识符。宽、高和切片按设计尺寸填写，四个切片值的顺序是左、下、右、上。
2. 运行生成器。它将 1024 × 1024 的设计画布放大两倍，生成代码同时换算 UGUI 自下而上的纹理坐标。若空间不足，优先减少留白或缩小大幅图案。
3. 在 `WindUI.Print` 或 `WindAtlas.Apply` 处引用枚举。在 Unity 中查看主页、指南、状态栏和结算页。拉伸纸张或按钮时，检查角花、细线和文字间距。
4. 重新运行「工具 → 风起蒙德 → 校验资源和场景」，确认图集、预制体和场景引用完好。

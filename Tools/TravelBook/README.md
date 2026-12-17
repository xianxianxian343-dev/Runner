# 旅途手记

交付目录的 `旅途手记.html` 内嵌了本次录制的 32 张图片、4 首配乐和 9 段委托操作示范。用浏览器直接打开即可，播放和切换章节无需联网。Windows 上用 Edge 测试过。游戏和构建流程都不依赖手记。

### 读者操作

- 点曲目开始试听，拖动播放条定位。曲目播放完成后自动转到下一首。
- 点大图放大，按左右键浏览当前章节，Esc 退出。
- 在「三地委托」选择地区和委托，点「看操作示范」。默认半速，可再按「半速」切回正常速度。拖动进度条，画面下方的操作提示会随进度更新。
- 录像由隔离测试版本通过换道、跳跃、翻滚和技能输入完成。提示根据该轮录像的六处距离标记计算，主要用于掌握节奏。镜像轮次的左右方向会调换。

### 改文字或版式

以下命令从 Unity 工程根目录执行，使用 Python 3.10 或以上版本。把 `$book` 改为本次交付的同名文件路径。打包器会从 HTML 提取媒体并使用当前模板，保留原文件。脚本只使用 Python 标准库。

```powershell
$book = 'D:\交付\旅途手记.html'
$dest = Join-Path $env:TEMP ('WindriseBook-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
py -3 .\Tools\TravelBook\publish.py $book --page "$dest\手记新版.html"
```

`guide.js` 编排主页、城景、委托、商店和竞速内容。页面结构在 `handbook.html`，样式在 `style.css` 和 `mobile.css`。示范的控制与版式在 `demo.js`、`demo.css`，提示时间点用 `cues.json` 里的秒数记录。

### 替换媒体

```powershell
py -3 .\Tools\TravelBook\publish.py $book --extract "$dest\素材"
# 在素材目录内保持文件名和媒体类型，替换想更新的画面或声音。
py -3 .\Tools\TravelBook\publish.py "$dest\素材" --page "$dest\替换素材后.html"
```

图像为 WebP，配乐为双声道 MP3。九段示范采用无声 H.264 MP4，960 × 540，每秒 30 帧。手记音频独立播放。更换示范时一并校正时间点和左右方向。项目仓库只保留模板和工具，已打包的媒体跟随交付的单文件手记保存。

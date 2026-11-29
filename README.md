# ONRIFE

Windows 桌面端的**图片超分**、**视频超分**与**视频补帧**工具，全部推理在本机完成，不联网、不上传素材。

- 超分引擎：Real-ESRGAN / waifu2x（ncnn + Vulkan）
- 补帧引擎：RIFE v4.6（ncnn + Vulkan）
- 音视频处理：FFmpeg
- 界面：C# / .NET Framework 4.x / WinForms，无第三方 UI 库
- 版本：1.0 · 平台：Windows 10 / 11（64 位）

> 安装包在右侧 [Releases](../../releases) 下载，引擎与模型已内置，装完即用。

---

## 功能

### 一、图片超分

| 能力 | 说明 |
| --- | --- |
| 引擎 | waifu2x（动漫）、Real-ESRGAN（通用） |
| 放大倍率 | 2× / 4× / 8× |
| 降噪 | T0 不降噪 / T1 轻度 / T2 中等 / T3 强（waifu2x） |
| 输出格式 | PNG / JPG / WebP |
| 渲染 | Vulkan GPU 自动选择，可分块处理大图 |
| 结果 | 处理完成直接预览，可打开输出目录 |

### 二、视频超分

| 能力 | 说明 |
| --- | --- |
| 流程 | FFmpeg 拆帧 → 逐帧超分 → 精确对齐 → 重新编码（保留音轨） |
| 目标分辨率 | 1080p / 2K / 4K / 8K 可选 |
| 超分模型 | Real-ESRGAN x4plus / x4plus-anime |
| 编码 | libx264 / libx265 / 硬件编码器，CRF 可调 |
| 音频 | 原样直通，不重编码 |
| 进度 | 逐帧进度与预计剩余时间，可随时取消 |

### 三、视频补帧

| 能力 | 说明 |
| --- | --- |
| 引擎 | RIFE v4.6（rife-ncnn-vulkan） |
| 目标帧率 | 24–240 fps，滑杆 + 60 / 120 / 240 快捷档 |
| 递进方式 | 2× 递进补帧（30 → 60 → 120 → 240），每轮输出中间帧 |
| 模式 | UHD 模式（2K 以上建议开启）、TTA 空间增强 |
| 渲染 | Vulkan GPU 列表可选，自动推荐 |
| 输出 | 编码器与 CRF 可调，可保留原音轨 |

### 四、任务队列

- 所有任务按顺序执行，支持「加入队列」「开始补帧」「全部取消」「清除已完成」
- 每个任务显示阶段、进度、状态，可单独取消
- 点击任务查看实时日志

### 五、界面与设置

- 浅色 / 深色主题，圆角无边框窗口，页面切换带滑入动画
- 首页：最近任务、三个功能入口、拖入文件直接识别
- 设置：设备配置、图形与推理后端、硬件编码能力、原生库自检、外观、关于
- 自检：引擎路径与就绪状态、Vulkan 设备枚举、CPU / 内存 / FFmpeg 版本

---

## 界面截图

| 首页 | 图片超分 | 设置 |
| --- | --- | --- |
| ![home](docs/readme/home.jpg) | ![image](docs/readme/image.jpg) | ![settings](docs/readme/settings.jpg) |

---

## 技术栈

| 模块 | 实现 |
| --- | --- |
| 语言 | C# 5 / .NET Framework 4.x |
| UI | WinForms，自绘控件（圆角卡片、滑杆、下拉、开关） |
| 超分 | [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN)、[waifu2x-ncnn-vulkan](https://github.com/nihui/waifu2x-ncnn-vulkan) |
| 补帧 | [RIFE](https://github.com/nihui/rife-ncnn-vulkan) |
| 音视频 | FFmpeg / FFprobe（随包分发） |
| 构建 | csc.exe（build.ps1），安装包由自研单文件引导器打包（build-setup.ps1） |

---

## 构建

源码不含引擎与模型（体积原因），补齐方式见 [`MODELS.txt`](MODELS.txt)。

需要：

- .NET Framework 4.x（系统自带）
- Windows SDK 的 `csc.exe`（`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`）

编译主程序：

```powershell
.\build.ps1
```

产物：`ONRIFE.exe`

打包安装程序：

```powershell
cd installer
.\build-setup.ps1
```

产物：`installer\out\ONRIFE-Setup-1.0.exe`（单文件，约 280 MB）

---

## 已知限制

- 仅支持 64 位 Windows
- 8K 输出对显存与磁盘速度要求较高，建议先用 10 秒片段试跑
- 补帧 240fps 会长时间占用 GPU
- 不处理 HDR / 10-bit 视频；音频仅直通

---

## 关于

- 作者：北原李依
- 联系 QQ：1437933815
- 官网：Beiyuannet.top

本软件为非商业项目，仅供学习与个人使用。

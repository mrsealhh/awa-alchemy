<p align="center">
  <img src="docs/assets/icon.png" width="112" alt="AwaAlchemy 图标" />
</p>

<h1 align="center">AwaAlchemy · 像素炼金实验室</h1>

<p align="center">
  <b>用纯 C# + AwAUI 打造的跨平台像素物理沙盒</b><br/>
  在 180 × 144 的像素反应场里倾倒沙、水、火、油、酸、熔岩……观察它们相遇，点亮一整本炼金手记。
</p>

<p align="center">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10-512bd4?style=flat-square" />
  <img alt="AwAUI" src="https://img.shields.io/badge/AwAUI-0.3.8-1b6fc9?style=flat-square" />
  <img alt="tests" src="https://img.shields.io/badge/tests-26%20passed-22a06b?style=flat-square" />
  <img alt="platform" src="https://img.shields.io/badge/Desktop%20%7C%20Web%20%7C%20Android%20%7C%20iOS%20%7C%20HarmonyOS-Full%20Platform-0b8e90?style=flat-square" />
  <img alt="license" src="https://img.shields.io/badge/license-MIT-f0a24a?style=flat-square" />
</p>

> 🌐 **在线试玩（WebAssembly）**：<https://mrsealhh.github.io/awa-alchemy/>
> ⬇️ **Windows 便携版（NativeAOT 单文件，约 12 MB，免安装）**：<https://github.com/mrsealhh/awa-alchemy/releases/latest/download/AwaAlchemy.exe>
> 📱 **Android APK（API 26+，约 13 MB，测试签名可侧载）**：<https://github.com/mrsealhh/awa-alchemy/releases/latest/download/AwaAlchemy-Android.apk>
> 🏆 参赛作品 · **AwAUI 24 小时 AI 造物赛**（2026-12-23 ~ 12-24）

![AwaAlchemy 桌面端运行截图](docs/assets/screenshot-desktop.png)

## 这是什么

**AwaAlchemy** 是一个本地优先、离线开箱即用的像素炼金沙盒：从 8 种基础元素起步，在反应场中自由绘制，让元素彼此相遇并发生反应；**第一次触发某条配方时，会解锁新的元素与配方，收录进「炼金手记」**。16 种元素、9 条配方、5 个预设场景，所有进度自动保存在本机，并可一键把当前反应场导出为 PNG 图片。

它不是静态演示，也不是 WebView 套壳：模拟核心是纯 C# 的确定性网格物理，界面由 `.awaui` 组件、Shadcn/Tailwind 与 `DrawingSurface` 原生绘制构成；**同一份共享 UI 核心**同时驱动桌面端（Windows / macOS / Linux）、浏览器端（WebAssembly）、Android、iOS 与 HarmonyOS NEXT。

## 双端截图

| 桌面端 · Desktop（真机运行） | 浏览器端 · WebAssembly（在线版） |
| --- | --- |
| ![桌面端](docs/assets/screenshot-desktop.png) | ![浏览器端](docs/assets/screenshot-browser.png) |

| 炼金工坊场景 | 清空确认弹窗 |
| --- | --- |
| ![炼金工坊](docs/assets/screenshot-bench.png) | ![确认弹窗](docs/assets/screenshot-dialog.png) |

> 浏览器端截图记录了完整闭环：点击「继续」→ 选择「火」→ 在沙丘上拖动 → 触发 `沙 + 火 → 玻璃`，解锁「玻璃」并弹出新配方提示。

### 移动端 · 手机竖屏（390 × 844 触摸实测）

| 反应场（触控绘制 / 新配方提示） | 元素（三列调色盘 + 画笔 + 说明） | 图鉴（配方手记 + 成分环形图） |
| --- | --- | --- |
| ![移动端反应场](docs/assets/screenshot-mobile-stage.png) | ![移动端元素](docs/assets/screenshot-mobile-palette.png) | ![移动端图鉴](docs/assets/screenshot-mobile-codex.png) |

| H5 启动层（WebAssembly 加载中） | 小屏 360 × 640 | 横屏 844 × 390 |
| --- | --- | --- |
| ![H5 启动层](docs/assets/screenshot-mobile-splash.png) | 小屏自动收紧间距与工具栏 | 单行顶栏 + 紧凑底栏，画布保持可用 |

> 移动端不是把桌面布局等比缩小：≤ 900px 自动切换为底部导航（反应场 / 元素 / 图鉴）、反应场内快捷元素条、三列元素网格、大号触控按钮与安全区底部留白；在元素页点选后会自动回到反应场。

## 核心玩法

1. **选择元素**：左侧调色盘提供 16 种元素；初始解锁 8 种基础元素（沙、水、火、石、木、油、种子、冰），其余 8 种通过反应发现。
2. **绘制反应场**：按住左键拖动绘制（连续笔迹，Bresenham 补间），右键或切换橡皮擦清除；笔刷 1–10 格可调。
3. **观察反应**：木与植物被点燃后会在原地缓慢炭化、向邻近可燃物蔓延，直到整块烧成灰烬（不会变成上升的火而“反重力”飘走）；火会点燃油与火药；水能灭火并汽化；熔岩遇水凝固；烟溶入水成酸；酸腐蚀固体；灰 + 油 + 火可炼成火药并引发连锁爆燃……
4. **发现与收集**：第一次生成隐藏元素即解锁对应配方与元素，顶部弹出新发现提示，右侧「炼金手记」记录进度；所有进度（元素、配方、当前场景）通过 `Platform.Preferences` 持久化。
5. **预设场景**：火泉谷、冰火岛、沙海遗迹、炼金工坊、空白画布。场景只使用 8 种基础元素搭建；点击场景后自动开始运行。
6. **控制与导出**：暂停/继续、单步推进、0.5× / 1× / 2× / 4× 模拟速度、清空（带确认弹窗）、重置图鉴、导出当前反应场为 PNG（纯 C# PNG 编码器，桌面端原生保存对话框，浏览器端下载）。

### 元素与配方

| 元素 | 家族 | 来源 | 元素 | 家族 | 来源 |
| --- | --- | --- | --- | --- | --- |
| 沙 Sand | 粉末 | 初始 | 植物 Plant | 固体 | 种子 + 水 |
| 水 Water | 液体 | 初始 | 灰 Ash | 粉末 | 木 / 植物燃烧 |
| 火 Fire | 能量 | 初始 | 蒸汽 Steam | 气体 | 水 + 火 / 熔岩 + 水 |
| 石 Stone | 固体 | 初始 | 玻璃 Glass | 固体 | 沙 + 火 |
| 木 Wood | 固体 | 初始 | 熔岩 Lava | 液体 | 石 + 火 |
| 油 Oil | 液体（浮于水） | 初始 | 烟 Smoke | 气体 | 木 / 油燃烧 |
| 种子 Seed | 粉末 | 初始 | 酸 Acid | 液体 | 烟 + 水 |
| 冰 Ice | 固体 | 初始 | 火药 Gunpowder | 粉末 | 灰 + 油 + 火 |

**9 条可发现配方**：汽化、萌芽、余烬、黑烟、琉璃、熔融、酸雨、火药、爆燃。此外还有大量未写入手记的物理互动：沙沉入水、油浮在水面、冰遇热融化、熔岩点燃可燃物、酸把岩石/草木化作青烟、蒸汽升腾后冷凝回水、火药引爆冲击波等。

## 运行步骤

### 环境要求

- **.NET SDK 10**（项目目标框架 `net10.0`，使用 `dotnet --list-sdks` 确认存在 10.0.x）
- 桌面端：Windows 10/11、macOS 或 Linux（桌面宿主支持三平台；本次在 Windows 11 实机验证）
- 浏览器端（可选）：`wasm-tools-net10` 工作负载；本地静态文件服务器（如 Python 3 或 `dotnet serve`）

### 1. 桌面端

```powershell
git clone https://github.com/mrsealhh/awa-alchemy.git
cd awa-alchemy
dotnet run --project src/AwaAlchemy.Desktop/AwaAlchemy.Desktop.csproj -c Release
```

也可以直接打开 Debug 构建体验 DevTools（F12 拾取元素，`Ctrl+Shift+I` 开关面板，`--devtools` 启动即打开）：

```powershell
dotnet run --project src/AwaAlchemy.Desktop/AwaAlchemy.Desktop.csproj
```

### 2. 浏览器端（WebAssembly）

```powershell
dotnet workload install wasm-tools-net10
dotnet publish src/AwaAlchemy.Browser/AwaAlchemy.Browser.csproj -c Release -o artifacts/browser
cd artifacts/browser/wwwroot
python -m http.server 8765
# 打开 http://127.0.0.1:8765/
```

也可以运行 `dotnet run --project src/AwaAlchemy.Browser/AwaAlchemy.Browser.csproj`（需要已安装 `wasm-tools-net10`）。

### 3. 测试

```powershell
dotnet test tests/AwaAlchemy.Tests/AwaAlchemy.Tests.csproj -c Release
```

当前 **26 / 26** 测试通过：18 个模拟核心单元测试 + 8 个状态/无头 UI 集成测试。

### 4. 重新生成图标 / 字体子集（可选）

```powershell
python tools/make_icon.py       # 依赖 Pillow；生成 docs/assets/icon.png、assets/app.ico、favicon
python tools/subset_font.py     # 依赖 fonttools；从系统 Noto Sans SC 生成浏览器字体子集
```

## 移动端与全平台

| 平台 | 入口项目 | 现状 |
| --- | --- | --- |
| Windows 10/11 x64 | `src/AwaAlchemy.Desktop` | ✅ 实机运行；NativeAOT 单文件约 12.3 MB |
| macOS / Linux | `src/AwaAlchemy.Desktop` | ✅ 同一桌面头项目；需在对应系统构建（本次未实机验证） |
| Browser WebAssembly | `src/AwaAlchemy.Browser` | ✅ 1440×900 桌面与 390×844 触摸仿真均验证，已部署 GitHub Pages |
| Android 8.0+（API 26+） | `src/AwaAlchemy.Android` | ✅ Release APK 构建成功（约 13.2 MB，测试签名）；本机无模拟器/真机，安装运行验证待设备 |
| iOS 15+ / iPadOS | `src/AwaAlchemy.iOS` | ✅ `net10.0-ios26.0` 编译通过（iossimulator-x64）；需 macOS + Xcode 运行/签名 |
| HarmonyOS NEXT | `src/AwaAlchemy.HarmonyOS/Native` | ✅ NativeAOT 托管工程编译通过；完整 ArkTS XComponent 壳需 `awaui harmony` / DevEco 打包 |

### 移动端适配要点

- **H5 启动与展示**：`index.html` 内置启动画面（WebAssembly 运行时与中文字形加载提示、慢网文案、失败重试）；`viewport-fit=cover` + `touch-action: none` + 安全区留白；提供 `manifest.webmanifest`、`apple-touch-icon`、`theme-color`，可“添加到主屏幕”以 standalone 方式打开；小屏（≤720px 高）与横屏各有紧凑断点。

- **一套共享核心**：Android / iOS / HarmonyOS 头项目只负责宿主接入，界面、状态、模拟、持久化与桌面/Web 完全共用同一份 `AwaAlchemy` + `AwaAlchemy.Core`。
- **响应式三 Tab**：宽度 ≤ 900px 自动切换为底部导航「反应场 / 元素 / 图鉴」，宽屏三栏布局不受影响；≤ 380px 元素网格自动降为两列。
- **触控优先**：`DrawingSurface` 通过统一指针管线处理鼠标/触控/触控笔；反应场内提供可换行的快捷元素条，无需来回切页；在「元素」页点选后自动返回反应场。
- **安全区与状态栏**：移动端壳接入 `ISystemBarsService.SetStatusBarStyle(Default)`；底部导航使用 `env(safe-area-inset-bottom)` 适配刘海与手势条。
- **中文字体**：浏览器端内置 175 KB 的 Noto Sans SC 静态子集（`tools/subset_font.py` 可随文案变化重新生成）；Android / iOS / HarmonyOS 直接使用系统字体。

### Android 构建 / 安装

需要 `.NET 10` 的 Android workload 与 Android SDK（API 36 平台）：

```powershell
$env:ANDROID_HOME = "<Android SDK 路径>"
dotnet build src/AwaAlchemy.Android/AwaAlchemy.Android.csproj -c Release -f net10.0-android
adb install src/AwaAlchemy.Android/bin/Release/net10.0-android/com.mrsealhh.awalchemy-Signed.apk
```

也可以直接下载 Release 中的 `AwaAlchemy-Android.apk`（测试签名，侧载时需允许未知来源）。

### iOS / HarmonyOS

```powershell
# iOS（需要 macOS + Xcode；Windows 上可完成编译检查）
dotnet build src/AwaAlchemy.iOS/AwaAlchemy.iOS.csproj -c Release -f net10.0-ios26.0

# HarmonyOS NEXT NativeAOT 原生库
dotnet build src/AwaAlchemy.HarmonyOS/Native/AwaAlchemy.HarmonyOS.csproj -c Release
```

## 操作速查

| 操作 | 方式 |
| --- | --- |
| 绘制 | 在反应场按住左键拖动 |
| 擦除 | 按住右键拖动，或开启「橡皮擦」后左键绘制 |
| 调整笔刷 | 左侧 `− / +` 或滑块（1–10 格） |
| 暂停 / 继续 | 底部主按钮；暂停后画面中央有提示胶囊 |
| 单步推进 | 暂停时点击「单步」，一格一格观察反应 |
| 切换速度 | 0.5×（20 Hz）/ 1×（40 Hz）/ 2×（80 Hz）/ 4×（160 Hz） |
| 切换场景 | 顶栏场景胶囊；切换后自动运行 |
| 导出图片 | 底部「导出 PNG」→ 5× 放大（900 × 720）写入文件 |

## AwAUI 特性运用

- **`.awaui` 单文件组件**：`MainView.awaui`（主界面）、`AppIcon.awaui`（内联 SVG 图标集）、`LiveCounters.awaui`（高频计数隔离）、`CompositionPanel.awaui`（成分图表卡片）。
- **Shadcn + Tailwind v4 + 自定义 CSS**：`AwAUI.Shadcn` 的 `Slider`（笔刷）与 `Dialog`（清空/重置确认）、`AwAUI.Tailwind` 与独立 `Styles/app.css` 设计系统（琥珀 × 青色，暗色炼金实验室风格，响应式断点）。
- **AwAUI Charts**：`PieChart` 环形图展示反应场实时元素占比，带 hover 提示、键盘导航和自绘双列图例。
- **高性能自绘**：`DrawingSurface` + `AwAUI.Graphics.Bitmap`（180 × 144 RGBA，`ImageSampling.Nearest` 最近邻放大）+ 网格叠加线；指针拖拽全程不写入响应式状态，直接更新像素与 `InvalidatePaint()`。
- **零重建热路径设计**：持续模拟、位图刷新与指针绘制均在 `SandboxView` 内命令式完成；`LiveCounters` 与 `CompositionPanel` 独立订阅统计状态，避免高频更新导致整页重建；模拟 40 Hz、画面最多 30 fps 刷新解耦。
- **指针捕获与补间**：`SetPointerCapture` 保证拖出画布仍连续；Bresenham 补间避免快速拖动断笔。
- **响应式状态**：`[State]`、`State<T>`、`@key`、稳定方法组回调；`Store` 只发布离散 UI 事实。
- **跨平台统一 API**：`Platform.Preferences` 持久化进度（桌面与浏览器通用）、`Platform.Files.PickSaveFileAsync` 导出 PNG、`AwAUI.Platform` 指针事件统一处理鼠标/触控/触控笔。
- **DevTools**：Debug 构建启用 `UseDevToolsPanel()`；桌面按 F12 检查元素/样式/性能，浏览器支持 `?devtools` 停靠面板。
- **无头测试**：`AwAUI.Headless` + xUnit 验证挂载渲染、状态流转、发现解锁与重置逻辑。
- **全平台覆盖**：同一 `AwaAlchemy` 共享核心被 Desktop / Browser / Android / iOS / HarmonyOS 五个头项目引用；桌面、Web 与移动竖屏均有实机或仿真截图，Web 版已部署到 GitHub Pages。

## 项目结构

```text
awaui-alchemy/
├─ src/
│  ├─ AwaAlchemy.Core/            # 纯 C# 模拟核心（零 UI 依赖，NativeAOT 友好）
│  │  ├─ MaterialCatalog.cs       # 16 种元素 + 9 条配方 + 密度/家族元数据
│  │  ├─ AlchemyWorld.cs          # 180×144 网格、反应、物理、发现、SplitMix32 RNG
│  │  ├─ Scenarios.cs             # 5 个只用基础元素的预设场景
│  │  └─ PngWriter.cs             # 纯 C# PNG 编码器（ZLibStream + CRC32）
│  ├─ AwaAlchemy/                 # 共享跨端 UI 核心（.awaui + C#）
│  │  ├─ Pages/MainPage.cs        # 宿主页面：生命周期 + Preferences 绑定
│  │  ├─ Pages/MainView.awaui     # 三栏炼金工作台
│  │  ├─ Components/              # SandboxView、AppIcon、LiveCounters、CompositionPanel
│  │  ├─ AlchemyStore.cs          # 离散 UI 状态 + 发现队列 + 统计 + 持久化
│  │  └─ Styles/app.css           # Tailwind v4 主题 + 设计系统
│  ├─ AwaAlchemy.Desktop/         # 桌面宿主（Win/macOS/Linux）
│  ├─ AwaAlchemy.Browser/         # WebAssembly 宿主 + 字体子集
│  ├─ AwaAlchemy.Android/         # Android 宿主（API 26+，含启动图标）
│  ├─ AwaAlchemy.iOS/             # iOS / iPadOS 宿主
│  └─ AwaAlchemy.HarmonyOS/Native # HarmonyOS NEXT NativeAOT 原生库
├─ tests/AwaAlchemy.Tests/        # xUnit + AwAUI.Headless 测试
├─ tools/                         # 图标生成、字体子集脚本
├─ docs/assets/                   # 图标与 README 截图
└─ THIRD-PARTY-NOTICES.md
```

### 模拟与渲染要点

- **网格**：180 × 144 = 25,920 格；`Material[]` + 寿命 `byte[]` + 移动标记 `bool[]`。
- **确定性**：每个 `AlchemyWorld` 自带 SplitMix32 状态；相同种子与输入产生相同结果，核心测试可精确断言。
- **反应阶段**：8 邻域扫描火/种子/烟/熔岩/酸；先反应再物理，避免移动导致漏判。
- **物理阶段**：粉末下落/斜落并沉入液体；液体下落、斜落、按分散度横向铺开（熔岩每 3 tick 移动一次模拟黏稠）；气体上浮并侧向漂移；火原地燃烧，仅 6% 概率缓慢上飘；蒸汽冷凝、烟消散、火留下烟。
- **发现链**：生成隐藏元素时自动解锁对应配方与元素（`DiscoverForMaterial`），通过队列交给 UI 弹出提示，不阻塞模拟。
- **渲染**：`SandboxView` 维护一个 180×144 `Bitmap`，逐行 `GetRow` 写入 RGBA，`DrawImage(..., Nearest)` 放大；空元素为深墨背景，火焰/熔岩/酸用 4 档动态色阶，水/烟/蒸汽用 2 档缓动色阶，沙/石/木等用轻微棋盘纹理。
- **交互**：64 位指针 ID 捕获 + 右键擦除 + Bresenham 补间；`OnPointerUp` 时才同步一次统计，拖动过程零响应式写入。

## 测试覆盖

- `CoreTests`（18）：初始解锁、沙落体、沙沉水/油浮水、水灭火成汽、火烤沙成玻璃、种子遇水成植物、灰油火→火药→爆燃、**木头原地炭化并完整烧成灰、水可浇灭阴燃木头**、火烤石成熔岩、烟遇水成酸、熔岩遇水凝固、酸腐蚀固体、进度恢复无 toast、重置图鉴、场景只含基础元素、圆形笔刷擦除、计数与 PNG 文件头校验等。
- `MainPageTests`（8）：主页面挂载渲染、暂停初始状态与锁定元素不可选、画笔/速度/场景控制、发现流向解锁与 toast、重置进度、MainView 对选择/发现/暂停的响应、暂停单步推进。

## AI 工具声明

本项目在 24 小时赛程内由 **OpenCode CLI** 驱动 **DeepSeek V4.1 Flash** 编码智能体协助完成；人类负责选题方向、规则核对、体验验收与最终打磨。所有源码均为本仓库在活动开始后从零编写，未复用已有项目源码、素材或媒体资源。

## 原创与合规

- 仓库在活动开始后（2026-12-23）新建，公开可访问；已 Star 官方仓库 <https://github.com/AwAUI/AwAUI> 并保持。
- 全部素材自有或合规范：应用图标与界面由本项目脚本/应用自身生成，字体为 SIL OFL 1.1 的 Noto Sans SC 子集（随附许可证全文）。
- 第三方组件列表见 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)。

## License

[MIT](LICENSE) © 2026 mrsealhh / AwaAlchemy contributors

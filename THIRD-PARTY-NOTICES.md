# Third-party notices / 第三方依赖声明

AwaAlchemy 的应用逻辑、UI 组件、像素模拟、PNG 编码器与图标脚本均为本次比赛新仓库原创编写，未复制任何既有项目源码。以下第三方组件以依赖或资源形式使用：

| 组件 | 版本 / 来源 | 许可 | 用途 |
| --- | --- | --- | --- |
| **AwAUI** 及其官方包（`AwAUI`、`AwAUI.Markup`、`AwAUI.Shadcn`、`AwAUI.Tailwind`、`AwAUI.Charts`、`AwAUI.Icons.Lucide`、`AwAUI.Desktop.App`、`AwAUI.Browser.App`、`AwAUI.Android.App`、`AwAUI.iOS.App`、`AwAUI.HarmonyOS.App`、`AwAUI.DevTools`、`AwAUI.Headless`、`AwAUI.Imaging` 等） | 0.3.8 · <https://github.com/AwAUI/AwAUI> | 遵循 AwAUI 官方许可（见上游仓库） | 跨平台原生 UI 引擎、图表、无头测试、DevTools |
| **Noto Sans SC**（仅浏览器端静态子集 `NotoSansSC-Medium.ttf`） | Google / Adobe · 由系统字体 `NotoSansSC-VF.ttf` 生成静态字重并子集化，见 `tools/subset_font.py` | SIL Open Font License 1.1（全文见 `src/AwaAlchemy.Browser/wwwroot/fonts/OFL.txt`） | Browser 端中文字形回退 |
| **Lucide 图标风格参考** | <https://lucide.dev> · ISC License | ISC | `AppIcon.awaui` 中的内联 SVG 路径为本项目按 24px 网格手写/改编 |
| **xUnit / xunit.runner.visualstudio / Microsoft.NET.Test.Sdk** | 见测试项目 csproj | Apache-2.0 / MIT | 仅测试工程使用，不随应用分发 |

说明：

- 应用图标、README 配图与界面截图均由本项目脚本或应用自身生成（`tools/make_icon.py`、应用内「导出 PNG」与浏览器/桌面实机截图）。
- 浏览器端字体子集只包含界面实际用到的 488 个字形，约 170 KB，不包含完整字体文件。

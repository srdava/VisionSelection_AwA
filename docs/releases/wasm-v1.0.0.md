# VisionSelection WebAssembly 版 v1.0.0

**发布日期：** 2026-12-23 · **标签：** `wasm-v1.0.0` · **运行环境：** 支持 WebAssembly 的现代桌面浏览器（Chrome / Edge / Firefox / Safari）

VisionSelection 机器视觉方案选型台的 WebAssembly 发行版：与 C# 桌面版共享同一套界面、计算引擎与导出器，基于 **AwAUI 0.3.8（`AwAUI.Browser.App`）+ AwA.Arc 0.3.4** 运行于浏览器 `<canvas>`，随包内置 Noto Sans SC 中文字体，无需任何后端服务。

> **在线体验：** <https://srdava.github.io/VisionSelection_AwA/>（GitHub Pages 托管，由 `.github/workflows/pages.yml` 在 `main` 更新时自动构建部署；也可按下方步骤下载离线部署到自有静态服务器）。

## 下载

| 文件 | 大小 | SHA-256 |
|---|---|---|
| `VisionSelection-WebAssembly-1.0.0.zip` | 约 57.7 MB | `a3c2aa4543fbb3497b0539bb40365451b6b2453e50c151c9ae4dc97c3406c5b3` |

校验文件 `SHA256SUMS.txt` 随本 Release 一并提供。

## 部署与使用

1. 下载并解压 `VisionSelection-WebAssembly-1.0.0.zip`，得到静态站点目录（含 `index.html`、`main.js`、`_framework/`、`_content/`、`fonts/`）。
2. 将该目录部署到任意静态文件服务器（支持 HTTPS 或 localhost）作为站点根目录；**不要用 `file://` 直接双击打开 `index.html`**。
3. 本地快速预览：

   ```bash
   cd VisionSelection-WebAssembly-1.0.0
   python -m http.server 8137 --bind 127.0.0.1
   # 浏览器访问 http://127.0.0.1:8137/
   ```

4. 建议浏览器窗口宽度 ≥ 1280px（推荐 1600×960 以上）；可追加 `?renderer=software` 强制软件渲染（默认 WebGL2，不可用时自动回退）。
5. 数据持久化：`localStorage["vision-selection-workbench-v1"]`（与原 Web 版键名兼容）；清除站点数据会重置工作台。
6. 文件导入走浏览器文件选择；导出（xlsx / docx / HTML / Markdown / CSV）通过浏览器保存文件选择器或下载完成。

## 本版亮点

- 与桌面版一致的全部功能：需求 Inspector、5 格 KPI、7 个中心工作区（2D 光路、规格对比、进光 / 误差链、硬件反推、像素仿真、WD / 光圈曲线、公式边界）、三档方案与 BOM、器件库管理、多工位项目与整线规划、3D 选型（Beta）、一键导出。
- 内嵌 38 款工业相机 / 24 款镜头 / 16 款光源 / 13 款 3D 传感器 / 4 个 3D 模板；Noto Sans SC 中文字体随站点分发（SIL OFL 1.1）。
- 纯静态部署：无需 .NET 运行时、无需服务端接口；产物内含未压缩资源及 `.br` / `.gz` 预压缩副本（`wwwroot` 内容已作为压缩包顶层目录）。
- 深色 / 浅色主题切换并持久化；中文界面、图示与导出内容在浏览器内闭环。

## 验证情况

- 发布站点经普通静态服务器（Python `http.server`）在 Chrome 中实测启动：完整三栏工作台、KPI、2D 光路、中文渲染均正常。
- `localStorage` 写入 `vision-selection-workbench-v1` 验证通过，刷新后状态保留。
- 引擎与导出逻辑与桌面版共用同一代码：`VisionSelection.Core.Tests` 53/53 项、`VisionSelection.App.Tests` 全部通过。

## 已知限制

- 未启用裁剪且为单线程解释执行，首包体积（约 60 MB 压缩包）与运行性能低于桌面版；首次加载需下载运行时与中文字体。
- 按桌面横向工作台布局设计，视口宽度 < 1280px 时中栏会被压缩，不建议在手机竖屏使用。
- 未启用 PWA 离线缓存清单；离线复用依赖浏览器对静态资源的常规缓存。
- 浏览器文件保存受沙箱与用户手势限制（`showSaveFilePicker` 不可用时回退为直接下载）。
- 3D 选型模块为 Beta；导出 Word / Excel 为精简 OOXML。

## 相关链接

- 源码与文档：<https://github.com/srdava/VisionSelection_AwA>
- 使用与构建说明：[README.md](https://github.com/srdava/VisionSelection_AwA/blob/main/README.md)
- 项目 About：[docs/ABOUT.md](https://github.com/srdava/VisionSelection_AwA/blob/main/docs/ABOUT.md)
- 同版本 C# 桌面版发行：<https://github.com/srdava/VisionSelection_AwA/releases/tag/desktop-v1.0.0>

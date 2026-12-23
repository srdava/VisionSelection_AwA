# VisionSelection · 机器视觉方案选型台（AwAUI 版）

> 从检测需求出发，一站式完成**工业相机 / 镜头 / 光源选型、光学与打光核算、整线 BOM 与评估报告**的机器视觉方案选型工具。
> 界面与交互基于 **AwAUI 0.3.8 + AwA.Arc 0.3.4**（纯 C# 自绘 UI），计算引擎为纯 C# 实现；同一套业务与界面代码同时提供 **C# 桌面版** 与 **WebAssembly 浏览器版**。

VisionSelection 原为「React 19 Web 工作台 + 微信小程序 + TypeScript 共享引擎」的 Monorepo，本项目以 AwAUI 从零重写：计算引擎（`VisionSelection.Core`）逐函数移植自原 `packages/core`，并通过与原 TypeScript 引擎输出逐字段比对的 53 项金标准测试；界面全部采用 AwA.Arc 组件与语义 token，保留原三栏工作台、KPI 条、2D 光路、像素仿真、3D 选型等核心视图与交互。

## 主界面

![VisionSelection 主界面：左侧需求 Inspector、中间 KPI 与 2D 光路工作区、右侧方案与 BOM](docs/images/screenshot-main.png)

_C# 桌面版 v1.0.0 主界面（1920×1080，浅色主题，默认示例项目「铝壳表面划痕检测」，当前工作区为 2D 光路）：左栏为需求输入 Inspector，中栏顶部为 5 格 KPI 实时核算、下方为中心工作区（2D 光路 / 规格对比 / 进光误差链 / 硬件反推 / 像素仿真 / 曲线 / 公式边界），右栏为三档方案与工位 BOM。_

- 项目主页 / 源码：<https://github.com/srdava/VisionSelection_AwA>
- **在线体验（WebAssembly 版，GitHub Pages）**：<https://srdava.github.io/VisionSelection_AwA/>
- 关于项目：见 [`docs/ABOUT.md`](docs/ABOUT.md)；原项目 → 新项目对照见 [`docs/重写对照说明.md`](docs/重写对照说明.md)；版本更新记录见 [`CHANGELOG.md`](CHANGELOG.md)。

> 在线站点由 GitHub Actions 工作流 [`.github/workflows/pages.yml`](.github/workflows/pages.yml) 在 `main` 分支更新时自动构建并部署；也可下载下方 WebAssembly Release 产物部署到任意自有静态服务器（无需 GitHub Pages）。

---

## 发布版本与下载（v1.0.0）

| 版本 | GitHub Release | 发布产物 | 运行要求 |
|---|---|---|---|
| **C# 桌面版 v1.0.0** | [`desktop-v1.0.0`](https://github.com/srdava/VisionSelection_AwA/releases/tag/desktop-v1.0.0) | `VisionSelection-Desktop-1.0.0-win-x64.zip`（39,020,173 字节，自包含单文件，无需安装 .NET） | Windows 10/11 x64，推荐 1920×1080 |
| **WebAssembly 版 v1.0.0** | [`wasm-v1.0.0`](https://github.com/srdava/VisionSelection_AwA/releases/tag/wasm-v1.0.0) | `VisionSelection-WebAssembly-1.0.0.zip`（60,445,573 字节，解压即静态站点） | 支持 WebAssembly 的现代浏览器（Chrome / Edge / Firefox / Safari），通过 HTTP(S) 访问，窗口宽度 ≥ 1280px |

校验和（`SHA256SUMS.txt` 随两个 Release 一并提供）：

```text
7dd4809f0af84a2cd2646b774ff2768447cfbaed466c39109e09b56fbf083dc8  VisionSelection-Desktop-1.0.0-win-x64.zip
a3c2aa4543fbb3497b0539bb40365451b6b2453e50c151c9ae4dc97c3406c5b3  VisionSelection-WebAssembly-1.0.0.zip
```

> 两个版本的业务功能、计算模型与导出格式完全一致；差异仅在宿主：桌面版为本地窗口 + 本地文件读写，WebAssembly 版为浏览器画布 + 浏览器存储/下载。桌面版目前仅发布 `win-x64` 产物；macOS / Linux 可按下方「从源码构建」使用对应 RID 自行发布。

---

## 主要功能

- **需求输入（左栏 Inspector）**：应用场景与采集模式（5 类应用 × 面阵静止 / 面阵飞拍 / 线阵扫描）；工件视野与精度目标（mm/µm 单位切换、按最小特征或直接指像素）；安装空间与光学约束（WD 区间、安装限高、F#、强制远心）；节拍与运动参数；工件材质与目标特征；打光方案与现场约束（智能推荐 / 手动自选 7 类光源、波长色、尺寸功率倾角、辅光源、偏振/窄带滤光/频闪）；AI 深度学习开关。
- **5 格 KPI 与实时核算**：实际像元精度、实际视场 / 工作距离、核算景深与艾里斑、曝光与接口带宽占用、综合校核（含相对进光指数、方案评分与预估价格）。
- **7 个中心工作区**
  1. **2D 光路**：侧视光路剖面、俯视 FOV 覆盖与多相机拼接图、侧视 + 俯视并排；FOV 光锥、景深带、光源光线、WD / 总高 / 安装限高标注。
  2. **规格对比**：三档方案横向 PK 矩阵、自选相机/镜头对比（最多 3 组）、快捷加入品牌、一键切换方案。
  3. **进光 / 误差链**：相对照度指数与 6 因子拆解、进光提升建议；误差链 RSS 合成、占比条、自动标定板推荐。
  4. **硬件反推**：由已有相机 / 镜头 / 工作距离 / 光圈 / 曝光 / 线速反推可检最小缺陷、精度、景深、最高线速与风险提示。
  5. **像素仿真**：4 类工程靶标 + 上传工件实拍图，左侧理想特征、右侧相机像素采样（自动灰度、像素网格、视窗宽度调节、覆盖像素统计）。
  6. **WD / 光圈曲线**：WD–FOV 曲线、F#–景深 / 艾里斑权衡曲线与各光圈档位对照表。
  7. **公式边界**：公式账本（表达式、代入、结果、换算依据、适用边界）与全项工程校核清单。
- **方案与 BOM（右栏）**：经济 / 均衡 / 高精度三档方案切换、核心硬件锁定、打光策略与防呆预警、打样 Checklist、工位 BOM 明细与工程备注。
- **弹窗与导出**：器件库管理（相机 / 镜头 / 光源增删改查、Excel 模板导入导出、重置）；多工位项目管理（项目 / 工位 CRUD、整线采集卡 / 24V 电源 / 工控机规划、整线 BOM 汇总）；一键导出 **Excel 多表 BOM（.xlsx）、Word 方案书（.docx）、打印版 HTML 报告、当前工位 Markdown、整线 BOM CSV**。
- **3D 选型工作台（Beta）**：线激光轮廓仪与 3D 结构光双技术路线，4 个 3D 场景模板，测量空间 / 遮挡盲区示意、校核清单、三档方案与 3D BOM / Markdown 报告。
- **内嵌器件库**：默认 38 款工业相机、24 款镜头、16 款光源、13 款 3D 传感器与 4 个 3D 模板，离线可用，可增删与导入。
- **主题**：深色 / 浅色主题切换并持久化。

---

## 使用方式

### C# 桌面版（Windows x64）

1. 从 [desktop-v1.0.0 Release](https://github.com/srdava/VisionSelection_AwA/releases/tag/desktop-v1.0.0) 下载 `VisionSelection-Desktop-1.0.0-win-x64.zip` 并解压。
2. 双击 `VisionSelection.exe` 启动（自包含单文件，首次启动会解压原生组件，稍等数秒；无需安装 .NET）。
3. 若显卡驱动受限，可在命令行追加 `--software` 强制软件渲染：`VisionSelection.exe --software`。
4. 数据持久化位置：`%APPDATA%\VisionSelectionAwA\workbench.json`；删除该文件即恢复默认示例项目与器件库。

### WebAssembly 浏览器版

> 想先看效果：直接打开 GitHub Pages 在线版 <https://srdava.github.io/VisionSelection_AwA/>（无需下载或部署）。

1. 从 [wasm-v1.0.0 Release](https://github.com/srdava/VisionSelection_AwA/releases/tag/wasm-v1.0.0) 下载 `VisionSelection-WebAssembly-1.0.0.zip` 并解压，得到站点根目录（`index.html`、`main.js`、`_framework/`、`_content/`、`fonts/`）。
2. 将解压目录部署到任意静态文件服务器（HTTPS 或 localhost）作为站点根目录；**不要以 `file://` 直接双击 `index.html`**，浏览器会拦截模块脚本与 WebAssembly 加载。
3. 本地快速预览：

   ```bash
   cd VisionSelection-WebAssembly-1.0.0
   python -m http.server 8137 --bind 127.0.0.1
   # 浏览器打开 http://127.0.0.1:8137/
   ```

4. 建议浏览器窗口宽度 ≥ 1280px（推荐 1600×960 以上）；追加 `?renderer=software` 可强制软件渲染（默认 WebGL2，不可用时自动回退）。
5. 数据持久化位置：浏览器 `localStorage["vision-selection-workbench-v1"]`（与原 Web 版键名一致）；清除站点数据即恢复默认状态。
6. 文件导入 / 导出走浏览器文件选择器与下载（优先 `showSaveFilePicker`，不支持时回退为下载）；不需要任何后端服务。

> 两个版本的默认初始项目、示例数据与统计口径完全一致。WebAssembly 版首次加载需下载运行时与约 8.3 MB 的中文字体（Noto Sans SC），之后由浏览器缓存。

---

## 从源码构建

环境要求：**.NET SDK 11**（已在 11.0.101 验证）。首次构建会从 NuGet 还原 `AwAUI.* 0.3.8` 与 `AwAUI.Arc.* 0.3.4`。WebAssembly 宿主基于 `Microsoft.NET.Sdk.WebAssembly`（`net11.0-browser`），使用 .NET 11 SDK 构建无需额外安装 `wasm-tools` 工作负载。

```bash
# 还原并构建整个解决方案（Core + 共享 UI + Desktop + Browser + 测试）
dotnet build VisionSelection.slnx -c Release

# 运行 C# 桌面版（开发）
dotnet run --project src/VisionSelection.Desktop

# 运行 WebAssembly 版（开发服务器，终端会输出 http://127.0.0.1:<port>/ 访问地址）
dotnet run --project src/VisionSelection.Browser

# 引擎一致性测试（53 项，逐字段比对原 TypeScript 引擎金标准）
dotnet run --project tests/VisionSelection.Core.Tests

# 导出与图形冒烟测试（xlsx/docx 结构、器件库模板导入导出闭环、SVG 无 NaN）
dotnet run --project tests/VisionSelection.App.Tests
```

发布构建：

```bash
# C# 桌面版：win-x64 自包含单文件
dotnet publish src/VisionSelection.Desktop/VisionSelection.Desktop.csproj -c Release \
  -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=none -p:Version=1.0.0 \
  -o artifacts/publish/desktop-win-x64
# 产物：artifacts/publish/desktop-win-x64/VisionSelection.exe

# 其他桌面平台可替换 RID，例如：
#   -r linux-x64 / -r osx-x64 / -r osx-arm64

# WebAssembly 版：静态站点
dotnet publish src/VisionSelection.Browser/VisionSelection.Browser.csproj -c Release \
  -p:Version=1.0.0 -o artifacts/publish/browser
# 站点根目录：artifacts/publish/browser/wwwroot（部署该目录即可）
```

> **WebAssembly 构建说明**：核心引擎使用反射式 `System.Text.Json` 读写模型与内嵌器件库，因此浏览器宿主显式设置 `JsonSerializerIsReflectionEnabledByDefault=true` 与 `PublishTrimmed=false`；如后续改为源生成 JSON，可再评估开启裁剪以减小首包体积。中文字体位于 `src/VisionSelection.Browser/wwwroot/fonts/NotoSansSC-Regular.otf`（SIL OFL 1.1，许可证同目录 `OFL.txt`）。

---

## 工程结构

```text
VisionSelection_AwA/
├── VisionSelection.slnx
├── CHANGELOG.md                       # 版本更新记录（1.0.0）
├── docs/
│   ├── ABOUT.md                       # 项目 About 说明（定位、架构、适用场景、版本）
│   ├── images/screenshot-main.png     # 主界面截图（桌面版 1920×1080）
│   ├── 重写对照说明.md                 # 原项目 → 新项目文件 / 视图 / 交互 / 样式对照
│   └── releases/                      # 两个 Release 的更新说明原文
│       ├── desktop-v1.0.0.md
│       └── wasm-v1.0.0.md
├── src/
│   ├── VisionSelection.Core/          # 纯 C# 计算引擎（零外部依赖，对应原 packages/core）
│   │   ├── Models.cs                  # 需求 / 器件 / 方案 / 几何 / 3D 模型（JSON 枚举与 TS 版一致）
│   │   ├── Presets.cs                 # 中文标签表、默认需求、6 个典型工况模板
│   │   ├── Catalog.cs + Data/*.json   # 内嵌器件库（38 相机 / 24 镜头 / 16 光源）、13 款 3D 传感器、4 个 3D 模板
│   │   ├── Optics.cs                  # FOV / 分辨率 / 焦距 / 景深 / 艾里斑 / 运动模糊 / 曲线数据
│   │   ├── Illumination.cs            # 相对照度与进光量预算
│   │   ├── ErrorBudget.cs             # 精密测量误差链 RSS + 标定板推荐
│   │   ├── Lighting.cs                # 打光推荐（材质 / 特征 / 约束）+ 手动自选与预警
│   │   ├── Matcher.cs                 # 候选评估、工程校核、BOM、三档方案生成与评分
│   │   ├── Reverse.cs                 # 已知硬件反推能力
│   │   ├── Infrastructure.cs          # 整线采集卡 / 24V 电源 / 工控机算力规划
│   │   ├── Geometry.cs                # 侧视光路与俯视 FOV 覆盖 2D 几何布局
│   │   ├── Report.cs                  # 项目汇总报告 / 工位 Markdown / BOM CSV
│   │   └── Vision3D.cs                # 3D 线激光与结构光核算（Beta）
│   ├── VisionSelection.App/           # 跨宿主共享 UI 库（AwAUI + AwA.Arc，纯 C# code-first）
│   │   ├── WorkbenchStore.cs          # 单一不可变状态 + 全部业务动作 + 可注入持久化（文件 / localStorage）
│   │   ├── WorkbenchPage*.cs          # 根页面与各视图构建器（Component.Build）
│   │   ├── Charts.cs                  # 程序化 SVG：2D 光路 / 俯视 FOV / WD-FOV / 光圈权衡
│   │   ├── UiKit.cs / Ctx.cs / GlobalUsings.cs
│   │   ├── Exporters.cs               # 零依赖 OOXML：多表 Excel BOM（.xlsx）、Word 方案书（.docx）、打印版 HTML
│   │   └── CatalogIO.cs               # 器件库 Excel 模板导出与解析导入
│   ├── VisionSelection.Desktop/       # C# 桌面宿主（AwAUI.Desktop.App）
│   │   ├── Program.cs                 # AwAppBuilder + UseArcTheme(ArcAccentPreset.Blue) + 最大化窗口
│   │   ├── app.manifest               # PerMonitorV2 DPI 声明
│   │   └── VisionSelection.Desktop.csproj
│   └── VisionSelection.Browser/       # WebAssembly 宿主（Microsoft.NET.Sdk.WebAssembly, net11.0-browser）
│       ├── Program.cs                 # BrowserAppBuilder + Noto Sans SC 回退字体 + localStorage 持久化注入
│       ├── BrowserLocalStoragePersistence.cs
│       ├── VisionSelection.Browser.csproj
│       └── wwwroot/                   # index.html / main.js / fonts（Noto Sans SC 与 OFL 许可证）
├── .github/
│   └── workflows/pages.yml            # CI：构建 WebAssembly 站点并部署到 GitHub Pages（main 更新触发）
├── tests/
│   ├── VisionSelection.Core.Tests/    # golden.json 逐字段一致性测试（53 项）
│   └── VisionSelection.App.Tests/     # 导出物 / SVG 冒烟测试
└── artifacts/                         # 发布产物输出目录（已 gitignore，不提交）
```

---

## 架构与实现说明

- **三工程分层**：`Core`（纯计算，无 UI 依赖）← `App`（平台中立界面库，引用 `AwAUI` 元包 + `AwAUI.Arc`）← `Desktop` / `Browser` 两个宿主工程。两个宿主只负责入口、平台服务和持久化注入，界面与业务完全共享。
- **状态管理**：`WorkbenchStore` 使用 `State<T>` + 不可变 `record` 保存整份工作台快照；状态变更后由 `UseEffect` 触发主题应用与持久化。桌面端写入 `%APPDATA%\VisionSelectionAwA\workbench.json`；浏览器端由宿主注入 `BrowserLocalStoragePersistence` 写入 `localStorage`。
- **持久化抽象**：`IWorkbenchPersistence`（`Load` / `Save`）默认实现为 `FileWorkbenchPersistence`，浏览器宿主在启动时替换为 localStorage 实现，核心页面代码无需任何平台分支。
- **导出**：`.xlsx` / `.docx` 为自实现 OOXML（`System.IO.Compression` + XML），无第三方依赖；保存通过 `Platform.Files.PickSaveFileAsync` 完成——桌面为系统保存对话框，浏览器为 `showSaveFilePicker` 或下载回退。
- **图形**：光路与曲线由程序化 SVG 经 `AwAUI.Svg` 渲染，文字标注用原生文本层叠加；像素仿真使用 `DrawingSurface` 自绘；浏览器端默认 WebGL2（AwAUI.Rhi.WebGL），不可用时回退软件渲染。

---

## 引擎一致性

`tests/VisionSelection.Core.Tests` 使用由原 TypeScript 引擎直接运行生成的 `Data/golden.json`，覆盖：默认需求、6 个场景模板、手动打光、锁定器件、强制远心、深度学习、3D 四个模板、硬件反推、2D 几何布局、整线报告、工位 Markdown、BOM CSV，**53/53 项通过**。`tests/VisionSelection.App.Tests` 校验导出包结构、器件库模板导入导出闭环与 SVG 输出，全部通过。

---

## 已知限制与说明

- 3D 选型模块仍为 **Beta**（沿用原版标题与提示口径）。
- WebAssembly 版为单线程解释执行、不启用裁剪；大图片像素仿真与频繁切换 3D 视图时性能低于桌面版，首屏加载体积也明显大于桌面版。
- WebAssembly 版按桌面工作台横向布局设计，视口过窄（< 1280px）时中栏会被压缩，建议桌面浏览器使用。
- 浏览器端剪贴板仅支持文本 / HTML / 图片（原版未使用自定义剪贴板格式，不影响功能）；系统文件保存受浏览器沙箱限制，可能需要用户手势或由浏览器确认下载。
- 桌面版导出 Word / Excel 为精简 OOXML（内容完整，可被 Office / WPS / LibreOffice 打开，不含复杂页眉页脚与样式主题）。
- 原微信小程序端不再单独产出，其能力（极速选型、器件库、已存方案、光路简图、长图分享）已合并为桌面与浏览器版的模板、器件库、项目管理、2D 光路与打印版 / Markdown 导出。

---

## 第三方组件与许可

- [AwAUI](https://awaui.com/) `0.3.8`（`AwAUI` / `AwAUI.Desktop.App` / `AwAUI.Browser.App` / `AwAUI.Svg` / `AwAUI.Imaging`）与 `AwAUI.Arc` `0.3.4`（Arc 设计系统）：遵循其各自 NuGet 包所附许可。
- **Noto Sans SC Regular**（`src/VisionSelection.Browser/wwwroot/fonts/NotoSansSC-Regular.otf`）：Google / Adobe，SIL Open Font License 1.1，许可证全文见同目录 `OFL.txt`。
- 本项目自身源码未附许可文件；如无特别声明，默认保留所有权利。如需开源许可，请在仓库补充 `LICENSE` 后再发布。

---

## 相关文档

- [`docs/ABOUT.md`](docs/ABOUT.md) — 项目 About：定位、目标用户、核心能力、技术架构、版本与发布说明
- **在线版**：<https://srdava.github.io/VisionSelection_AwA/> — GitHub Pages 托管的 WebAssembly 版（CI 自动部署）
- [`CHANGELOG.md`](CHANGELOG.md) — 版本更新记录
- [`docs/releases/desktop-v1.0.0.md`](docs/releases/desktop-v1.0.0.md) / [`docs/releases/wasm-v1.0.0.md`](docs/releases/wasm-v1.0.0.md) — 两个 Release 的更新说明
- [`docs/重写对照说明.md`](docs/重写对照说明.md) — 原 React / 小程序项目与本项目的逐项对照

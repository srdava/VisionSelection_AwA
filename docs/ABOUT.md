# 关于 VisionSelection

> **VisionSelection · 机器视觉方案选型台** —— 面向工业机器视觉项目售前与方案设计的离线选型工具：
> 输入检测需求，自动完成光学、打光、相机 / 镜头 / 光源匹配、工程校核与整线 BOM 输出。

当前版本：**1.0.0**（2026-12-23）
源码仓库：<https://github.com/srdava/VisionSelection_AwA>
发行页面：<https://github.com/srdava/VisionSelection_AwA/releases>

---

## 1. 项目定位

VisionSelection 解决的是机器视觉方案设计阶段最耗时的一件事：**把「要检什么、精度多少、工位怎么装、节拍多快」翻译成一套可落地、可校核、可报价的硬件方案**。它不替代打样与实验，而是把光学几何、传感器匹配、打光策略、误差预算、接口带宽与成本估算这些重复计算收敛到一个工具里，缩短方案评估周期，并让不同工程师的核算口径保持一致。

### 目标用户

- 机器视觉 / 自动化集成商的 **FAE、售前与方案工程师**
- 制造企业设备部 / 品质部的 **视觉系统工程师**
- 需要快速评估相机、镜头、光源组合与成本区间的 **采购与项目负责人**

### 典型使用场景

- 客户只给出检测对象、缺陷尺寸、精度目标与安装空间，需要快速给出 2～3 档方案与报价区间；
- 已有相机 / 镜头，需要反推在当前工作距离、曝光与线速下能覆盖多大的视场、能检多小的缺陷；
- 需要向客户提交包含光路示意、误差链、BOM 与校核结论的方案书或打印版报告；
- 多工位整线项目，需要管理多个工位需求并对整线采集卡、电源、工控机算力与 BOM 做汇总。

### 不适用场景

- 不作为最终光学设计或镜头选型的替代验证：结果受实际光源、工件表面、环境与机械精度影响，打样验证仍不可省略（工具内已提供打样 Checklist 与风险提示）；
- 不提供相机 SDK 控制、图像采集或在线检测运行时功能；
- 3D 选型模块目前为 **Beta**，用于方案阶段的量级估算与路线对比。

---

## 2. 核心能力概览

| 模块 | 能力 |
|---|---|
| 需求与约束 | 5 类应用 × 面阵静止 / 面阵飞拍 / 线阵扫描；视野、精度、安装空间、节拍与运动、工件材质、目标特征、现场约束；支持智能推荐与手动自选打光（7 类光源形态、波长色、辅光、偏振 / 滤光 / 频闪） |
| 光学核算 | 实际像元精度、视场 / 工作距离、景深、艾里斑、奈奎斯特极限、运动模糊、曝光与接口带宽占用、进光指数 |
| 方案匹配 | 内嵌 38 款工业相机 / 24 款镜头 / 16 款光源；候选评估、工程校核、自动生成经济 / 均衡 / 高精度三档方案与评分、BOM 报价、核心硬件锁定 |
| 工程校核 | 误差链 RSS 与标定板推荐、相对照度 6 因子拆解、约束排除与防呆预警、工位校核清单 |
| 可视化 | 2D 侧视光路剖面、俯视 FOV 覆盖与多相机拼接、WD–FOV 与光圈权衡曲线、像素级采样仿真（4 类靶标 + 上传实拍图） |
| 反推与探索 | 硬件反推能力计算器；公式边界账本（表达式 / 代入 / 结果 / 换算依据 / 适用边界） |
| 项目与导出 | 多工位项目管理、整线采集卡 / 24V 电源 / 工控机规划、整线 BOM 汇总；导出 Excel 多表 BOM、Word 方案书、打印版 HTML 报告、工位 Markdown、CSV；器件库 Excel 模板导入导出 |
| 3D 选型（Beta） | 3D 线激光轮廓仪与 3D 结构光面阵双路线，4 个场景模板，测量空间 / 三角遮挡盲区示意，三档方案与 3D BOM / Markdown 报告 |
| 其他 | 深色 / 浅色主题，本地持久化，离线运行，无后端、无账号、无遥测 |

---

## 3. 技术架构

VisionSelection 是「一次编写、双端交付」的纯 C# 工程，基于 **AwAUI 0.3.8**（自绘跨平台 UI 引擎）与 **AwA.Arc 0.3.4**（设计系统）构建：

```text
VisionSelection.Core     纯 C# 计算引擎（零外部依赖，内嵌器件库与 3D 数据）
        ▲
VisionSelection.App      跨宿主共享 UI 库（AwAUI + AwA.Arc，纯 C# Component.Build）
        ▲                         ▲
VisionSelection.Desktop   C# 桌面宿主（AwAUI.Desktop.App，Win/macOS/Linux）
VisionSelection.Browser   WebAssembly 宿主（AwAUI.Browser.App，WebGL2 / 软件回退）
```

- **计算引擎**：由原 TypeScript `packages/core` 逐函数移植，算法、阈值、中文文案、公式依据与舍入规则保持一致；通过 53 项金标准测试逐字段比对原引擎输出。
- **界面层**：纯 C# code-first 组件（`Component.Build()` + `State<T>` + 不可变 `record`），不依赖 XAML / HTML / DOM；控件与语义 token 均来自 AwA.Arc，深色 / 浅色主题切换统一驱动内联样式与 SVG 配色。
- **双宿主**：桌面宿主与浏览器宿主只包含入口、平台服务与持久化注入，共享同一套页面、图表与导出器；浏览器端通过 `BrowserAppBuilder` 挂到 `<canvas>`，随包提供 Noto Sans SC 中文字体回退。
- **持久化**：`IWorkbenchPersistence` 抽象；桌面写入 `%APPDATA%\VisionSelectionAwA\workbench.json`，浏览器写入 `localStorage["vision-selection-workbench-v1"]`（与原 Web 版键名与 JSON 结构兼容）。
- **导出**：自实现 OOXML（`.xlsx` / `.docx`，`System.IO.Compression` + XML），无第三方库；保存统一经 `Platform.Files`，桌面为系统对话框，浏览器为文件选择器 / 下载。
- **图形**：光路与曲线为程序化 SVG（`AwAUI.Svg` 渲染 + 原生文本层），像素仿真为 `DrawingSurface` 自绘；浏览器端使用 AwAUI WebGL2 渲染器并支持软件回退。

详细工程结构、构建命令与调试参数见根目录 [`README.md`](../README.md)。

---

## 4. 版本与发布

| 版本 | Release 标签 | 产物 | 说明 |
|---|---|---|---|
| **C# 桌面版 1.0.0** | `desktop-v1.0.0` | `VisionSelection-Desktop-1.0.0-win-x64.zip` | Windows 10/11 x64 自包含单文件，解压后运行 `VisionSelection.exe`，无需安装 .NET |
| **WebAssembly 版 1.0.0** | `wasm-v1.0.0` | `VisionSelection-WebAssembly-1.0.0.zip` | 解压后为静态站点（`wwwroot` 内容），部署到任意 HTTP(S) 静态服务器即可访问；中文字体已内置 |

两个版本功能一致，均不依赖网络服务。发行包校验和见各 Release 的 `SHA256SUMS.txt` 与根目录 README。完整变更记录见 [`CHANGELOG.md`](../CHANGELOG.md)。

### 版本命名

- 主版本号（如 `1.0.0`）对应功能集合与器件库版本的迭代；两个发行版共享同一版本号，但使用独立标签（`desktop-vX.Y.Z` / `wasm-vX.Y.Z`）与独立产物，便于分别下载与追踪。
- 器件库版本号（`CatalogVersion = 2`）记录在工作台持久化快照中；若升级后器件库结构不兼容，会回退到内嵌默认器件库。

---

## 5. 数据与隐私

- 所有计算、器件库、项目与导出均在本机完成；应用**不发起任何网络请求**，不包含登录、云同步、统计或遥测。
- 桌面版数据仅保存在 `%APPDATA%\VisionSelectionAwA\workbench.json`，导出的报告 / 表格由用户选择保存位置。
- WebAssembly 版数据仅保存在当前站点的浏览器 `localStorage` 中；清除站点数据会重置工作台（请先导出需要保留的方案）。
- 器件库中相机 / 镜头 / 光源参数为内嵌示例数据，仅用于方案阶段的量级估算与对比，采购前请以厂商最新规格书为准。

---

## 6. 质量与验证

- **引擎一致性**：`tests/VisionSelection.Core.Tests` — 默认需求、6 个场景模板、手动打光、锁定器件、强制远心、深度学习、3D 四个模板、硬件反推、2D 几何布局、整线报告、工位 Markdown、BOM CSV，共 **53/53 项通过**。
- **导出与图形冒烟测试**：`tests/VisionSelection.App.Tests` — xlsx / docx 压缩包与 XML 结构校验、器件库模板导入导出闭环、SVG 无 NaN，全部通过。
- **实机验证**：桌面发布版（win-x64 单文件）与浏览器发布版（Chrome，经静态服务器加载）均已实际启动并核对工作台、2D 光路、WASM 中文字体渲染与 `localStorage` 持久化。

---

## 7. 第三方组件与致谢

- **AwAUI**（<https://awaui.com/>）— 纯 C# 跨平台自绘 UI 引擎，提供控件、布局、CSS、图形、SVG、图像解码与桌面 / 浏览器宿主。
- **AwA.Arc** — AwAUI 的 Arc 设计系统组件与 token。
- **Noto Sans SC**（Google / Adobe）— WebAssembly 版中文字体，遵循 SIL Open Font License 1.1（许可证见 `src/VisionSelection.Browser/wwwroot/fonts/OFL.txt`）。
- 原始 VisionSelection 项目（React Web 工作台 + 微信小程序 + TypeScript 引擎）的计算模型、文案与交互设计为本重写版的直接依据。

本项目源码目前未附开源许可证文件；如需再分发或商用，请先确认仓库是否补充 `LICENSE`。

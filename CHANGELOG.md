# 更新日志

本项目遵循「发布日期 + 语义化版本号」记录主要变更；同一版本号分别提供 C# 桌面版与 WebAssembly 版两个独立发行包。

## [1.0.0] - 2026-12-23

首个公开发布版本，基于 **AwAUI 0.3.8 + AwA.Arc 0.3.4** 从零重写，同时交付 **C# 桌面版** 与 **WebAssembly 浏览器版**。

### 新增功能

- **需求 Inspector**：应用与采集模式、视野与精度目标（mm/µm 单位切换、最小特征 / 直接指像素）、安装空间与光学约束、节拍与运动参数、材质与目标特征、打光方案（智能推荐 / 手动自选 7 类光源与现场约束）、AI 深度学习开关。
- **5 格 KPI 与实时核算**：像元精度、视场 / 工作距离、景深与艾里斑、曝光与接口带宽占用、综合校核与报价估算。
- **7 个中心工作区**：2D 光路（侧视 / 俯视 / 并排）、规格对比 PK 矩阵（含自选对比与快捷加品牌）、进光 / 误差链（6 因子拆解、RSS 误差链、标定板推荐）、硬件反推、像素仿真（4 类靶标 + 上传实拍图 + 像素网格）、WD / 光圈曲线与对照表、公式边界账本与校核清单。
- **方案与 BOM 右栏**：经济 / 均衡 / 高精度三档方案、核心硬件锁定、打光策略与预警、打样 Checklist、工位 BOM 与工程备注。
- **弹窗**：器件库管理（相机 / 镜头 / 光源增删改查、Excel 模板导入导出、重置默认）；多工位项目管理（项目与工位 CRUD、整线采集卡 / 24V 电源 / 工控机规划、整线 BOM 汇总）；一键导出（Excel 多表 BOM、Word 方案书、打印版 HTML 报告、工位 Markdown、整线 BOM CSV）。
- **3D 选型工作台（Beta）**：线激光轮廓仪 / 结构光面阵双路线、4 个 3D 场景模板、测量空间与遮挡示意、三档 3D 方案、3D BOM 与 Markdown 导出。
- **内嵌器件库**：默认 38 款工业相机、24 款镜头、16 款光源、13 款 3D 传感器与 4 个 3D 模板，离线可用。
- 深色 / 浅色主题切换与持久化。

### 工程与架构

- 拆分为 `VisionSelection.Core`（纯 C# 计算引擎）、`VisionSelection.App`（跨宿主共享 UI 库）、`VisionSelection.Desktop`（`AwAUI.Desktop.App` 宿主）、`VisionSelection.Browser`（`AwAUI.Browser.App` WebAssembly 宿主）四个工程。
- 新增 `IWorkbenchPersistence` 持久化抽象：桌面端使用 `%APPDATA%\VisionSelectionAwA\workbench.json`；WebAssembly 端注入 `localStorage` 实现，键名 `vision-selection-workbench-v1` 与原 Web 版兼容。
- WebAssembly 宿主内置 Noto Sans SC 中文字体回退（SIL OFL 1.1），并配置反射式 JSON 序列化与关闭裁剪以确保器件库 / 状态读写一致。
- WebAssembly 首次实机验证通过：Chrome 中完整渲染工作台与 2D 光路、中文显示正常、`localStorage` 持久化生效。
- 桌面版新增 win-x64 自包含单文件发布配置（`PublishSingleFile` + `IncludeNativeLibrariesForSelfExtract`）。

### 发布与展示

- 启用 GitHub Pages 并新增 `.github/workflows/pages.yml`：`main` 分支更新时自动执行 `dotnet publish -c Release` 并部署 WebAssembly 站点。
- 在线体验地址：<https://srdava.github.io/VisionSelection_AwA/>（Chrome 实测完整渲染与 `localStorage` 持久化正常）。

### 测试

- `tests/VisionSelection.Core.Tests`：53/53 项金标准一致性测试通过。
- `tests/VisionSelection.App.Tests`：xlsx / docx 结构、器件库模板导入导出闭环、SVG 无 NaN 等冒烟测试全部通过。

### 发布产物

| 版本 | Release 标签 | 文件 | SHA-256 |
|---|---|---|---|
| C# 桌面版 1.0.0 | `desktop-v1.0.0` | `VisionSelection-Desktop-1.0.0-win-x64.zip` | `7dd4809f0af84a2cd2646b774ff2768447cfbaed466c39109e09b56fbf083dc8` |
| WebAssembly 版 1.0.0 | `wasm-v1.0.0` | `VisionSelection-WebAssembly-1.0.0.zip` | `a3c2aa4543fbb3497b0539bb40365451b6b2453e50c151c9ae4dc97c3406c5b3` |

### 已知限制

- 3D 选型模块为 Beta。
- WebAssembly 版不启用裁剪、单线程解释执行，首屏与大数据量操作性能低于桌面版；按桌面横向布局设计，建议视口宽度 ≥ 1280px。
- 桌面版导出 Word / Excel 为精简 OOXML，不含复杂页眉页脚与样式主题。
- 原微信小程序端不再单独产出，其能力已并入桌面与浏览器版工作台。

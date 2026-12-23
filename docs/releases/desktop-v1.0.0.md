# VisionSelection 桌面版（C#）v1.0.0

**发布日期：** 2026-12-23 · **标签：** `desktop-v1.0.0` · **适用平台：** Windows 10/11 x64

VisionSelection 机器视觉方案选型台的首个公开桌面版，基于 **AwAUI 0.3.8（`AwAUI.Desktop.App`）+ AwA.Arc 0.3.4** 构建：从检测需求出发完成光学 / 打光 / 相机 / 镜头 / 光源选型、工程校核与整线 BOM 导出，全部离线运行。

## 下载

| 文件 | 大小 | SHA-256 |
|---|---|---|
| `VisionSelection-Desktop-1.0.0-win-x64.zip` | 约 37.2 MB | `7dd4809f0af84a2cd2646b774ff2768447cfbaed466c39109e09b56fbf083dc8` |

校验文件 `SHA256SUMS.txt` 随本 Release 一并提供。

## 安装与运行

1. 下载并解压 `VisionSelection-Desktop-1.0.0-win-x64.zip`（内含 `VisionSelection.exe` 与 `README.txt`）。
2. 双击 `VisionSelection.exe` 启动。自包含单文件发布，**无需安装 .NET 运行时**；首次启动会自解压原生组件，稍等数秒。
3. 如遇 GPU 驱动受限，可执行 `VisionSelection.exe --software` 回退软件渲染。
4. 本地数据位置：`%APPDATA%\VisionSelectionAwA\workbench.json`（删除即恢复默认示例项目与器件库）。

## 本版亮点

- **完整的需求驱动选型流程**：应用场景与采集模式、视野与精度目标、安装空间、节拍与运动、材质与目标特征、打光方案与现场约束；5 格 KPI 实时反映精度、视场 / 工作距离、景深与艾里斑、曝光与带宽、综合校核与报价估算。
- **7 个中心工作区**：2D 光路（侧视 / 俯视 / 并排）、规格对比 PK 矩阵、进光 / 误差链、硬件反推、像素仿真、WD / 光圈曲线、公式边界账本与校核清单。
- **三档方案与 BOM**：经济 / 均衡 / 高精度方案、核心硬件锁定、打光策略预警、打样 Checklist、工位 BOM 与备注。
- **器件库与项目管理**：内嵌 38 款工业相机 / 24 款镜头 / 16 款光源 / 13 款 3D 传感器 / 4 个 3D 模板；支持增删改查、Excel 模板导入导出、多工位项目与整线采集卡 / 24V 电源 / 工控机规划。
- **一键导出**：Excel 多表 BOM（.xlsx）、Word 方案书（.docx）、打印版 HTML 报告、当前工位 Markdown、整线 BOM CSV。
- **3D 选型工作台（Beta）**：3D 线激光轮廓仪与 3D 结构光面阵双路线、场景模板、测量空间与遮挡示意、三档 3D 方案、3D BOM 与 Markdown 导出。
- 深色 / 浅色主题切换并持久化。

## 验证情况

- 引擎一致性：`VisionSelection.Core.Tests` **53/53 项通过**（与原 TypeScript 引擎输出逐字段比对）。
- 导出与图形冒烟测试：`VisionSelection.App.Tests` 全部通过（xlsx / docx 结构、器件库模板导入导出闭环、SVG 无 NaN）。
- 发布版实机启动验证通过：三栏工作台、KPI、2D 光路与交互均正常渲染。

## 已知限制

- 3D 选型模块为 Beta，仅用于方案阶段估算。
- 导出 Word / Excel 为精简 OOXML，内容完整但不含复杂页眉页脚与样式主题。
- 当前仅提供 `win-x64` 官方构建；macOS / Linux 可按 README「从源码构建」使用对应 RID 自行发布。
- 器件库参数为内嵌示例数据，采购前请以厂商最新规格书为准。

## 相关链接

- 源码与文档：<https://github.com/srdava/VisionSelection_AwA>
- 使用与构建说明：[README.md](https://github.com/srdava/VisionSelection_AwA/blob/main/README.md)
- 项目 About：[docs/ABOUT.md](https://github.com/srdava/VisionSelection_AwA/blob/main/docs/ABOUT.md)
- 同版本 WebAssembly 发行：<https://github.com/srdava/VisionSelection_AwA/releases/tag/wasm-v1.0.0>

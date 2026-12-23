namespace VisionSelection.Core;

public static class Presets
{
    /// <summary>相机接口显示名称（枚举成员名与 TS 协议字符串不完全一致，如 TenGigE → 10GigE）。</summary>
    public static string InterfaceLabel(CameraInterface iface) => iface switch
    {
        CameraInterface.GigE => "GigE",
        CameraInterface.FiveGigE => "5GigE",
        CameraInterface.TenGigE => "10GigE",
        CameraInterface.USB3 => "USB3",
        CameraInterface.CoaXPress => "CoaXPress",
        CameraInterface.CameraLink => "CameraLink",
        _ => iface.ToString(),
    };

    public static readonly IReadOnlyDictionary<ApplicationType, string> ApplicationLabels = new Dictionary<ApplicationType, string>
    {
        [ApplicationType.Measurement] = "精密尺寸测量",
        [ApplicationType.Defect] = "外观缺陷检测 (AOI)",
        [ApplicationType.Alignment] = "定位与机械手引导",
        [ApplicationType.Barcode] = "一维/二维码读码",
        [ApplicationType.Ocr] = "字符识别 (OCR)",
    };

    public static readonly IReadOnlyDictionary<ApplicationType, double> ApplicationDefaultPixelsPerFeature = new Dictionary<ApplicationType, double>
    {
        [ApplicationType.Measurement] = 4,
        [ApplicationType.Defect] = 3,
        [ApplicationType.Alignment] = 3,
        [ApplicationType.Barcode] = 3.5,
        [ApplicationType.Ocr] = 4,
    };

    public static readonly IReadOnlyDictionary<AcquisitionMode, string> AcquisitionLabels = new Dictionary<AcquisitionMode, string>
    {
        [AcquisitionMode.AreaStatic] = "面阵静止拍照",
        [AcquisitionMode.AreaFlying] = "面阵运动飞拍",
        [AcquisitionMode.LineScan] = "线阵连续扫描",
    };

    public static readonly IReadOnlyDictionary<SurfaceMaterial, string> MaterialLabels = new Dictionary<SurfaceMaterial, string>
    {
        [SurfaceMaterial.Matte] = "漫反射表面（塑料/哑光/纸箱）",
        [SurfaceMaterial.MetalReflective] = "金属高反光（铝壳/不锈钢/焊点）",
        [SurfaceMaterial.Mirror] = "镜面/硅片/抛光玻璃",
        [SurfaceMaterial.Transparent] = "透明件（玻璃/PET膜/药瓶）",
        [SurfaceMaterial.Curved] = "曲面/圆柱体/多角度反光",
        [SurfaceMaterial.ColorPrint] = "彩色印刷/标签/PCB丝印",
    };

    public static readonly IReadOnlyDictionary<FeatureType, string> FeatureLabels = new Dictionary<FeatureType, string>
    {
        [FeatureType.Contour] = "外轮廓 / 孔径 / 边缘尺寸",
        [FeatureType.SurfaceScratch] = "表面划痕 / 压伤 / 凹凸异物",
        [FeatureType.ColorDiff] = "色差 / 污渍 / 字符颜色对比",
        [FeatureType.TexturePattern] = "纹理 / 焊盘 / 表面图案定位",
        [FeatureType.CodeText] = "条码 / 二维码 / 喷码字符",
        [FeatureType.HeightBump] = "轻微凸起 / 浮高 / 折痕",
    };

    public static readonly IReadOnlyDictionary<LightType, string> LightTypeLabels = new Dictionary<LightType, string>
    {
        [LightType.RingHigh] = "高角度环形光",
        [LightType.RingLow] = "低角度暗场环形光",
        [LightType.Bar] = "组合条形光",
        [LightType.Backlight] = "平行/远心背光源",
        [LightType.Coaxial] = "同轴光源",
        [LightType.Dome] = "穹顶无影光",
        [LightType.LineBright] = "高亮度线扫条形光",
    };

    public static readonly IReadOnlyDictionary<LightColor, string> LightColorLabels = new Dictionary<LightColor, string>
    {
        [LightColor.White] = "白光 (W · 550nm)",
        [LightColor.Red] = "红光 (R · 630nm)",
        [LightColor.Blue] = "蓝光 (B · 465nm)",
        [LightColor.Green] = "绿光 (G · 525nm)",
        [LightColor.Ir] = "近红外 (IR · 850nm)",
        [LightColor.Uv] = "紫外 (UV · 365nm)",
    };

    public static readonly IReadOnlyDictionary<TargetHue, string> TargetHueLabels = new Dictionary<TargetHue, string>
    {
        [TargetHue.Neutral] = "无特定彩色倾向（黑白/金属/中性灰）",
        [TargetHue.Red] = "偏红/橙色特征或背景（如铜箔/红字/橙标）",
        [TargetHue.Green] = "偏绿色特征或背景（如PCB绿油/绿色焊盘）",
        [TargetHue.Blue] = "偏蓝色特征或背景（如蓝膜/蓝色丝印）",
        [TargetHue.Yellow] = "偏黄/金色特征或背景（如金手指/黄铜）",
    };

    public static readonly IReadOnlyDictionary<Technology3D, string> Technology3DLabels = new Dictionary<Technology3D, string>
    {
        [Technology3D.LaserProfiler] = "3D 线激光轮廓仪（连续高速扫描）",
        [Technology3D.StructuredLight] = "3D 结构光面阵相机（静态节拍拍照）",
    };

    public static readonly IReadOnlyDictionary<Application3D, string> Application3DLabels = new Dictionary<Application3D, string>
    {
        [Application3D.WeldSeam] = "锂电焊缝 / 爆点 / 焊道高度检测",
        [Application3D.PinCoplanarity] = "连接器 Pin 针共面度 / 针高精测",
        [Application3D.FlatnessGlue] = "中框平面度 / 涂胶路径 3D 检测",
        [Application3D.HeightStep] = "精密段差 / 浮高 / 平面起伏测量",
        [Application3D.BinPicking] = "机械手 3D 无序抓取 / 拆码垛引导",
    };

    public static readonly IReadOnlyDictionary<Surface3D, string> Surface3DLabels = new Dictionary<Surface3D, string>
    {
        [Surface3D.MetalReflective] = "金属高反光 / 焊点 / 铝壳（优先 405nm 蓝光）",
        [Surface3D.Matte] = "漫反射塑料 / 纸箱 / 陶瓷 / 铸件",
        [Surface3D.DarkRubber] = "深黑吸光橡胶 / 碳纤维 / 黑色涂胶",
        [Surface3D.TransparentMirror] = "强透明玻璃 / 镜面硅片（三角法边界预警）",
    };

    public static readonly Requirement DefaultRequirement = new()
    {
        Application = ApplicationType.Defect,
        AcquisitionMode = AcquisitionMode.AreaStatic,
        WorkpieceLengthMm = 80,
        WorkpieceWidthMm = 60,
        WorkpieceHeightDiffMm = 2.0,
        FovMarginRatio = 1.15,
        PrecisionMode = PrecisionMode.Feature,
        MinFeatureMm = 0.1,
        PixelsPerFeature = 3,
        TargetPixelResolutionMm = 0.03,
        WorkingDistanceMm = 250,
        MinWorkingDistanceMm = 120,
        MaxWorkingDistanceMm = 500,
        MaxInstallHeightMm = 550,
        LineSpeedMmPerSec = 0,
        CycleTimeSec = 0.8,
        MaxMotionBlurPx = 0.5,
        FNumber = 5.6,
        WavelengthNm = 630,
        Material = SurfaceMaterial.MetalReflective,
        FeatureType = FeatureType.SurfaceScratch,
        NeedColorInfo = false,
        RequireTelecentric = false,
        BitDepth = 8,
        LightingConstraints = new LightingConstraints
        {
            BottomBlocked = false,
            TopSpaceTight = false,
            StrongAmbientLight = false,
            MultiFeatureDualLight = false,
            TargetHue = TargetHue.Neutral,
        },
        UseDeepLearning = false,
        MeasurementToleranceMm = 0.05,
        FixtureJitterMm = 0.005,
    };

    public static readonly IReadOnlyList<ScenarioPreset> ScenarioPresets =
    [
        new ScenarioPreset
        {
            Id = "metal-scratch-aoi",
            Name = "新能源铝壳表面划痕检测",
            Industry = "锂电 / 3C金属",
            Badge = "缺陷 AOI",
            Description = "80×60mm 铝壳顶面检测 ≥0.1mm 细微划痕与凹坑，抑制金属反光干扰。",
            Requirement = DefaultRequirement with
            {
                Application = ApplicationType.Defect,
                AcquisitionMode = AcquisitionMode.AreaStatic,
                WorkpieceLengthMm = 80,
                WorkpieceWidthMm = 60,
                WorkpieceHeightDiffMm = 1.5,
                FovMarginRatio = 1.15,
                PrecisionMode = PrecisionMode.Feature,
                MinFeatureMm = 0.1,
                PixelsPerFeature = 3,
                TargetPixelResolutionMm = 0.033,
                WorkingDistanceMm = 240,
                MinWorkingDistanceMm = 120,
                MaxWorkingDistanceMm = 450,
                MaxInstallHeightMm = 520,
                LineSpeedMmPerSec = 0,
                CycleTimeSec = 0.6,
                MaxMotionBlurPx = 0.5,
                FNumber = 5.6,
                WavelengthNm = 465,
                Material = SurfaceMaterial.MetalReflective,
                FeatureType = FeatureType.SurfaceScratch,
                NeedColorInfo = false,
                RequireTelecentric = false,
                BitDepth = 8,
            },
        },
        new ScenarioPreset
        {
            Id = "precision-pin-measurement",
            Name = "连接器端子精密尺寸测量",
            Industry = "精密五金 / 汽车电子",
            Badge = "远心测量",
            Description = "28×20mm 连接器轮廓与 Pin 距精测，公差 ±0.02mm，要求消除透视误差。",
            Requirement = DefaultRequirement with
            {
                Application = ApplicationType.Measurement,
                AcquisitionMode = AcquisitionMode.AreaStatic,
                WorkpieceLengthMm = 28,
                WorkpieceWidthMm = 20,
                WorkpieceHeightDiffMm = 1.2,
                FovMarginRatio = 1.12,
                PrecisionMode = PrecisionMode.Feature,
                MinFeatureMm = 0.04,
                PixelsPerFeature = 4,
                TargetPixelResolutionMm = 0.01,
                WorkingDistanceMm = 110,
                MinWorkingDistanceMm = 65,
                MaxWorkingDistanceMm = 260,
                MaxInstallHeightMm = 480,
                LineSpeedMmPerSec = 0,
                CycleTimeSec = 0.5,
                MaxMotionBlurPx = 0.3,
                FNumber = 8,
                WavelengthNm = 525,
                Material = SurfaceMaterial.MetalReflective,
                FeatureType = FeatureType.Contour,
                NeedColorInfo = false,
                RequireTelecentric = true,
                BitDepth = 8,
            },
        },
        new ScenarioPreset
        {
            Id = "highspeed-barcode-flying",
            Name = "物流/医药高速飞拍读码",
            Industry = "物流分拣 / 医药包装",
            Badge = "高速飞拍",
            Description = "传送带速度 800mm/s 下动态读取 180×120mm 视野内 0.35mm 最小模块二维码。",
            Requirement = DefaultRequirement with
            {
                Application = ApplicationType.Barcode,
                AcquisitionMode = AcquisitionMode.AreaFlying,
                WorkpieceLengthMm = 180,
                WorkpieceWidthMm = 120,
                WorkpieceHeightDiffMm = 15,
                FovMarginRatio = 1.18,
                PrecisionMode = PrecisionMode.Feature,
                MinFeatureMm = 0.35,
                PixelsPerFeature = 3.5,
                TargetPixelResolutionMm = 0.1,
                WorkingDistanceMm = 420,
                MinWorkingDistanceMm = 250,
                MaxWorkingDistanceMm = 700,
                MaxInstallHeightMm = 780,
                LineSpeedMmPerSec = 800,
                CycleTimeSec = 0.25,
                MaxMotionBlurPx = 0.5,
                FNumber = 5.6,
                WavelengthNm = 630,
                Material = SurfaceMaterial.Matte,
                FeatureType = FeatureType.CodeText,
                NeedColorInfo = false,
                RequireTelecentric = false,
                BitDepth = 8,
            },
        },
        new ScenarioPreset
        {
            Id = "robot-pick-alignment",
            Name = "机械手抓取引导定位",
            Industry = "3C装配 / 自动化集成",
            Badge = "引导定位",
            Description = "240×180mm 料盘上引导抓取，重复定位精度要求 0.15mm，工作距离充裕。",
            Requirement = DefaultRequirement with
            {
                Application = ApplicationType.Alignment,
                AcquisitionMode = AcquisitionMode.AreaStatic,
                WorkpieceLengthMm = 240,
                WorkpieceWidthMm = 180,
                WorkpieceHeightDiffMm = 8,
                FovMarginRatio = 1.15,
                PrecisionMode = PrecisionMode.Feature,
                MinFeatureMm = 0.3,
                PixelsPerFeature = 3,
                TargetPixelResolutionMm = 0.1,
                WorkingDistanceMm = 500,
                MinWorkingDistanceMm = 300,
                MaxWorkingDistanceMm = 850,
                MaxInstallHeightMm = 950,
                LineSpeedMmPerSec = 0,
                CycleTimeSec = 1.2,
                MaxMotionBlurPx = 0.5,
                FNumber = 5.6,
                WavelengthNm = 630,
                Material = SurfaceMaterial.Matte,
                FeatureType = FeatureType.TexturePattern,
                NeedColorInfo = false,
                RequireTelecentric = false,
                BitDepth = 8,
            },
        },
        new ScenarioPreset
        {
            Id = "glass-cover-defect",
            Name = "手机玻璃盖板微划痕/异物检测",
            Industry = "消费电子 / 光学玻璃",
            Badge = "透明镜面",
            Description = "140×70mm 透明玻璃盖板检测 0.08mm 细微划痕与崩边，需高像素与同轴/暗场光。",
            Requirement = DefaultRequirement with
            {
                Application = ApplicationType.Defect,
                AcquisitionMode = AcquisitionMode.AreaStatic,
                WorkpieceLengthMm = 140,
                WorkpieceWidthMm = 70,
                WorkpieceHeightDiffMm = 0.8,
                FovMarginRatio = 1.12,
                PrecisionMode = PrecisionMode.Feature,
                MinFeatureMm = 0.08,
                PixelsPerFeature = 3,
                TargetPixelResolutionMm = 0.026,
                WorkingDistanceMm = 280,
                MinWorkingDistanceMm = 160,
                MaxWorkingDistanceMm = 500,
                MaxInstallHeightMm = 600,
                LineSpeedMmPerSec = 0,
                CycleTimeSec = 1.0,
                MaxMotionBlurPx = 0.5,
                FNumber = 5.6,
                WavelengthNm = 465,
                Material = SurfaceMaterial.Transparent,
                FeatureType = FeatureType.SurfaceScratch,
                NeedColorInfo = false,
                RequireTelecentric = false,
                BitDepth = 8,
            },
        },
        new ScenarioPreset
        {
            Id = "linescan-film-print",
            Name = "卷材/薄膜高速线阵瑕疵检测",
            Industry = "锂电极片 / 印刷薄膜",
            Badge = "线阵高速",
            Description = "320mm 幅宽卷材以 1200mm/s 连续运行，检测 ≥0.15mm 漏涂/黑点缺陷。",
            Requirement = DefaultRequirement with
            {
                Application = ApplicationType.Defect,
                AcquisitionMode = AcquisitionMode.LineScan,
                WorkpieceLengthMm = 320,
                WorkpieceWidthMm = 320,
                WorkpieceHeightDiffMm = 2.0,
                FovMarginRatio = 1.08,
                PrecisionMode = PrecisionMode.Feature,
                MinFeatureMm = 0.15,
                PixelsPerFeature = 3,
                TargetPixelResolutionMm = 0.05,
                WorkingDistanceMm = 320,
                MinWorkingDistanceMm = 180,
                MaxWorkingDistanceMm = 600,
                MaxInstallHeightMm = 700,
                LineSpeedMmPerSec = 1200,
                CycleTimeSec = 0.5,
                MaxMotionBlurPx = 0.5,
                FNumber = 4,
                WavelengthNm = 550,
                Material = SurfaceMaterial.ColorPrint,
                FeatureType = FeatureType.ColorDiff,
                NeedColorInfo = false,
                RequireTelecentric = false,
                BitDepth = 8,
            },
        },
    ];
}

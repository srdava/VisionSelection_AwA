using System.Text.Json.Serialization;

namespace VisionSelection.Core;

// ============================================================================
// 枚举（JSON 值与 TypeScript 版保持一致，供已存方案 / 器件库 JSON 双向兼容）
// ============================================================================

public enum ApplicationType { Measurement, Defect, Alignment, Barcode, Ocr }

public enum AcquisitionMode
{
    [JsonStringEnumMemberName("area_static")] AreaStatic,
    [JsonStringEnumMemberName("area_flying")] AreaFlying,
    [JsonStringEnumMemberName("line_scan")] LineScan,
}

public enum SurfaceMaterial
{
    Matte,
    [JsonStringEnumMemberName("metal_reflective")] MetalReflective,
    Mirror,
    Transparent,
    Curved,
    [JsonStringEnumMemberName("color_print")] ColorPrint,
}

public enum FeatureType
{
    Contour,
    [JsonStringEnumMemberName("surface_scratch")] SurfaceScratch,
    [JsonStringEnumMemberName("color_diff")] ColorDiff,
    [JsonStringEnumMemberName("texture_pattern")] TexturePattern,
    [JsonStringEnumMemberName("code_text")] CodeText,
    [JsonStringEnumMemberName("height_bump")] HeightBump,
}

public enum CameraMount
{
    [JsonStringEnumMemberName("C")] C,
    [JsonStringEnumMemberName("CS")] CS,
    [JsonStringEnumMemberName("F")] F,
    [JsonStringEnumMemberName("M42")] M42,
    [JsonStringEnumMemberName("M58")] M58,
}

public enum CameraInterface
{
    [JsonStringEnumMemberName("GigE")] GigE,
    [JsonStringEnumMemberName("5GigE")] FiveGigE,
    [JsonStringEnumMemberName("10GigE")] TenGigE,
    [JsonStringEnumMemberName("USB3")] USB3,
    [JsonStringEnumMemberName("CoaXPress")] CoaXPress,
    [JsonStringEnumMemberName("CameraLink")] CameraLink,
}

public enum ShutterType { Global, Rolling }

public enum ColorType { Mono, Color }

public enum LensType { Fa, Telecentric, Macro }

public enum LightType
{
    [JsonStringEnumMemberName("ring_high")] RingHigh,
    [JsonStringEnumMemberName("ring_low")] RingLow,
    Bar,
    Backlight,
    Coaxial,
    Dome,
    [JsonStringEnumMemberName("line_bright")] LineBright,
}

public enum LightColor
{
    White, Red, Blue, Green,
    [JsonStringEnumMemberName("ir")] Ir,
    [JsonStringEnumMemberName("uv")] Uv,
}

public enum CheckStatus { Pass, Warn, Fail }

public enum SolutionTier { Economy, Recommended, Precision, Custom }

public enum TargetHue { Neutral, Red, Green, Blue, Yellow }

public enum SensorKind { Area, Line }

public enum PrecisionMode { Feature, Pixel }

public enum LightingMode { Auto, Manual }

public enum PatternType
{
    [JsonStringEnumMemberName("checkerboard")] Checkerboard,
    [JsonStringEnumMemberName("circle_grid")] CircleGrid,
}

public enum AccessoryCategory
{
    Controller, Filter, Adapter, Cable, Framegrabber, Bracket,
}

// 3D 选型（Beta）
public enum Technology3D
{
    [JsonStringEnumMemberName("laser_profiler")] LaserProfiler,
    [JsonStringEnumMemberName("structured_light")] StructuredLight,
}

public enum Application3D
{
    [JsonStringEnumMemberName("weld_seam")] WeldSeam,
    [JsonStringEnumMemberName("pin_coplanarity")] PinCoplanarity,
    [JsonStringEnumMemberName("flatness_glue")] FlatnessGlue,
    [JsonStringEnumMemberName("bin_picking")] BinPicking,
    [JsonStringEnumMemberName("height_step")] HeightStep,
}

public enum Surface3D
{
    [JsonStringEnumMemberName("metal_reflective")] MetalReflective,
    Matte,
    [JsonStringEnumMemberName("dark_rubber")] DarkRubber,
    [JsonStringEnumMemberName("transparent_mirror")] TransparentMirror,
}

public enum Sensor3DInterface
{
    [JsonStringEnumMemberName("GigE")] GigE,
    [JsonStringEnumMemberName("10GigE")] TenGigE,
    [JsonStringEnumMemberName("CoaXPress")] CoaXPress,
    [JsonStringEnumMemberName("Controller")] Controller,
}

// ============================================================================
// 输入需求与关联模型
// ============================================================================

public sealed record LightingConstraints
{
    public bool? BottomBlocked { get; init; }
    public bool? TopSpaceTight { get; init; }
    public bool? StrongAmbientLight { get; init; }
    public bool? MultiFeatureDualLight { get; init; }
    public TargetHue? TargetHue { get; init; }
}

public sealed record CustomLightingConfig
{
    public LightType PrimaryType { get; init; } = LightType.RingHigh;
    public LightType? SecondaryType { get; init; }
    public LightColor Color { get; init; } = LightColor.Red;
    public double MountHeightMm { get; init; } = 60;
    public double SizeMm { get; init; } = 120;
    public double PowerW { get; init; } = 16;
    public double? IrradiationAngleDeg { get; init; }
    public bool UsePolarizer { get; init; }
    public bool UseBandpassFilter { get; init; }
    public bool StrobeEnabled { get; init; }
}

public sealed record Requirement
{
    public ApplicationType Application { get; init; } = ApplicationType.Defect;
    public AcquisitionMode AcquisitionMode { get; init; } = AcquisitionMode.AreaStatic;
    public double WorkpieceLengthMm { get; init; } = 80;
    public double WorkpieceWidthMm { get; init; } = 60;
    public double WorkpieceHeightDiffMm { get; init; } = 2.0;
    public double FovMarginRatio { get; init; } = 1.15;
    public PrecisionMode PrecisionMode { get; init; } = PrecisionMode.Feature;
    public double MinFeatureMm { get; init; } = 0.1;
    public double PixelsPerFeature { get; init; } = 3;
    public double TargetPixelResolutionMm { get; init; } = 0.03;
    public double WorkingDistanceMm { get; init; } = 250;
    public double MinWorkingDistanceMm { get; init; } = 120;
    public double MaxWorkingDistanceMm { get; init; } = 500;
    public double MaxInstallHeightMm { get; init; } = 550;
    public double LineSpeedMmPerSec { get; init; }
    public double CycleTimeSec { get; init; } = 0.8;
    public double MaxMotionBlurPx { get; init; } = 0.5;
    public double FNumber { get; init; } = 5.6;
    public double WavelengthNm { get; init; } = 630;
    public SurfaceMaterial Material { get; init; } = SurfaceMaterial.MetalReflective;
    public FeatureType FeatureType { get; init; } = FeatureType.SurfaceScratch;
    public bool NeedColorInfo { get; init; }
    public bool RequireTelecentric { get; init; }
    public int BitDepth { get; init; } = 8;

    // 扩展工程参数（可空，向后兼容）
    public LightingMode? LightingMode { get; init; }
    public CustomLightingConfig? CustomLighting { get; init; }
    public LightingConstraints? LightingConstraints { get; init; }
    public bool? UseDeepLearning { get; init; }
    public double? MeasurementToleranceMm { get; init; }
    public double? FixtureJitterMm { get; init; }
}

public sealed record CameraSpec
{
    public string Id { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Model { get; init; } = "";
    public SensorKind SensorType { get; init; }
    public int ResolutionX { get; init; }
    public int ResolutionY { get; init; }
    public double PixelSizeUm { get; init; }
    public double SensorWidthMm { get; init; }
    public double SensorHeightMm { get; init; }
    public string SensorFormatLabel { get; init; } = "";
    public CameraMount Mount { get; init; }
    public ShutterType Shutter { get; init; }
    public double MaxFps { get; init; }
    public double? MaxLineRateKhz { get; init; }
    public CameraInterface Interface { get; init; }
    public ColorType ColorType { get; init; }
    public double BodyLengthMm { get; init; }
    public double PriceCny { get; init; }
    public string? Notes { get; init; }
}

public sealed record LensSpec
{
    public string Id { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Model { get; init; } = "";
    public LensType LensType { get; init; }
    public double FocalLengthMm { get; init; }
    public double? Magnification { get; init; }
    public double? FixedWorkingDistanceMm { get; init; }
    public double MaxImageCircleMm { get; init; }
    public string SensorFormatLabel { get; init; } = "";
    public double MinFNumber { get; init; }
    public double MaxFNumber { get; init; }
    public CameraMount Mount { get; init; }
    public double MinWorkingDistanceMm { get; init; }
    public double ResolutionClassMp { get; init; }
    public double DistortionPct { get; init; }
    public double LengthMm { get; init; }
    public double PriceCny { get; init; }
    public string? Notes { get; init; }
}

public sealed record LightSpec
{
    public string Id { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Model { get; init; } = "";
    public LightType LightType { get; init; }
    public LightColor Color { get; init; }
    public double SizeMm { get; init; }
    public double? WidthMm { get; init; }
    public double MinWorkingDistanceMm { get; init; }
    public double MaxWorkingDistanceMm { get; init; }
    public double PowerW { get; init; }
    public bool StrobeSupported { get; init; }
    public double PriceCny { get; init; }
    public string? Notes { get; init; }
}

public sealed record HardwareCatalog
{
    public IReadOnlyList<CameraSpec> Cameras { get; init; } = [];
    public IReadOnlyList<LensSpec> Lenses { get; init; } = [];
    public IReadOnlyList<LightSpec> Lights { get; init; } = [];
}

// ============================================================================
// 计算结果模型
// ============================================================================

public sealed record EngineeringCheck
{
    public string Id { get; init; } = "";
    public string Category { get; init; } = "";
    public string Title { get; init; } = "";
    public CheckStatus Status { get; init; }
    public string Actual { get; init; } = "";
    public string Target { get; init; } = "";
    public string Detail { get; init; } = "";
    public string? Suggestion { get; init; }
}

public sealed record FormulaEntry
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Expression { get; init; } = "";
    public string Substituted { get; init; } = "";
    public string Result { get; init; } = "";
    public string Unit { get; init; } = "";
    public string? Basis { get; init; }
    public string? Boundary { get; init; }
    public CheckStatus? BoundaryStatus { get; init; }
    public string? BoundaryWarning { get; init; }
    public string? Note { get; init; }
}

public sealed record WdFovPoint
{
    public double WdMm { get; init; }
    public double FovXMm { get; init; }
    public double FovYMm { get; init; }
}

public sealed record ApertureCurvePoint
{
    public double FNumber { get; init; }
    public double DofMm { get; init; }
    public double AiryDiskUm { get; init; }
    public bool DiffractionLimited { get; init; }
}

public sealed record RelativeIlluminationBudget
{
    public double ExposureUs { get; init; }
    public double FNumber { get; init; }
    public double PixelAreaUm2 { get; init; }
    public double FilterTransmittance { get; init; }
    public double StrobeBoostFactor { get; init; }
    public double DistanceAttenuation { get; init; }
    public double RelativeExposureIndex { get; init; }
    public CheckStatus Status { get; init; }
    public string VerdictLabel { get; init; } = "";
    public string Summary { get; init; } = "";
    public IReadOnlyList<string> Suggestions { get; init; } = [];
}

public sealed record ErrorBudgetComponent
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public double ValueMm { get; init; }
    public double SharePct { get; init; }
    public string FormulaNote { get; init; } = "";
}

public sealed record CalibrationBoardRecommendation
{
    public PatternType PatternType { get; init; }
    public string PatternLabel { get; init; } = "";
    public double BoardActiveWidthMm { get; init; }
    public double BoardActiveHeightMm { get; init; }
    public double CellPitchMm { get; init; }
    public double PixelsPerCell { get; init; }
    public int GridCols { get; init; }
    public int GridRows { get; init; }
    public string Substrate { get; init; } = "";
    public int AccuracyGradeUm { get; init; }
    public IReadOnlyList<string> Notes { get; init; } = [];
}

public sealed record MeasurementErrorBudget
{
    public double TargetToleranceMm { get; init; }
    public double RssTotalErrorMm { get; init; }
    public double WorstCaseErrorMm { get; init; }
    public double SafetyRatio { get; init; }
    public CheckStatus Status { get; init; }
    public string VerdictLabel { get; init; } = "";
    public IReadOnlyList<ErrorBudgetComponent> Components { get; init; } = [];
    public CalibrationBoardRecommendation CalibrationBoard { get; init; } = new();
}

public sealed record OpticalCalculation
{
    public double FovXMm { get; init; }
    public double FovYMm { get; init; }
    public double FovDiagonalMm { get; init; }
    public double RequiredPixelResMm { get; init; }
    public int RequiredResX { get; init; }
    public int RequiredResY { get; init; }
    public double RequiredMegapixels { get; init; }
    public int SuggestedCameraCount { get; init; }
    public double OverlapMm { get; init; }
    public string? MultiCamReason { get; init; }
    public double? MaxExposureUs { get; init; }
    public bool RequiresStrobe { get; init; }
    public bool RequiresGlobalShutter { get; init; }
    public double RequiredFps { get; init; }
    public double? RequiredLineRateKhz { get; init; }
    public double EstimatedPerspectiveErrorMm { get; init; }
    public bool RecommendTelecentric { get; init; }
    public double ReferenceSensorWidthMm { get; init; }
    public double ReferenceFocalLengthMm { get; init; }
    public double ReferenceMagnification { get; init; }
    public double ReferenceDoFMm { get; init; }
    public double AiryDiskUm { get; init; }
    public double DiffractionLimitLpMm { get; init; }
    public IReadOnlyList<WdFovPoint> WdFovCurve { get; init; } = [];
    public IReadOnlyList<ApertureCurvePoint> ApertureCurve { get; init; } = [];
    public IReadOnlyList<FormulaEntry> Formulas { get; init; } = [];
    public IReadOnlyList<EngineeringCheck> GeneralChecks { get; init; } = [];
}

public sealed record LightingOption
{
    public LightType Type { get; init; }
    public string Label { get; init; } = "";
    public string Reason { get; init; } = "";
}

public sealed record LightingRecommendation
{
    public LightingMode Mode { get; init; }
    public LightType PrimaryType { get; init; }
    public string PrimaryLabel { get; init; } = "";
    public LightType? SecondaryType { get; init; }
    public string? SecondaryLabel { get; init; }
    public string? SecondaryReason { get; init; }
    public IReadOnlyList<LightingOption> AlternativeTypes { get; init; } = [];
    public IReadOnlyList<LightingOption> EliminatedTypes { get; init; } = [];
    public LightColor Color { get; init; }
    public string ColorLabel { get; init; } = "";
    public double WavelengthNm { get; init; }
    public string? ComplementaryNote { get; init; }
    public ColorType CameraColorAdvice { get; init; }
    public bool UsePolarizer { get; init; }
    public bool UseBandpassFilter { get; init; }
    public double RecommendedLightSizeMm { get; init; }
    public double RecommendedLightHeightMm { get; init; }
    public double? CustomPowerW { get; init; }
    public double? IrradiationAngleDeg { get; init; }
    public bool StrobeRecommended { get; init; }
    public int ControllerChannels { get; init; }
    public double ControllerChannelPowerW { get; init; }
    public IReadOnlyList<string> Rationale { get; init; } = [];
    public IReadOnlyList<string> RiskTips { get; init; } = [];
    public IReadOnlyList<string> ManualMismatchWarnings { get; init; } = [];
    public IReadOnlyList<string> SamplingChecklist { get; init; } = [];
}

public sealed record AccessoryItem
{
    public string Id { get; init; } = "";
    public AccessoryCategory Category { get; init; }
    public string Name { get; init; } = "";
    public string Spec { get; init; } = "";
    public double Quantity { get; init; }
    public double UnitPriceCny { get; init; }
}

public sealed record BomLineItem
{
    public string Category { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Model { get; init; } = "";
    public string SpecSummary { get; init; } = "";
    public double Quantity { get; init; }
    public double UnitPriceCny { get; init; }
    public double SubtotalCny { get; init; }
    public string? Note { get; init; }
}

public sealed record SolutionMetrics
{
    public double ActualPixelResMm { get; init; }
    public double ActualFovXMm { get; init; }
    public double ActualFovYMm { get; init; }
    public double ActualWdMm { get; init; }
    public double Magnification { get; init; }
    public double DofMm { get; init; }
    public double AiryDiskUm { get; init; }
    public double NyquistLpMm { get; init; }
    public double SensorDiagonalMm { get; init; }
    public double ExtensionTubeMm { get; init; }
    public bool MountAdapterNeeded { get; init; }
    public double TotalStackHeightMm { get; init; }
    public double BandwidthMBps { get; init; }
    public double InterfaceMaxMBps { get; init; }
    public double BandwidthUtilizationPct { get; init; }
    public double? RecommendedExposureUs { get; init; }
    public double ActualMotionBlurPx { get; init; }
    public double? EffectiveLineRateKhz { get; init; }
    public double FovUtilizationPct { get; init; }
}

public sealed record CandidateEvaluation
{
    public SolutionTier Tier { get; init; }
    public string TierLabel { get; init; } = "";
    public string SummaryTag { get; init; } = "";
    public double Score { get; init; }
    public CameraSpec Camera { get; init; } = new();
    public LensSpec Lens { get; init; } = new();
    public LightSpec Light { get; init; } = new();
    public LightSpec? SecondaryLight { get; init; }
    public int CameraCount { get; init; }
    public IReadOnlyList<AccessoryItem> Accessories { get; init; } = [];
    public IReadOnlyList<BomLineItem> Bom { get; init; } = [];
    public double TotalPriceCny { get; init; }
    public SolutionMetrics Metrics { get; init; } = new();
    public RelativeIlluminationBudget Illumination { get; init; } = new();
    public MeasurementErrorBudget ErrorBudget { get; init; } = new();
    public IReadOnlyList<EngineeringCheck> Checks { get; init; } = [];
    public int PassCount { get; init; }
    public int WarnCount { get; init; }
    public int FailCount { get; init; }
    public IReadOnlyList<FormulaEntry> Formulas { get; init; } = [];
}

public sealed record LockedHardware
{
    public string? CameraId { get; init; }
    public string? LensId { get; init; }
    public string? LightId { get; init; }
}

public sealed record ReverseCalcInput
{
    public string CameraId { get; init; } = "";
    public string LensId { get; init; } = "";
    public double WorkingDistanceMm { get; init; } = 250;
    public double FNumber { get; init; } = 5.6;
    public double ExposureUs { get; init; } = 500;
    public double LineSpeedMmPerSec { get; init; }
    public double MaxMotionBlurPx { get; init; } = 0.5;
    public double PixelsPerDefect { get; init; } = 3;
    public bool UsePolarizer { get; init; }
    public bool UseBandpassFilter { get; init; }
    public bool StrobeEnabled { get; init; }
    public double WavelengthNm { get; init; } = 630;
}

public sealed record ReverseCalcResult
{
    public CameraSpec Camera { get; init; } = new();
    public LensSpec Lens { get; init; } = new();
    public double EffectiveWdMm { get; init; }
    public double Magnification { get; init; }
    public double FovXMm { get; init; }
    public double FovYMm { get; init; }
    public double PixelResMm { get; init; }
    public double MinDetectableDefectMm { get; init; }
    public double EstimatedMeasurementAccuracyMm { get; init; }
    public double DofMm { get; init; }
    public double AiryDiskUm { get; init; }
    public double NyquistLpMm { get; init; }
    public double ExtensionTubeMm { get; init; }
    public double TotalStackHeightMm { get; init; }
    public bool ImageCircleOk { get; init; }
    public double SensorDiagonalMm { get; init; }
    public double MaxLineSpeedMmPerSec { get; init; }
    public double ActualBlurAtSpeedPx { get; init; }
    public RelativeIlluminationBudget Illumination { get; init; } = new();
    public IReadOnlyList<string> Warnings { get; init; } = [];
    public IReadOnlyList<FormulaEntry> Formulas { get; init; } = [];
}

public sealed record InterfaceSummaryItem
{
    public CameraInterface InterfaceType { get; init; }
    public int CameraCount { get; init; }
    public string RecommendedCards { get; init; } = "";
    public int CardCount { get; init; }
    public double EstimatedCostCny { get; init; }
}

public sealed record PowerBudget
{
    public double CameraPowerW { get; init; }
    public double LightAndControllerPowerW { get; init; }
    public double TotalLoadW { get; init; }
    public double RecommendedPsuW { get; init; }
    public string RecommendedPsuSpec { get; init; } = "";
    public double EstimatedCostCny { get; init; }
}

public sealed record IpcRecommendation
{
    public string TierLabel { get; init; } = "";
    public string CpuSpec { get; init; } = "";
    public string RamSpec { get; init; } = "";
    public string GpuSpec { get; init; } = "";
    public string StorageSpec { get; init; } = "";
    public double EstimatedCostCny { get; init; }
    public IReadOnlyList<string> Rationale { get; init; } = [];
}

public sealed record LineInfrastructurePlan
{
    public int StationCount { get; init; }
    public int TotalCameraCount { get; init; }
    public double TotalBandwidthMBps { get; init; }
    public double TotalMegapixelsPerSec { get; init; }
    public int DeepLearningStationCount { get; init; }
    public IReadOnlyList<InterfaceSummaryItem> InterfaceSummary { get; init; } = [];
    public PowerBudget PowerBudget { get; init; } = new();
    public IpcRecommendation IpcRecommendation { get; init; } = new();
    public IReadOnlyList<BomLineItem> InfraBom { get; init; } = [];
    public double InfraTotalCny { get; init; }
}

public sealed record ScenarioPreset
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Industry { get; init; } = "";
    public string Badge { get; init; } = "";
    public string Description { get; init; } = "";
    public Requirement Requirement { get; init; } = new();
}

public sealed record VisionStation
{
    public string Id { get; init; } = "";
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public Requirement Requirement { get; init; } = new();
    public LockedHardware LockedHardware { get; init; } = new();
    public SolutionTier SelectedTier { get; init; } = SolutionTier.Recommended;
    public string Notes { get; init; } = "";
    public string UpdatedAt { get; init; } = "";
}

public sealed record VisionProject
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Customer { get; init; } = "";
    public string Owner { get; init; } = "";
    public IReadOnlyList<VisionStation> Stations { get; init; } = [];
    public string CreatedAt { get; init; } = "";
    public string UpdatedAt { get; init; } = "";
}

// ============================================================================
// 2D 光路几何布局模型
// ============================================================================

public readonly record struct DiagramPoint(double X, double Y);

public sealed record DiagramRect
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Width { get; init; }
    public double Height { get; init; }
}

public sealed record CameraFovRect
{
    public double X { get; init; }
    public double Y { get; init; }
    public double Width { get; init; }
    public double Height { get; init; }
    public string Label { get; init; } = "";
}

public sealed record LightRayPath
{
    public DiagramPoint From { get; init; }
    public DiagramPoint To { get; init; }
    public DiagramPoint? ReflectedTo { get; init; }
    public bool? Dashed { get; init; }
}

public sealed record OpticalDiagramAnnotations
{
    public double WdStartY { get; init; }
    public double WdEndY { get; init; }
    public string WdLabel { get; init; } = "";
    public double FovStartX { get; init; }
    public double FovEndX { get; init; }
    public double FovY { get; init; }
    public string FovLabel { get; init; } = "";
    public double StackStartY { get; init; }
    public double StackEndY { get; init; }
    public string StackLabel { get; init; } = "";
    public string DofLabel { get; init; } = "";
    public string LightHeightLabel { get; init; } = "";
}

public sealed record OpticalDiagramLayout
{
    public double ViewWidth { get; init; }
    public double ViewHeight { get; init; }
    public double CenterX { get; init; }
    public double ScalePxPerMm { get; init; }
    public DiagramRect CameraRect { get; init; } = new();
    public DiagramRect LensRect { get; init; } = new();
    public DiagramRect LightRect { get; init; } = new();
    public LightType LightType { get; init; }
    public DiagramRect WorkpieceRect { get; init; } = new();
    public DiagramRect DofBandRect { get; init; } = new();
    public double FocalPlaneY { get; init; }
    public IReadOnlyList<DiagramPoint> FovConePoints { get; init; } = [];
    public double? MaxHeightLineY { get; init; }
    public bool HeightExceeded { get; init; }
    public bool DofExceeded { get; init; }
    public IReadOnlyList<LightRayPath> LightRayPaths { get; init; } = [];
    public OpticalDiagramAnnotations Annotations { get; init; } = new();
}

public sealed record TopViewAnnotations
{
    public string ActualFovLabel { get; init; } = "";
    public string RequiredFovLabel { get; init; } = "";
    public string WorkpieceLabel { get; init; } = "";
    public string UtilizationLabel { get; init; } = "";
}

public sealed record TopViewDiagramLayout
{
    public double ViewWidth { get; init; }
    public double ViewHeight { get; init; }
    public double ScalePxPerMm { get; init; }
    public IReadOnlyList<CameraFovRect> CameraFovRects { get; init; } = [];
    public IReadOnlyList<DiagramRect> OverlapRects { get; init; } = [];
    public DiagramRect RequiredFovRect { get; init; } = new();
    public DiagramRect WorkpieceRect { get; init; } = new();
    public double FovUtilizationPct { get; init; }
    public int CameraCount { get; init; }
    public double OverlapMm { get; init; }
    public TopViewAnnotations Annotations { get; init; } = new();
}

// ============================================================================
// 项目汇总报告
// ============================================================================

public sealed record StationEvaluationBundle
{
    public string StationId { get; init; } = "";
    public string StationCode { get; init; } = "";
    public string StationName { get; init; } = "";
    public Requirement Requirement { get; init; } = new();
    public OpticalCalculation Calc { get; init; } = new();
    public LightingRecommendation Lighting { get; init; } = new();
    public CandidateEvaluation Solution { get; init; } = new();
    public string Notes { get; init; } = "";
}

public sealed record ProjectSummaryReport
{
    public VisionProject Project { get; init; } = new();
    public IReadOnlyList<StationEvaluationBundle> Stations { get; init; } = [];
    public IReadOnlyList<BomLineItem> ConsolidatedBom { get; init; } = [];
    public double GrandTotalCny { get; init; }
    public LineInfrastructurePlan Infrastructure { get; init; } = new();
    public double TurnkeyTotalCny { get; init; }
}

// ============================================================================
// 3D 选型模型（Beta）
// ============================================================================

public sealed record Requirement3D
{
    public Technology3D Technology { get; init; }
    public Application3D Application { get; init; }
    public double ScanWidthXMm { get; init; }
    public double ScanLengthYMm { get; init; }
    public double HeightRangeZMm { get; init; }
    public double ZToleranceMm { get; init; }
    public double TargetXYPitchMm { get; init; }
    public double LineSpeedMmPerSec { get; init; }
    public double CycleTimeSec { get; init; }
    public double StepHeightMm { get; init; }
    public double GrooveWidthMm { get; init; }
    public double MaxInstallHeightMm { get; init; }
    public Surface3D Surface { get; init; }
}

public sealed record Sensor3DSpec
{
    public string Id { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Model { get; init; } = "";
    public Technology3D Technology { get; init; }
    public double WavelengthNm { get; init; }
    public string LightLabel { get; init; } = "";
    public int ProfilePointsX { get; init; }
    public int? PointsY { get; init; }
    public double ReferenceDistanceMm { get; init; }
    public double MeasurementRangeZMm { get; init; }
    public double FovNearMm { get; init; }
    public double FovRefMm { get; init; }
    public double FovFarMm { get; init; }
    public double? FovYMm { get; init; }
    public double ZRepeatabilityUm { get; init; }
    public double? MaxScanRateHz { get; init; }
    public double? AcqTimeMs { get; init; }
    public double TriangulationAngleDeg { get; init; }
    public double BodyHeightMm { get; init; }
    public Sensor3DInterface Interface { get; init; }
    public double PriceCny { get; init; }
    public string Notes { get; init; } = "";
}

public sealed record Preset3D
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Badge { get; init; } = "";
    public string Description { get; init; } = "";
    public Requirement3D Requirement { get; init; } = new();
}

public sealed record Solution3DMetrics
{
    public double ActualXPitchMm { get; init; }
    public double ActualYPitchMm { get; init; }
    public double? RequiredScanRateHz { get; init; }
    public double ZRepeatabilityMm { get; init; }
    public double ZSafetyRatio { get; init; }
    public double ShadowLengthMm { get; init; }
    public double MinClearanceWdMm { get; init; }
    public double TotalStackHeightMm { get; init; }
    public double TotalFovXMm { get; init; }
    public double TotalAcqTimeSec { get; init; }
}

public sealed record Solution3DEvaluation
{
    public SolutionTier Tier { get; init; }
    public string TierLabel { get; init; } = "";
    public double Score { get; init; }
    public Sensor3DSpec Sensor { get; init; } = new();
    public int SensorCount { get; init; }
    public Solution3DMetrics Metrics { get; init; } = new();
    public IReadOnlyList<BomLineItem> Bom { get; init; } = [];
    public double TotalPriceCny { get; init; }
    public IReadOnlyList<EngineeringCheck> Checks { get; init; } = [];
    public int PassCount { get; init; }
    public int WarnCount { get; init; }
    public int FailCount { get; init; }
    public IReadOnlyList<FormulaEntry> Formulas { get; init; } = [];
}

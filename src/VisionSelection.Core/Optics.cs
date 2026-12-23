using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

public static class Optics
{
    public static readonly IReadOnlyDictionary<CameraInterface, double> InterfaceBandwidthMBps = new Dictionary<CameraInterface, double>
    {
        [CameraInterface.GigE] = 115,
        [CameraInterface.USB3] = 380,
        [CameraInterface.FiveGigE] = 550,
        [CameraInterface.CameraLink] = 680,
        [CameraInterface.TenGigE] = 1100,
        [CameraInterface.CoaXPress] = 2400,
    };

    public static readonly double[] StandardFocalLengthsMm = [6, 8, 12, 16, 25, 35, 50, 75];

    public static double Round(double value, int digits = 2) => Format.Round(value, digits);
    public static double Clamp(double value, double min, double max) => Format.Clamp(value, min, max);

    public static double GetRequiredPixelResolutionMm(Requirement req)
    {
        if (req.PrecisionMode == PrecisionMode.Pixel)
        {
            return Math.Max(0.0005, req.TargetPixelResolutionMm);
        }
        var k = Math.Max(1, req.PixelsPerFeature);
        return Math.Max(0.0005, req.MinFeatureMm / k);
    }

    public static OpticalCalculation CalculateOpticalRequirements(Requirement req)
    {
        var margin = Math.Max(1.0, req.FovMarginRatio);
        var fovXMm = Math.Max(1, req.WorkpieceLengthMm) * margin;
        var fovYMm = req.AcquisitionMode == AcquisitionMode.LineScan
            ? Math.Max(1, req.WorkpieceWidthMm)
            : Math.Max(1, req.WorkpieceWidthMm) * margin;
        var fovDiagonalMm = Math.Sqrt(fovXMm * fovXMm + (req.AcquisitionMode == AcquisitionMode.LineScan ? 0 : fovYMm * fovYMm));

        var requiredPixelResMm = GetRequiredPixelResolutionMm(req);
        var requiredResX = (int)Math.Ceiling(fovXMm / requiredPixelResMm);
        var requiredResY = req.AcquisitionMode == AcquisitionMode.LineScan ? 1 : (int)Math.Ceiling(fovYMm / requiredPixelResMm);
        var requiredMegapixels = req.AcquisitionMode == AcquisitionMode.LineScan
            ? Round(requiredResX / 1000.0, 2)
            : Round(requiredResX * (double)requiredResY / 1_000_000, 2);

        // Multi-camera suggestion
        var suggestedCameraCount = 1;
        double overlapMm = 0;
        string? multiCamReason = null;

        if (req.AcquisitionMode == AcquisitionMode.LineScan)
        {
            if (requiredResX > 16384)
            {
                suggestedCameraCount = (int)Math.Ceiling(requiredResX / 15000.0);
                overlapMm = Round(fovXMm * 0.05, 1);
                multiCamReason = $"横向需求 {requiredResX}px 超出单台 16K 线阵上限，建议 {suggestedCameraCount} 台线阵拼接";
            }
        }
        else
        {
            var aspectRatio = Math.Max(fovXMm, fovYMm) / Math.Max(1, Math.Min(fovXMm, fovYMm));
            if (requiredMegapixels > 60)
            {
                suggestedCameraCount =
                    (int)Math.Ceiling(requiredResX / 5000.0) * Math.Max(1, (int)Math.Ceiling(requiredResY / 5000.0));
                overlapMm = Round(Math.Min(fovXMm, fovYMm) * 0.08, 1);
                multiCamReason = $"单视野需求 {N(requiredMegapixels, 2)}MP 过高，建议 {suggestedCameraCount} 台相机拼接或改用线阵扫描";
            }
            else if (requiredMegapixels > 25 && aspectRatio > 2.8)
            {
                suggestedCameraCount = (int)Math.Ceiling(aspectRatio / 2);
                overlapMm = Round(fovXMm * 0.06, 1);
                multiCamReason = $"视野长宽比达 {N(aspectRatio, 1)}:1 且像素需求高，建议 {suggestedCameraCount} 台拼接或切换线阵";
            }
        }

        // Motion & cycle time
        var effectiveSpeed =
            req.AcquisitionMode == AcquisitionMode.AreaStatic ? 0 : Math.Max(0, req.LineSpeedMmPerSec);
        var requiredFps = req.CycleTimeSec > 0 ? Round(1 / req.CycleTimeSec, 2) : 1;

        double? maxExposureUs = null;
        double? requiredLineRateKhz = null;
        if (req.AcquisitionMode == AcquisitionMode.LineScan && effectiveSpeed > 0)
        {
            requiredLineRateKhz = Round(effectiveSpeed / requiredPixelResMm / 1000, 2);
            maxExposureUs = Round((1000 / Math.Max(0.01, requiredLineRateKhz.Value)) * 0.85, 1);
        }
        else if (effectiveSpeed > 0)
        {
            var blurMm = Math.Max(0.1, req.MaxMotionBlurPx) * requiredPixelResMm;
            maxExposureUs = Round((blurMm / effectiveSpeed) * 1_000_000, 1);
        }

        var requiresGlobalShutter = req.AcquisitionMode != AcquisitionMode.AreaStatic;
        var requiresStrobe = maxExposureUs is not null && maxExposureUs < 150;

        // Reference sensor for initial optical estimate before matching concrete cameras
        var referenceSensorWidthMm =
            req.AcquisitionMode == AcquisitionMode.LineScan
                ? requiredResX > 4096 ? 57.34 : 28.67
                : requiredMegapixels > 25 ? 29.9
                : requiredMegapixels > 6 ? 14.13
                : 8.45;
        var referencePixelUm =
            req.AcquisitionMode == AcquisitionMode.LineScan ? 7.0 : requiredMegapixels > 15 ? 2.5 : 3.45;

        var wd = Math.Max(20, req.WorkingDistanceMm);
        var referenceMagnification = referenceSensorWidthMm / fovXMm;
        var referenceFocalLengthMm = (wd * referenceMagnification) / (1 + referenceMagnification);

        var fNum = Math.Max(1.4, req.FNumber);
        var cocMm = (referencePixelUm * 2) / 1000;
        var referenceDoFMm = req.RequireTelecentric
            ? (2 * fNum * cocMm) / Math.Max(1e-6, referenceMagnification * referenceMagnification)
            : (2 * fNum * cocMm * (referenceMagnification + 1)) /
              Math.Max(1e-6, referenceMagnification * referenceMagnification);

        var wavelengthUm = Math.Max(0.365, req.WavelengthNm / 1000);
        var airyDiskUm = Round(2.44 * wavelengthUm * fNum, 2);
        var diffractionLimitLpMm = Round(1000 / (1.22 * wavelengthUm * fNum), 1);

        // Perspective error estimation for non-telecentric optics
        var halfDiag = fovDiagonalMm / 2;
        var estimatedPerspectiveErrorMm = Round(
            (req.WorkpieceHeightDiffMm * halfDiag) / Math.Max(1, wd), 4);
        var recommendTelecentric =
            req.RequireTelecentric ||
            (req.Application == ApplicationType.Measurement &&
             req.AcquisitionMode != AcquisitionMode.LineScan &&
             fovXMm <= 120 &&
             estimatedPerspectiveErrorMm > requiredPixelResMm * 1.5);

        // Generate curves (WD vs FOV using snapped nearest standard focal length)
        var nearestF = StandardFocalLengthsMm.Aggregate((prev, curr) =>
            Math.Abs(curr - referenceFocalLengthMm) < Math.Abs(prev - referenceFocalLengthMm) ? curr : prev);
        var sensorHeightEst =
            req.AcquisitionMode == AcquisitionMode.LineScan ? referenceSensorWidthMm : referenceSensorWidthMm * 0.75;
        var wdMin = Math.Max(50, Math.Round(req.MinWorkingDistanceMm * 0.7));
        var wdMax = Math.Max(wdMin + 100, Math.Round(req.MaxWorkingDistanceMm * 1.15));
        var wdFovCurve = new List<WdFovPoint>();
        const int steps = 12;
        for (var i = 0; i <= steps; i++)
        {
            var sampleWd = wdMin + ((wdMax - wdMin) * i) / steps;
            var effDist = Math.Max(10, sampleWd - nearestF);
            var magAtWd = nearestF / effDist;
            wdFovCurve.Add(new WdFovPoint
            {
                WdMm = Round(sampleWd, 0),
                FovXMm = Round(referenceSensorWidthMm / magAtWd, 1),
                FovYMm = Round(sensorHeightEst / magAtWd, 1),
            });
        }

        // Generate aperture trade-off curve (F# vs DoF & Airy disk)
        double[] apertureStops = [2.0, 2.8, 4.0, 5.6, 8.0, 11.0, 16.0, 22.0];
        var apertureCurve = apertureStops.Select(fn =>
        {
            var dof = req.RequireTelecentric
                ? (2 * fn * cocMm) / Math.Max(1e-6, referenceMagnification * referenceMagnification)
                : (2 * fn * cocMm * (referenceMagnification + 1)) /
                  Math.Max(1e-6, referenceMagnification * referenceMagnification);
            var airy = 2.44 * wavelengthUm * fn;
            return new ApertureCurvePoint
            {
                FNumber = fn,
                DofMm = Round(dof, 2),
                AiryDiskUm = Round(airy, 2),
                DiffractionLimited = airy > referencePixelUm * 2.2,
            };
        }).ToList();

        var thinLensOutOfBounds = !req.RequireTelecentric && referenceMagnification > 0.3;
        var diffractionBoundaryHit = airyDiskUm > referencePixelUm * 2.2;

        var formulas = new List<FormulaEntry>
        {
            new()
            {
                Id = "fov",
                Name = "设计视场 FOV",
                Expression = "FOV = L_workpiece × Margin",
                Substituted = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? $"{Raw(req.WorkpieceLengthMm)} × {Raw(margin)}"
                    : $"{Raw(req.WorkpieceLengthMm)}×{Raw(req.WorkpieceWidthMm)} × {Raw(margin)}",
                Result = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? $"{N(fovXMm, 1)} (幅宽)"
                    : $"{N(fovXMm, 1)} × {N(fovYMm, 1)}",
                Unit = "mm",
                Basis = "行业经验预留 10%~20% 机械定位偏差与镜头边缘畸变安全区",
                Boundary = "若治具来料定位误差大或无机械限位，余量系数需提高至 1.2~1.3",
                BoundaryStatus = margin < 1.05 ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = margin < 1.05 ? "余量系数 < 1.05，来料稍有偏移即可能裁切工件边缘" : null,
                Note = "预留机械定位抖动与视野边缘畸变余量",
            },
            new()
            {
                Id = "pixel-res",
                Name = "需求单像素精度",
                Expression = req.PrecisionMode == PrecisionMode.Feature ? "Res = δ_min / k_px" : "Res = Target_Pixel_Res",
                Substituted = req.PrecisionMode == PrecisionMode.Feature
                    ? $"{Raw(req.MinFeatureMm)} / {Raw(req.PixelsPerFeature)}"
                    : $"{Raw(req.TargetPixelResolutionMm)}",
                Result = $"{N(requiredPixelResMm, 4)}",
                Unit = "mm/px",
                Basis = "依据奈奎斯特采样与工业经验：缺陷检测 k=2~4px，精密尺寸测量 k=3~5px，读码最小条宽 ≥3px",
                Boundary = "前提：低噪高对比度图像；彩色 Bayer 相机因插值建议将 k 提高 1.25×",
                BoundaryStatus = req.PixelsPerFeature < 2 ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = req.PixelsPerFeature < 2 ? "每特征覆盖 < 2px 违反采样定理，极易漏检" : null,
                Note = req.PrecisionMode == PrecisionMode.Feature
                    ? $"最小特征由 {Raw(req.PixelsPerFeature)} 个像素覆盖，保证检测稳定性"
                    : "直接按工程指定单像素当量约束",
            },
            new()
            {
                Id = "resolution",
                Name = "最低相机分辨率",
                Expression = "R = ⌈FOV / Res⌉",
                Substituted = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? $"⌈{N(fovXMm, 1)} / {N(requiredPixelResMm, 4)}⌉"
                    : $"⌈{N(fovXMm, 1)} / {N(requiredPixelResMm, 4)}⌉ × ⌈{N(fovYMm, 1)} / {N(requiredPixelResMm, 4)}⌉",
                Result = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? $"{requiredResX} px ({N(requiredMegapixels, 2)}K 线阵)"
                    : $"{requiredResX} × {requiredResY} ({N(requiredMegapixels, 2)} MP)",
                Unit = "px",
                Basis = "按长短边各自满足设计视野与单像素当量向上取整",
                Boundary = "当视野长宽比 > 2.8:1 且总像素 > 25MP 时，单面阵像素浪费严重，宜改多机拼接或线阵",
                BoundaryStatus = multiCamReason is not null ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = multiCamReason,
            },
            new()
            {
                Id = "focal",
                Name = "参考焦距估算",
                Expression = "f ≈ WD × Sensor / (FOV + Sensor)",
                Substituted = $"{Raw(wd)} × {N(referenceSensorWidthMm, 2)} / ({N(fovXMm, 1)} + {N(referenceSensorWidthMm, 2)})",
                Result = $"{N(referenceFocalLengthMm, 1)} (近标称 {Raw(nearestF)}mm)",
                Unit = "mm",
                Basis = "由高斯薄透镜公式 1/u + 1/v = 1/f 与 M = Sensor/FOV 联立推导",
                Boundary = "适用边界：中远距离小倍率 (M ≤ 0.3)；大倍率微距或长焦厚透镜忽略主面间距，实际 WD 误差可达 10%~25%",
                BoundaryStatus = thinLensOutOfBounds ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = thinLensOutOfBounds
                    ? $"当前倍率 M={N(referenceMagnification, 3)}x > 0.3，请查阅具体镜头原厂 WD-FOV 规格表复核"
                    : null,
                Note = $"按参考靶面宽度 {N(referenceSensorWidthMm, 1)}mm 估算，实际焦距随匹配相机靶面精确重算",
            },
            new()
            {
                Id = "dof",
                Name = "理论景深 DoF",
                Expression = req.RequireTelecentric
                    ? "DoF = 2 · F# · c / M²"
                    : "DoF = 2 · F# · c · (M + 1) / M²",
                Substituted = $"2 × {Raw(fNum)} × {N(cocMm, 4)} × ({N(referenceMagnification, 3)} + 1) / {N(referenceMagnification, 3)}²",
                Result = $"{N(referenceDoFMm, 2)}",
                Unit = "mm",
                Basis = $"按工业机器视觉严苛清晰标准，容许弥散圆 c 取 2 倍像元尺寸 ({N(cocMm * 1000, 1)}µm)",
                Boundary = "仅在几何光学区有效；当缩光圈至衍射主导区（艾里斑 > 2.2×像元）时，实际锐度反而下降",
                BoundaryStatus = diffractionBoundaryHit ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = diffractionBoundaryHit
                    ? $"当前 F{Raw(fNum)} 已进入衍射软化区，切勿继续盲目缩小光圈换景深"
                    : null,
                Note = $"弥散圆 c 取 2 倍参考像元 ({N(cocMm * 1000, 1)}µm)",
            },
            new()
            {
                Id = "airy",
                Name = "衍射艾里斑直径",
                Expression = "d_Airy = 2.44 · λ · F#",
                Substituted = $"2.44 × {Raw(wavelengthUm)}µm × {Raw(fNum)}",
                Result = $"{N(airyDiskUm, 2)}",
                Unit = "µm",
                Basis = "瑞利圆孔衍射物理极限，决定光学系统在无像差时的最高空间解析力",
                Boundary = "要求 d_Airy ≤ 2.2 × 像元尺寸；超过此阈值后高像素传感器的分辨率优势将被光学衍射抹平",
                BoundaryStatus = diffractionBoundaryHit ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = diffractionBoundaryHit
                    ? $"d_Airy ({N(airyDiskUm, 2)}µm) 已超过 2.2×像元，建议开大光圈或换用更短波长（如蓝光 465nm）"
                    : null,
                Note = "若艾里斑 > 2倍像元尺寸，说明小光圈已触发衍射软化",
            },
        };

        if (maxExposureUs is not null)
        {
            formulas.Add(new FormulaEntry
            {
                Id = "motion",
                Name = req.AcquisitionMode == AcquisitionMode.LineScan ? "需求行频与曝光上限" : "飞拍最大允许曝光时间",
                Expression = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? "f_line = v / Res"
                    : "t_max = (Blur_px · Res) / v",
                Substituted = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? $"{Raw(effectiveSpeed)} / {N(requiredPixelResMm, 4)}"
                    : $"({Raw(req.MaxMotionBlurPx)} × {N(requiredPixelResMm, 4)}) / {Raw(effectiveSpeed)}",
                Result = req.AcquisitionMode == AcquisitionMode.LineScan
                    ? $"{N(requiredLineRateKhz ?? 0, 2)} kHz (≤{N(maxExposureUs.Value, 1)} µs)"
                    : $"{N(maxExposureUs.Value, 1)}",
                Unit = req.AcquisitionMode == AcquisitionMode.LineScan ? "kHz" : "µs",
                Basis = "限定单帧曝光时间内工件运动位移不超过允许拖影像素 (默认 0.5px)",
                Boundary = "仅适用全局快门；未计入相机最小曝光下限、光源上升沿延迟与低照度 SNR 恶化边界",
                BoundaryStatus = maxExposureUs < 50 ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = maxExposureUs < 50
                    ? $"曝光仅 {N(maxExposureUs.Value, 1)}µs，常规常亮光源进光量严重不足，必须配微秒级脉冲过驱频闪控制器"
                    : null,
                Note = requiresStrobe
                    ? "曝光极短，建议搭配高亮频闪光源与大像元全局快门"
                    : "常规高亮照明即可满足进光量",
            });
        }

        var generalChecks = new List<EngineeringCheck>();
        if (recommendTelecentric && !req.RequireTelecentric)
        {
            generalChecks.Add(new EngineeringCheck
            {
                Id = "chk-perspective",
                Category = "optics",
                Title = "测量透视误差提醒",
                Status = CheckStatus.Warn,
                Actual = $"{N(estimatedPerspectiveErrorMm, 4)} mm",
                Target = $"≤ {N(requiredPixelResMm * 1.5, 4)} mm",
                Detail = $"工件高度差 {Raw(req.WorkpieceHeightDiffMm)}mm 在普通 FA 镜头边缘将产生约 {N(estimatedPerspectiveErrorMm, 4)}mm 透视偏差",
                Suggestion = "精密尺寸测量建议开启「远心镜头」模式或减小工件高度定位波动",
            });
        }
        if (multiCamReason is not null)
        {
            generalChecks.Add(new EngineeringCheck
            {
                Id = "chk-multicam",
                Category = "resolution",
                Title = "多相机拼接 / 线阵建议",
                Status = CheckStatus.Warn,
                Actual = $"{suggestedCameraCount} 台",
                Target = "单相机覆盖",
                Detail = multiCamReason,
                Suggestion = $"按每侧重叠区 {N(overlapMm, 1)}mm 规划拼接标定，或改为线阵飞扫",
            });
        }
        if (requiresStrobe)
        {
            generalChecks.Add(new EngineeringCheck
            {
                Id = "chk-strobe",
                Category = "motion",
                Title = "超短曝光频闪需求",
                Status = CheckStatus.Warn,
                Actual = $"{N(maxExposureUs ?? 0, 1)} µs",
                Target = "≥ 150 µs 常亮区间",
                Detail = $"为将运动模糊控制在 {Raw(req.MaxMotionBlurPx)}px 以内，曝光需压缩至 {N(maxExposureUs ?? 0, 1)}µs",
                Suggestion = "必须配备高频增亮频闪控制器（2~5倍过驱亮度），并优先选择 ≥3.45µm 全局快门相机",
            });
        }

        return new OpticalCalculation
        {
            FovXMm = Round(fovXMm, 2),
            FovYMm = Round(fovYMm, 2),
            FovDiagonalMm = Round(fovDiagonalMm, 2),
            RequiredPixelResMm = Round(requiredPixelResMm, 5),
            RequiredResX = requiredResX,
            RequiredResY = requiredResY,
            RequiredMegapixels = requiredMegapixels,
            SuggestedCameraCount = suggestedCameraCount,
            OverlapMm = overlapMm,
            MultiCamReason = multiCamReason,
            MaxExposureUs = maxExposureUs is not null ? Round(maxExposureUs.Value, 1) : null,
            RequiresStrobe = requiresStrobe,
            RequiresGlobalShutter = requiresGlobalShutter,
            RequiredFps = requiredFps,
            RequiredLineRateKhz = requiredLineRateKhz is not null ? Round(requiredLineRateKhz.Value, 2) : null,
            EstimatedPerspectiveErrorMm = estimatedPerspectiveErrorMm,
            RecommendTelecentric = recommendTelecentric,
            ReferenceSensorWidthMm = Round(referenceSensorWidthMm, 2),
            ReferenceFocalLengthMm = Round(referenceFocalLengthMm, 2),
            ReferenceMagnification = Round(referenceMagnification, 4),
            ReferenceDoFMm = Round(referenceDoFMm, 2),
            AiryDiskUm = airyDiskUm,
            DiffractionLimitLpMm = diffractionLimitLpMm,
            WdFovCurve = wdFovCurve,
            ApertureCurve = apertureCurve,
            Formulas = formulas,
            GeneralChecks = generalChecks,
        };
    }
}

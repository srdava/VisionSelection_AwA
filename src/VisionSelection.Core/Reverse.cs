using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

/// <summary>
/// Reverse Engineering Capability Calculator:
/// Given an existing Camera + Lens + Installation Height (WD) + Aperture + Exposure,
/// compute the exact FOV, pixel resolution, minimum detectable defect, DoF, max line speed,
/// and relative illumination budget.
/// </summary>
public static class Reverse
{
    public static ReverseCalcResult CalculateReverseCapability(ReverseCalcInput input, HardwareCatalog catalog)
    {
        var camera = catalog.Cameras.FirstOrDefault(c => c.Id == input.CameraId) ?? catalog.Cameras[0];
        var lens = catalog.Lenses.FirstOrDefault(l => l.Id == input.LensId) ?? catalog.Lenses[0];

        var isLine = camera.SensorType == SensorKind.Line;
        var isTelecentric = lens.LensType == LensType.Telecentric;

        var sensorDiagonalMm = Round(
            isLine
                ? camera.SensorWidthMm
                : Math.Sqrt(camera.SensorWidthMm * camera.SensorWidthMm + camera.SensorHeightMm * camera.SensorHeightMm),
            2);
        var imageCircleOk = lens.MaxImageCircleMm >= sensorDiagonalMm * 0.98;

        double effectiveWdMm;
        double magnification;
        var extensionTubeMm = 0.0;

        if (isTelecentric && lens.Magnification is not null)
        {
            magnification = lens.Magnification.Value;
            effectiveWdMm = lens.FixedWorkingDistanceMm ?? lens.MinWorkingDistanceMm;
        }
        else
        {
            var f = Math.Max(4, lens.FocalLengthMm);
            effectiveWdMm = Math.Max(f * 1.35, input.WorkingDistanceMm);
            magnification = f / Math.Max(1, effectiveWdMm - f);

            if (effectiveWdMm < lens.MinWorkingDistanceMm)
            {
                var mAtMod = f / Math.Max(1, lens.MinWorkingDistanceMm - f);
                extensionTubeMm = Math.Max(0, f * (magnification - mAtMod));
            }
        }

        var fovXMm = camera.SensorWidthMm / Math.Max(1e-5, magnification);
        var fovYMm = isLine ? fovXMm : camera.SensorHeightMm / Math.Max(1e-5, magnification);
        var pixelResMm = fovXMm / camera.ResolutionX;

        var pixelsPerDefect = Math.Max(1, input.PixelsPerDefect == 0 ? 3 : input.PixelsPerDefect);
        var minDetectableDefectMm = pixelResMm * pixelsPerDefect;

        // Approximate repeatable measurement accuracy (RSS of subpixel + residual distortion)
        var subpxErr = pixelResMm * (camera.ColorType == ColorType.Color ? 0.4 : 0.3);
        var fovDiag = Math.Sqrt(fovXMm * fovXMm + (isLine ? 0 : fovYMm * fovYMm));
        var distResidual = (fovDiag / 2) * (lens.DistortionPct / 100) * 0.14;
        var estimatedMeasurementAccuracyMm = Math.Sqrt(subpxErr * subpxErr + distResidual * distResidual);

        var fNum = Clamp(input.FNumber, lens.MinFNumber, lens.MaxFNumber);
        var cocMm = (camera.PixelSizeUm * 2) / 1000;
        var dofMm = isTelecentric
            ? (2 * fNum * cocMm) / Math.Max(1e-6, magnification * magnification)
            : (2 * fNum * cocMm * (magnification + 1)) / Math.Max(1e-6, magnification * magnification);

        var wavelengthUm = Math.Max(0.365, (input.WavelengthNm == 0 ? 550 : input.WavelengthNm) / 1000);
        var airyDiskUm = 2.44 * wavelengthUm * fNum;
        var nyquistLpMm = 1000 / (2 * camera.PixelSizeUm);
        var totalStackHeightMm = effectiveWdMm + lens.LengthMm + camera.BodyLengthMm + extensionTubeMm;

        // Motion capability at current exposureUs
        var expSec = Math.Max(1, input.ExposureUs) / 1_000_000;
        var maxBlurPx = Math.Max(0.1, input.MaxMotionBlurPx == 0 ? 0.5 : input.MaxMotionBlurPx);
        var maxLineSpeedMmPerSec = (maxBlurPx * pixelResMm) / expSec;
        var actualBlurAtSpeedPx =
            input.LineSpeedMmPerSec > 0 ? (input.LineSpeedMmPerSec * expSec) / pixelResMm : 0;

        var illumination = Illumination.EvaluateRelativeIllumination(new IlluminationInput
        {
            ExposureUs = input.ExposureUs,
            FNumber = fNum,
            PixelSizeUm = camera.PixelSizeUm,
            UsePolarizer = input.UsePolarizer,
            UseBandpassFilter = input.UseBandpassFilter,
            StrobeEnabled = input.StrobeEnabled,
            LightDistanceMm = Math.Min(200, effectiveWdMm * 0.65),
            LightPowerW = 16,
            IsBacklight = false,
        });

        var warnings = new List<string>();
        if (!imageCircleOk)
        {
            warnings.Add($"暗角风险：镜头最大像圆 ({Raw(lens.MaxImageCircleMm)}mm) 小于相机靶面对角线 ({N(sensorDiagonalMm, 2)}mm)，图像四角将发黑");
        }
        if (extensionTubeMm > 0.3)
        {
            warnings.Add($"物距小于镜头最小对焦距离 ({Raw(lens.MinWorkingDistanceMm)}mm)，必须加装约 {N(extensionTubeMm, 1)}mm 微距接圈");
        }
        if (!isTelecentric && magnification > 0.3)
        {
            warnings.Add($"当前放大倍率 M={N(magnification, 3)}x 偏大，薄透镜公式忽略镜头主面间距，实际 WD 与 FOV 可能存在 10%~20% 偏差，请以镜头原厂参数表为准");
        }
        if (airyDiskUm > camera.PixelSizeUm * 2.2)
        {
            warnings.Add($"光圈 F{Raw(fNum)} 衍射艾里斑 ({N(airyDiskUm, 1)}µm) 超过 2.2 倍像元，图像已受衍射软化，建议开大光圈");
        }
        if (input.LineSpeedMmPerSec > 0 && camera.Shutter == ShutterType.Rolling)
        {
            warnings.Add("当前所选相机为卷帘快门，运动产线飞拍会产生果冻倾斜畸变");
        }
        if (actualBlurAtSpeedPx > maxBlurPx * 1.05)
        {
            warnings.Add($"在 {Raw(input.LineSpeedMmPerSec)}mm/s 速度下拖影达 {N(actualBlurAtSpeedPx, 2)}px（超标 {Raw(maxBlurPx)}px），需缩短曝光或降速");
        }
        if (illumination.Status != CheckStatus.Pass)
        {
            warnings.Add($"进光预警：{illumination.Summary}");
        }

        var formulas = new List<FormulaEntry>
        {
            new()
            {
                Id = "rev-mag",
                Name = "反推光学倍率 M",
                Expression = isTelecentric ? "M = M_fixed (双远心定倍率)" : "M = f / (WD - f)",
                Substituted = isTelecentric
                    ? $"{Raw(lens.Magnification ?? 0)}x"
                    : $"{Raw(lens.FocalLengthMm)} / ({N(effectiveWdMm, 0)} - {Raw(lens.FocalLengthMm)})",
                Result = $"{N(magnification, 4)}",
                Unit = "x",
                Basis = "基于高斯薄透镜成像关系 1/u + 1/v = 1/f 推导",
                Boundary = isTelecentric ? "仅在固定工作距离 ±2mm 内有效" : "M ≤ 0.3 常规中远距离精度高；大倍率微距需考虑厚透镜主面间距",
                BoundaryStatus = !isTelecentric && magnification > 0.3 ? CheckStatus.Warn : CheckStatus.Pass,
                BoundaryWarning = !isTelecentric && magnification > 0.3 ? "当前处于近距大倍率区，实测 FOV 请留足 15% 裕量" : null,
            },
            new()
            {
                Id = "rev-fov",
                Name = "实际可覆盖视野 FOV",
                Expression = "FOV = Sensor / M",
                Substituted = $"{Raw(camera.SensorWidthMm)}×{Raw(camera.SensorHeightMm)} / {N(magnification, 4)}",
                Result = isLine ? $"{N(fovXMm, 1)} (幅宽)" : $"{N(fovXMm, 1)} × {N(fovYMm, 1)}",
                Unit = "mm",
                Basis = "由相机有效芯片物理尺寸与光学倍率严格决定",
                Boundary = "前提：镜头像圆直径 ≥ 相机靶面对角线，否则边缘裁切/暗角",
                BoundaryStatus = imageCircleOk ? CheckStatus.Pass : CheckStatus.Fail,
                BoundaryWarning = imageCircleOk ? null : "当前像圆不足，边缘区域不可用",
            },
            new()
            {
                Id = "rev-res",
                Name = "单像素精度与最小可检缺陷",
                Expression = "Res = FOV_x / R_x ;  δ_min = Res × k",
                Substituted = $"{N(fovXMm, 1)} / {camera.ResolutionX} × {Raw(pixelsPerDefect)}px",
                Result = $"{N(pixelResMm, 4)} mm/px (可检 ≥{N(minDetectableDefectMm, 3)}mm)",
                Unit = "mm",
                Basis = $"按单缺陷至少覆盖 {Raw(pixelsPerDefect)} 像素作为稳定检出工程经验准则",
                Boundary = "要求实际图像对比度与 MTF 解析力达标，否则需提高至 4~5px 覆盖",
                BoundaryStatus = CheckStatus.Pass,
            },
            new()
            {
                Id = "rev-speed",
                Name = "当前曝光支持的最高产线速度",
                Expression = "v_max = (Blur_px · Res) / t_exp",
                Substituted = $"({Raw(maxBlurPx)} × {N(pixelResMm, 4)}) / ({Raw(input.ExposureUs)} × 10⁻⁶)",
                Result = $"{N(maxLineSpeedMmPerSec, 0)}",
                Unit = "mm/s",
                Basis = $"限制运动拖影 ≤ {Raw(maxBlurPx)}px 且不计频闪脉宽截断效应",
                Boundary = "仅对全局快门有效；若使用脉冲频闪，有效曝光由频闪脉宽决定",
                BoundaryStatus = camera.Shutter == ShutterType.Rolling && input.LineSpeedMmPerSec > 0 ? CheckStatus.Fail : CheckStatus.Pass,
                BoundaryWarning = camera.Shutter == ShutterType.Rolling && input.LineSpeedMmPerSec > 0
                    ? "卷帘快门不适用高速飞拍"
                    : null,
            },
        };

        return new ReverseCalcResult
        {
            Camera = camera,
            Lens = lens,
            EffectiveWdMm = Round(effectiveWdMm, 1),
            Magnification = Round(magnification, 4),
            FovXMm = Round(fovXMm, 1),
            FovYMm = Round(fovYMm, 1),
            PixelResMm = Round(pixelResMm, 5),
            MinDetectableDefectMm = Round(minDetectableDefectMm, 4),
            EstimatedMeasurementAccuracyMm = Round(estimatedMeasurementAccuracyMm, 4),
            DofMm = Round(dofMm, 2),
            AiryDiskUm = Round(airyDiskUm, 2),
            NyquistLpMm = Round(nyquistLpMm, 1),
            ExtensionTubeMm = Round(extensionTubeMm, 1),
            TotalStackHeightMm = Round(totalStackHeightMm, 1),
            ImageCircleOk = imageCircleOk,
            SensorDiagonalMm = sensorDiagonalMm,
            MaxLineSpeedMmPerSec = Round(maxLineSpeedMmPerSec, 0),
            ActualBlurAtSpeedPx = Round(actualBlurAtSpeedPx, 2),
            Illumination = illumination,
            Warnings = warnings,
            Formulas = formulas,
        };
    }
}

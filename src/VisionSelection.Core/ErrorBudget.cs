using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

/// <summary>Precision Measurement Error Budget (RSS synthesis) + Calibration Target Recommendation.</summary>
public static class ErrorBudget
{
    static readonly double[] StandardPitchesMm = [0.2, 0.5, 1, 1.5, 2, 2.5, 3, 4, 5, 7.5, 10, 15, 20, 25, 30, 50];

    public static MeasurementErrorBudget EvaluateMeasurementErrorBudget(
        Requirement req,
        CameraSpec camera,
        LensSpec lens,
        SolutionMetrics metrics,
        LightType primaryLightType)
    {
        var targetToleranceMm =
            req.MeasurementToleranceMm is > 0
                ? req.MeasurementToleranceMm.Value
                : Round(Math.Max(0.005, req.MinFeatureMm * 0.5), 4);

        var isTelecentric = lens.LensType == LensType.Telecentric;
        var isBacklight = primaryLightType == LightType.Backlight;

        // 1. Subpixel edge extraction & quantization repeatability
        var baseSubpx = isBacklight || isTelecentric ? 0.25 : 0.38;
        var colorPenalty = camera.ColorType == ColorType.Color ? 1.3 : 1.0;
        var subpixelErrMm = metrics.ActualPixelResMm * baseSubpx * colorPenalty;

        // 2. Residual optical distortion after checkerboard/circle-grid calibration (~12% residual)
        var fovDiagMm = Math.Sqrt(metrics.ActualFovXMm * metrics.ActualFovXMm + metrics.ActualFovYMm * metrics.ActualFovYMm);
        var rawDistortionEdgeMm = (fovDiagMm / 2) * (lens.DistortionPct / 100);
        var residualFactor = isTelecentric ? 0.1 : 0.14;
        var distortionResidualMm = rawDistortionEdgeMm * residualFactor;

        // 3. Perspective / magnification drift from workpiece height variation ΔH
        var perspectiveErrMm = isTelecentric
            ? req.WorkpieceHeightDiffMm * 0.00087
            : (req.WorkpieceHeightDiffMm * (fovDiagMm * 0.325)) / Math.Max(20, metrics.ActualWdMm);

        // 4. Defocus edge degradation when workpiece ΔH exceeds DoF
        var defocusErrMm =
            metrics.DofMm >= req.WorkpieceHeightDiffMm
                ? 0
                : metrics.ActualPixelResMm *
                  0.35 *
                  Math.Min(4, req.WorkpieceHeightDiffMm / Math.Max(0.05, metrics.DofMm) - 1);

        // 5. Mechanical fixture vibration / repeat positioning jitter
        var fixtureJitterMm = req.FixtureJitterMm is not null ? Math.Max(0, req.FixtureJitterMm.Value) : 0.005;

        var rawComponents = new List<ErrorBudgetComponent>
        {
            new()
            {
                Id = "err-subpixel",
                Name = "像素量化与亚像素重复性",
                ValueMm = Round(subpixelErrMm, 5),
                FormulaNote = $"{N(baseSubpx * colorPenalty, 2)} px × {N(metrics.ActualPixelResMm, 4)} mm/px",
            },
            new()
            {
                Id = "err-distortion",
                Name = "镜头畸变标定后残差",
                ValueMm = Round(distortionResidualMm, 5),
                FormulaNote = $"标称畸变 {Raw(lens.DistortionPct)}% 经标定补偿后按 {(int)Math.Round(residualFactor * 100)}% 残差计",
            },
            new()
            {
                Id = "err-perspective",
                Name = "高度差透视缩放误差",
                ValueMm = Round(perspectiveErrMm, 5),
                FormulaNote = isTelecentric
                    ? $"双远心镜头（残余远心度 ~0.05°）× ΔH {Raw(req.WorkpieceHeightDiffMm)}mm"
                    : $"非远心 FA 镜头 ΔH {Raw(req.WorkpieceHeightDiffMm)}mm 在 65% 半径视场透视偏移",
            },
            new()
            {
                Id = "err-defocus",
                Name = "超景深离焦边缘模糊",
                ValueMm = Round(defocusErrMm, 5),
                FormulaNote = defocusErrMm == 0
                    ? $"DoF ({N(metrics.DofMm, 2)}mm) ≥ ΔH ({Raw(req.WorkpieceHeightDiffMm)}mm)，无离焦附加误差"
                    : "ΔH 超出景深 DoF，边缘梯度退化附加误差",
            },
            new()
            {
                Id = "err-fixture",
                Name = "机构重复定位/微震动",
                ValueMm = Round(fixtureJitterMm, 5),
                FormulaNote = $"按工装定位重复性 ±{N(fixtureJitterMm, 4)}mm 计入误差链",
            },
        };

        var sumSq = rawComponents.Sum(c => c.ValueMm * c.ValueMm);
        var rssTotalErrorMm = Round(Math.Sqrt(sumSq), 5);
        var worstCaseErrorMm = Round(rawComponents.Sum(c => c.ValueMm), 5);

        var components = rawComponents.Select(c => c with
        {
            SharePct = sumSq > 0 ? Round(((c.ValueMm * c.ValueMm) / sumSq) * 100, 1) : 0,
        }).ToList();

        var safetyRatio = Round(targetToleranceMm / Math.Max(1e-6, rssTotalErrorMm), 2);
        var status = CheckStatus.Pass;
        var verdictLabel = "测量能力充裕 (Cpk 可达标)";
        if (safetyRatio < 1.0)
        {
            status = CheckStatus.Fail;
            verdictLabel = "综合误差超出公差";
        }
        else if (safetyRatio < 1.5)
        {
            status = CheckStatus.Warn;
            verdictLabel = "测量裕量偏紧 (临界)";
        }

        // Calibration Board Recommendation
        var activeW = Math.Max(5, Round(metrics.ActualFovXMm * 0.72, 1));
        var activeH = Math.Max(5, Round(metrics.ActualFovYMm * 0.72, 1));
        var idealPitchMm = metrics.ActualPixelResMm * 22; // ~22 px per grid cell for high subpixel corner accuracy
        var cellPitchMm = StandardPitchesMm.Aggregate((prev, curr) =>
            Math.Abs(curr - idealPitchMm) < Math.Abs(prev - idealPitchMm) ? curr : prev);
        var pixelsPerCell = Round(cellPitchMm / Math.Max(1e-5, metrics.ActualPixelResMm), 1);
        var gridCols = Math.Max(6, Math.Min(20, (int)Math.Floor(activeW / cellPitchMm)));
        var gridRows = Math.Max(5, Math.Min(16, (int)Math.Floor(activeH / cellPitchMm)));

        var patternType =
            req.Application == ApplicationType.Measurement && isTelecentric
                ? PatternType.CircleGrid
                : PatternType.Checkerboard;
        var patternLabel = patternType == PatternType.CircleGrid
            ? "高精度非对称实心圆点阵 (Halcon/OpenCV 亚像素质心)"
            : "高精度黑白棋盘格 (张正友角点标定)";

        var substrate = isBacklight
            ? "高透光石英/光学玻璃镀铬基板（支持底部背光透射标定）"
            : "氧化铝哑光陶瓷基板（无漫反射眩光、低热膨胀系数）";

        var accuracyGradeUm =
            metrics.ActualPixelResMm <= 0.015 ? 1 : metrics.ActualPixelResMm <= 0.04 ? 3 : 5;

        var calibrationBoard = new CalibrationBoardRecommendation
        {
            PatternType = patternType,
            PatternLabel = patternLabel,
            BoardActiveWidthMm = Round(gridCols * cellPitchMm, 1),
            BoardActiveHeightMm = Round(gridRows * cellPitchMm, 1),
            CellPitchMm = cellPitchMm,
            PixelsPerCell = pixelsPerCell,
            GridCols = gridCols,
            GridRows = gridRows,
            Substrate = substrate,
            AccuracyGradeUm = accuracyGradeUm,
            Notes =
            [
                $"标定区域覆盖约 70% 视场 ({N(gridCols * cellPitchMm, 1)}×{N(gridRows * cellPitchMm, 1)}mm)，保证边缘畸变充分拟合",
                $"单格间距 {Raw(cellPitchMm)}mm 对应约 {N(pixelsPerCell, 1)}px（推荐 15~30px 区间以提升角点/圆心亚像素精度）",
                $"制造精度建议选 ±{accuracyGradeUm}µm 级（优于系统单像素精度的 1/5）",
            ],
        };

        return new MeasurementErrorBudget
        {
            TargetToleranceMm = targetToleranceMm,
            RssTotalErrorMm = rssTotalErrorMm,
            WorstCaseErrorMm = worstCaseErrorMm,
            SafetyRatio = safetyRatio,
            Status = status,
            VerdictLabel = verdictLabel,
            Components = components,
            CalibrationBoard = calibrationBoard,
        };
    }
}

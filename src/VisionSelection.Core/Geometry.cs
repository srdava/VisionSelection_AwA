using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

/// <summary>
/// Platform-independent 2D side-profile optical schematic layout engine,
/// including incident/reflected lighting geometry rays and top-down FOV coverage layout.
/// </summary>
public static class Geometry
{
    public static OpticalDiagramLayout ComputeOpticalDiagramLayout(
        Requirement req,
        CandidateEvaluation solution,
        LightingRecommendation lightingRec,
        double viewWidth = 640,
        double viewHeight = 400)
    {
        const double padTop = 34;
        const double padBottom = 48;
        const double padSide = 90;
        var centerX = viewWidth * 0.48;

        var camLen = solution.Camera.BodyLengthMm;
        var lensLen = solution.Lens.LengthMm + solution.Metrics.ExtensionTubeMm;
        var wd = Math.Max(20, solution.Metrics.ActualWdMm);
        var wpHeight = Math.Max(4, req.WorkpieceHeightDiffMm);
        var totalStack = camLen + lensLen + wd;
        var maxRefHeight = req.MaxInstallHeightMm > 0 ? Math.Max(totalStack, req.MaxInstallHeightMm) : totalStack;

        var fovWidth = Math.Max(10, solution.Metrics.ActualFovXMm);
        var lightSpan = Math.Max(fovWidth * 0.7, Math.Min(fovWidth * 1.4, solution.Light.SizeMm));
        var maxRefWidth = Math.Max(Math.Max(fovWidth * 1.25, lightSpan * 1.15), 120);

        var usableH = Math.Max(160, viewHeight - padTop - padBottom - 26);
        var usableW = Math.Max(180, viewWidth - padSide * 2);

        var scaleY = usableH / Math.Max(80, maxRefHeight + wpHeight);
        var scaleX = usableW / Math.Max(40, maxRefWidth);
        var scalePxPerMm = Math.Min(scaleY, scaleX);

        var focalPlaneY = viewHeight - padBottom - Math.Max(18, wpHeight * scalePxPerMm * 0.5);

        var wdPx = Math.Max(54, wd * scalePxPerMm);
        var lensPx = Clamp(lensLen * scalePxPerMm, 26, 120);
        var camPx = Clamp(camLen * scalePxPerMm, 28, 66);

        var lensBottomY = focalPlaneY - wdPx;
        var lensTopY = lensBottomY - lensPx;
        var camTopY = lensTopY - camPx;

        var camW = Clamp(44, 34, 58);
        var lensW = solution.Lens.LensType == LensType.Telecentric ? Clamp(36, 28, 48) : Clamp(28, 22, 38);

        var cameraRect = new DiagramRect
        {
            X = Round(centerX - camW / 2, 1),
            Y = Round(camTopY, 1),
            Width = camW,
            Height = Round(camPx, 1),
        };

        var lensRect = new DiagramRect
        {
            X = Round(centerX - lensW / 2, 1),
            Y = Round(lensTopY, 1),
            Width = lensW,
            Height = Round(lensPx, 1),
        };

        var fovPx = Clamp(fovWidth * scalePxPerMm, 52, usableW);
        var wpW = Clamp(req.WorkpieceLengthMm * scalePxPerMm, 36, fovPx * 0.96);
        var wpHPx = Clamp(Math.Max(10, req.WorkpieceHeightDiffMm * scalePxPerMm), 10, 42);

        var workpieceRect = new DiagramRect
        {
            X = Round(centerX - wpW / 2, 1),
            Y = Round(focalPlaneY, 1),
            Width = Round(wpW, 1),
            Height = Round(wpHPx, 1),
        };

        var dofHalfPx = Clamp((solution.Metrics.DofMm * scalePxPerMm) / 2, 4, wdPx * 0.45);
        var dofBandRect = new DiagramRect
        {
            X = Round(centerX - fovPx / 2 - 12, 1),
            Y = Round(focalPlaneY - dofHalfPx, 1),
            Width = Round(fovPx + 24, 1),
            Height = Round(dofHalfPx * 2, 1),
        };

        var fovConePoints = new List<DiagramPoint>
        {
            new(Round(centerX - lensW * 0.36, 1), Round(lensBottomY, 1)),
            new(Round(centerX + lensW * 0.36, 1), Round(lensBottomY, 1)),
            new(Round(centerX + fovPx / 2, 1), Round(focalPlaneY, 1)),
            new(Round(centerX - fovPx / 2, 1), Round(focalPlaneY, 1)),
        };

        // Light position & illustrative optical ray paths (honors manual custom lighting immediately)
        var effectiveLightSizeMm =
            lightingRec.Mode == LightingMode.Manual ? lightingRec.RecommendedLightSizeMm : solution.Light.SizeMm;
        var lightW = Clamp(effectiveLightSizeMm * scalePxPerMm, 48, Math.Min(usableW, fovPx * 1.28));
        var lightRect = new DiagramRect { X = 0, Y = 0, Width = Round(lightW, 1), Height = 14 };
        var lightType = lightingRec.Mode == LightingMode.Manual ? lightingRec.PrimaryType : solution.Light.LightType;
        var lightRayPaths = new List<LightRayPath>();

        if (lightType == LightType.Backlight)
        {
            lightRect = new DiagramRect
            {
                X = Round(centerX - lightW / 2, 1),
                Y = Round(focalPlaneY + wpHPx + 4, 1),
                Width = Round(lightW, 1),
                Height = 12,
            };
            foreach (var frac in new[] { -0.38, -0.2, 0.2, 0.38 })
            {
                var rx = Round(centerX + lightW * frac, 1);
                lightRayPaths.Add(new LightRayPath
                {
                    From = new DiagramPoint(rx, lightRect.Y),
                    To = new DiagramPoint(rx, Round(focalPlaneY - 14, 1)),
                });
            }
        }
        else if (lightType == LightType.Dome)
        {
            var domeH = Clamp(lightW * 0.38, 22, Math.Max(24, wdPx * 0.45));
            lightRect = new DiagramRect
            {
                X = Round(centerX - lightW / 2, 1),
                Y = Round(focalPlaneY - domeH - 10, 1),
                Width = Round(lightW, 1),
                Height = Round(domeH, 1),
            };
            foreach (var frac in new[] { -0.36, -0.18, 0.18, 0.36 })
            {
                lightRayPaths.Add(new LightRayPath
                {
                    From = new DiagramPoint(
                        Round(centerX + lightW * frac, 1),
                        Round(lightRect.Y + domeH * (Math.Abs(frac) > 0.25 ? 0.55 : 0.2), 1)),
                    To = new DiagramPoint(Round(centerX + wpW * frac * 0.5, 1), Round(focalPlaneY, 1)),
                    Dashed = true,
                });
            }
        }
        else if (lightType == LightType.Coaxial)
        {
            var coaxSize = Clamp(38, 30, 50);
            lightRect = new DiagramRect
            {
                X = Round(centerX - coaxSize / 2, 1),
                Y = Round(lensBottomY + Math.Min(28, wdPx * 0.25), 1),
                Width = coaxSize,
                Height = coaxSize * 0.72,
            };
            var midY = Round(lightRect.Y + lightRect.Height / 2, 1);
            lightRayPaths.Add(new LightRayPath
            {
                From = new DiagramPoint(Round(lightRect.X + lightRect.Width + 12, 1), midY),
                To = new DiagramPoint(Round(centerX, 1), midY),
                ReflectedTo = new DiagramPoint(Round(centerX, 1), Round(focalPlaneY, 1)),
            });
        }
        else
        {
            var lightOffsetFromObj = Clamp(
                lightingRec.RecommendedLightHeightMm * scalePxPerMm,
                16,
                Math.Max(20, wdPx - 16));
            lightRect = new DiagramRect
            {
                X = Round(centerX - lightW / 2, 1),
                Y = Round(focalPlaneY - lightOffsetFromObj - 12, 1),
                Width = Round(lightW, 1),
                Height = 12,
            };
            var leftSrc = new DiagramPoint(Round(lightRect.X + 10, 1), Round(lightRect.Y + lightRect.Height, 1));
            var rightSrc = new DiagramPoint(Round(lightRect.X + lightRect.Width - 10, 1), Round(lightRect.Y + lightRect.Height, 1));
            var hitLeft = new DiagramPoint(Round(centerX - wpW * 0.16, 1), Round(focalPlaneY, 1));
            var hitRight = new DiagramPoint(Round(centerX + wpW * 0.16, 1), Round(focalPlaneY, 1));

            if (lightType == LightType.RingLow)
            {
                // Darkfield: low grazing angle specular reflection misses lens!
                lightRayPaths.Add(new LightRayPath
                {
                    From = leftSrc,
                    To = hitLeft,
                    ReflectedTo = new DiagramPoint(Round(centerX + lightW * 0.55, 1), Round(lightRect.Y, 1)),
                    Dashed = true,
                });
                lightRayPaths.Add(new LightRayPath
                {
                    From = rightSrc,
                    To = hitRight,
                    ReflectedTo = new DiagramPoint(Round(centerX - lightW * 0.55, 1), Round(lightRect.Y, 1)),
                    Dashed = true,
                });
            }
            else
            {
                // Brightfield / Bar / Line: angled illumination onto workpiece
                lightRayPaths.Add(new LightRayPath { From = leftSrc, To = hitLeft, Dashed = true });
                lightRayPaths.Add(new LightRayPath { From = rightSrc, To = hitRight, Dashed = true });
            }
        }

        var maxHeightLineY =
            req.MaxInstallHeightMm > 0
                ? Round(focalPlaneY - req.MaxInstallHeightMm * scalePxPerMm, 1)
                : (double?)null;

        var heightExceeded =
            req.MaxInstallHeightMm > 0 &&
            solution.Metrics.TotalStackHeightMm > req.MaxInstallHeightMm * 1.02;
        var dofExceeded = solution.Metrics.DofMm < req.WorkpieceHeightDiffMm;

        return new OpticalDiagramLayout
        {
            ViewWidth = viewWidth,
            ViewHeight = viewHeight,
            CenterX = Round(centerX, 1),
            ScalePxPerMm = Round(scalePxPerMm, 4),
            CameraRect = cameraRect,
            LensRect = lensRect,
            LightRect = lightRect,
            LightType = lightType,
            WorkpieceRect = workpieceRect,
            DofBandRect = dofBandRect,
            FocalPlaneY = Round(focalPlaneY, 1),
            FovConePoints = fovConePoints,
            MaxHeightLineY = maxHeightLineY,
            HeightExceeded = heightExceeded,
            DofExceeded = dofExceeded,
            LightRayPaths = lightRayPaths,
            Annotations = new OpticalDiagramAnnotations
            {
                WdStartY = Round(lensBottomY, 1),
                WdEndY = Round(focalPlaneY, 1),
                WdLabel = $"WD {N(wd, 0)}mm",
                FovStartX = Round(centerX - fovPx / 2, 1),
                FovEndX = Round(centerX + fovPx / 2, 1),
                FovY = Round(focalPlaneY + wpHPx + (lightType == LightType.Backlight ? 28 : 16), 1),
                FovLabel = $"FOV {N(fovWidth, 1)}mm",
                StackStartY = Round(camTopY, 1),
                StackEndY = Round(focalPlaneY, 1),
                StackLabel = $"总高 {N(totalStack, 0)}mm",
                DofLabel = $"DoF ±{N(solution.Metrics.DofMm / 2, 2)}mm",
                LightHeightLabel = lightType == LightType.Backlight
                    ? "底部背光"
                    : $"光源距工件 ~{Raw(lightingRec.RecommendedLightHeightMm)}mm",
            },
        };
    }

    /// <summary>Top-Down FOV Coverage &amp; Multi-Camera Overlap Geometry Engine.</summary>
    public static TopViewDiagramLayout ComputeTopViewDiagramLayout(
        Requirement req,
        OpticalCalculation calc,
        CandidateEvaluation solution,
        double viewWidth = 640,
        double viewHeight = 360)
    {
        const double padX = 72;
        const double padY = 56;
        var camCount = solution.CameraCount;
        var singleFovX = solution.Metrics.ActualFovXMm;
        var singleFovY = solution.Metrics.ActualFovYMm;
        var overlapMm = camCount > 1 ? Round(singleFovX * 0.08, 1) : 0;

        var totalActualX = camCount > 1 ? singleFovX * camCount - overlapMm * (camCount - 1) : singleFovX;
        var totalActualY = singleFovY;

        var maxSpanX = Math.Max(Math.Max(totalActualX, calc.FovXMm), Math.Max(req.WorkpieceLengthMm, 10));
        var maxSpanY = Math.Max(Math.Max(totalActualY, calc.FovYMm), Math.Max(req.WorkpieceWidthMm, 10));

        var usableW = Math.Max(180, viewWidth - padX * 2);
        var usableH = Math.Max(140, viewHeight - padY * 2);
        var scalePxPerMm = Math.Min(usableW / maxSpanX, usableH / maxSpanY);

        var cx = viewWidth / 2;
        var cy = viewHeight / 2;

        var cameraFovRects = new List<CameraFovRect>();
        var overlapRects = new List<DiagramRect>();

        var totalActualW = totalActualX * scalePxPerMm;
        var actualH = totalActualY * scalePxPerMm;
        var singleW = singleFovX * scalePxPerMm;
        var overlapW = overlapMm * scalePxPerMm;
        var startX = cx - totalActualW / 2;
        var topY = cy - actualH / 2;

        for (var i = 0; i < camCount; i++)
        {
            var x = startX + i * (singleW - overlapW);
            cameraFovRects.Add(new CameraFovRect
            {
                X = Round(x, 1),
                Y = Round(topY, 1),
                Width = Round(singleW, 1),
                Height = Round(actualH, 1),
                Label = camCount > 1
                    ? $"CAM {i + 1} ({N(singleFovX, 1)}×{N(singleFovY, 1)})"
                    : $"实际视场 ({N(singleFovX, 1)}×{N(singleFovY, 1)}mm)",
            });
            if (i > 0 && overlapW > 1)
            {
                overlapRects.Add(new DiagramRect
                {
                    X = Round(x, 1),
                    Y = Round(topY, 1),
                    Width = Round(overlapW, 1),
                    Height = Round(actualH, 1),
                });
            }
        }

        var reqW = calc.FovXMm * scalePxPerMm;
        var reqH = calc.FovYMm * scalePxPerMm;
        var requiredFovRect = new DiagramRect
        {
            X = Round(cx - reqW / 2, 1),
            Y = Round(cy - reqH / 2, 1),
            Width = Round(reqW, 1),
            Height = Round(reqH, 1),
        };

        var wpW = req.WorkpieceLengthMm * scalePxPerMm;
        var wpH = req.WorkpieceWidthMm * scalePxPerMm;
        var workpieceRect = new DiagramRect
        {
            X = Round(cx - wpW / 2, 1),
            Y = Round(cy - wpH / 2, 1),
            Width = Round(wpW, 1),
            Height = Round(wpH, 1),
        };

        return new TopViewDiagramLayout
        {
            ViewWidth = viewWidth,
            ViewHeight = viewHeight,
            ScalePxPerMm = Round(scalePxPerMm, 4),
            CameraFovRects = cameraFovRects,
            OverlapRects = overlapRects,
            RequiredFovRect = requiredFovRect,
            WorkpieceRect = workpieceRect,
            FovUtilizationPct = solution.Metrics.FovUtilizationPct,
            CameraCount = camCount,
            OverlapMm = overlapMm,
            Annotations = new TopViewAnnotations
            {
                ActualFovLabel = $"实际总视场 {N(totalActualX, 1)} × {N(totalActualY, 1)} mm",
                RequiredFovLabel = $"设计需求视野 {N(calc.FovXMm, 1)} × {N(calc.FovYMm, 1)} mm (含余量)",
                WorkpieceLabel = $"物理工件 {Raw(req.WorkpieceLengthMm)} × {Raw(req.WorkpieceWidthMm)} mm",
                UtilizationLabel = $"靶面有效利用率 {N(solution.Metrics.FovUtilizationPct, 1)}%",
            },
        };
    }
}

using System.Text;

namespace VisionSelection.App;

public sealed record SvgPanel(string Svg, List<Node> Labels, double Width, double Height)
{
    public Div Build(string extra = "") => Ui.SvgFrame(Svg, Width, Height, Labels, extra);
}

/// <summary>程序化 SVG 矢量图（2D 光路侧视 / 俯视 FOV / WD-FOV 曲线 / 光圈权衡曲线）。</summary>
public static class Charts
{
    static string C(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    // =========================================================================
    // 1. 侧视光路剖面（WD / 景深 / 打光入射反射光线）
    // =========================================================================
    public static SvgPanel SideOptical(Requirement req, CandidateEvaluation sol, LightingRecommendation lighting, Skin sk, bool showRays = true)
    {
        const double W = 680, H = 380;
        var layout = Geometry.ComputeOpticalDiagramLayout(req, sol, lighting, W, H);
        var labels = new List<Node>();
        var sb = new StringBuilder();

        var lightHex = (lighting.Mode == LightingMode.Manual ? lighting.Color : sol.Light.Color) switch
        {
            LightColor.Red => "#ef4444",
            LightColor.Blue => "#3b82f6",
            LightColor.Green => "#10b981",
            LightColor.White => "#f59e0b",
            LightColor.Ir => "#a855f7",
            LightColor.Uv => "#8b5cf6",
            _ => "#f59e0b",
        };
        var beam = sk.Accent;
        var dimXRight = Math.Min(layout.ViewWidth - 100, layout.Annotations.FovEndX + 38);
        var dimXLeft = Math.Max(112, layout.Annotations.FovStartX - 38);

        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {C(W)} {C(H)}\" width=\"{C(W)}\" height=\"{C(H)}\">");
        sb.Append("<defs>");
        sb.Append($"<linearGradient id=\"fovBeamGrad\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0%\" stop-color=\"{beam}\" stop-opacity=\"0.20\"/><stop offset=\"100%\" stop-color=\"{beam}\" stop-opacity=\"0.05\"/></linearGradient>");
        sb.Append($"<pattern id=\"wpHatch\" width=\"6\" height=\"6\" patternUnits=\"userSpaceOnUse\" patternTransform=\"rotate(45)\"><line x1=\"0\" y1=\"0\" x2=\"0\" y2=\"6\" stroke=\"{sk.Muted}\" stroke-width=\"1\" stroke-opacity=\"0.45\"/></pattern>");
        sb.Append("</defs>");

        // Optical axis centerline
        sb.Append($"<line x1=\"{C(layout.CenterX)}\" y1=\"14\" x2=\"{C(layout.CenterX)}\" y2=\"{C(H - 16)}\" stroke=\"{sk.Muted}\" stroke-width=\"1\" stroke-dasharray=\"4 4\" opacity=\"0.4\"/>");

        // Max install height ceiling line
        if (layout.MaxHeightLineY is double maxY && maxY > 10)
        {
            var exceedColor = layout.HeightExceeded ? "#e11d48" : sk.Secondary;
            sb.Append($"<line x1=\"28\" y1=\"{C(maxY)}\" x2=\"{C(W - 28)}\" y2=\"{C(maxY)}\" stroke=\"{exceedColor}\" stroke-width=\"{(layout.HeightExceeded ? "1.6" : "1")}\" stroke-dasharray=\"6 4\"/>");
            labels.Add(Ui.Lbl(34, maxY - 8, $"机台安装限高 {Format.N(req.MaxInstallHeightMm, 0)}mm {(layout.HeightExceeded ? "（已超限）" : "")}", layout.HeightExceeded ? "#e11d48" : sk.Muted, 10, "left", 500));
        }

        // FOV optical cone
        var cone = string.Join(" ", layout.FovConePoints.Select(p => $"{C(p.X)},{C(p.Y)}"));
        var coneDash = sol.Lens.LensType == LensType.Telecentric ? "" : " stroke-dasharray=\"4 2\"";
        sb.Append($"<polygon points=\"{cone}\" fill=\"url(#fovBeamGrad)\" stroke=\"{beam}\" stroke-width=\"1.3\"{coneDash}/>");

        // Physical incident & reflected lighting ray geometry
        if (showRays)
        {
            foreach (var ray in layout.LightRayPaths)
            {
                var dash = ray.Dashed == true ? " stroke-dasharray=\"4 2\"" : "";
                sb.Append($"<line x1=\"{C(ray.From.X)}\" y1=\"{C(ray.From.Y)}\" x2=\"{C(ray.To.X)}\" y2=\"{C(ray.To.Y)}\" stroke=\"{lightHex}\" stroke-width=\"1.3\" opacity=\"0.85\"{dash}/>");
                if (ray.ReflectedTo is DiagramPoint r)
                {
                    sb.Append($"<line x1=\"{C(ray.To.X)}\" y1=\"{C(ray.To.Y)}\" x2=\"{C(r.X)}\" y2=\"{C(r.Y)}\" stroke=\"{lightHex}\" stroke-width=\"1.1\" stroke-dasharray=\"2 3\" opacity=\"0.6\"/>");
                }
            }
        }

        // DoF band
        var dofFill = layout.DofExceeded ? "#e11d48" : "#10b981";
        var dofBand = layout.DofBandRect;
        sb.Append($"<rect x=\"{C(dofBand.X)}\" y=\"{C(dofBand.Y)}\" width=\"{C(dofBand.Width)}\" height=\"{C(dofBand.Height)}\" fill=\"{dofFill}\" fill-opacity=\"0.12\" stroke=\"{dofFill}\" stroke-width=\"1\" stroke-dasharray=\"3 2\"/>");
        sb.Append($"<line x1=\"{C(dofBand.X + dofBand.Width)}\" y1=\"{C(layout.FocalPlaneY)}\" x2=\"{C(dimXRight + 44)}\" y2=\"{C(layout.FocalPlaneY)}\" stroke=\"{dofFill}\" stroke-width=\"0.9\" stroke-dasharray=\"2 2\"/>");
        labels.Add(Ui.Lbl(dimXRight + 48, layout.FocalPlaneY, layout.Annotations.DofLabel, layout.DofExceeded ? "#e11d48" : "#059669", 10, "left", 600));

        // Focal plane
        sb.Append($"<line x1=\"{C(layout.Annotations.FovStartX - 18)}\" y1=\"{C(layout.FocalPlaneY)}\" x2=\"{C(layout.Annotations.FovEndX + 18)}\" y2=\"{C(layout.FocalPlaneY)}\" stroke=\"{beam}\" stroke-width=\"1.2\"/>");

        // Workpiece body
        var wp = layout.WorkpieceRect;
        sb.Append($"<rect x=\"{C(wp.X)}\" y=\"{C(wp.Y)}\" width=\"{C(wp.Width)}\" height=\"{C(wp.Height)}\" rx=\"2\" fill=\"url(#wpHatch)\" stroke=\"{sk.Fg}\" stroke-width=\"1.4\"/>");
        var wpMidY = wp.Y + wp.Height / 2;
        sb.Append($"<line x1=\"{C(wp.X)}\" y1=\"{C(wpMidY)}\" x2=\"{C(dimXLeft - 8)}\" y2=\"{C(wpMidY)}\" stroke=\"{sk.Muted}\" stroke-width=\"0.8\" stroke-dasharray=\"2 2\"/>");
        labels.Add(Ui.Lbl(dimXLeft - 12, wpMidY, $"工件 {Format.Raw(req.WorkpieceLengthMm)}mm · ΔH {Format.Raw(req.WorkpieceHeightDiffMm)}mm", sk.Fg, 10, "right", 600));

        // Light module
        var lr = layout.LightRect;
        switch (layout.LightType)
        {
            case LightType.Dome:
                sb.Append($"<path d=\"M {C(lr.X)} {C(lr.Y + lr.Height)} A {C(lr.Width / 2)} {C(lr.Height)} 0 0 1 {C(lr.X + lr.Width)} {C(lr.Y + lr.Height)}\" fill=\"none\" stroke=\"{lightHex}\" stroke-width=\"5\" stroke-linecap=\"round\"/>");
                break;
            case LightType.Bar:
                sb.Append($"<rect x=\"{C(lr.X)}\" y=\"{C(lr.Y)}\" width=\"18\" height=\"10\" rx=\"2\" fill=\"{lightHex}\" transform=\"rotate(24 {C(lr.X + 9)} {C(lr.Y + 5)})\"/>");
                sb.Append($"<rect x=\"{C(lr.X + lr.Width - 18)}\" y=\"{C(lr.Y)}\" width=\"18\" height=\"10\" rx=\"2\" fill=\"{lightHex}\" transform=\"rotate(-24 {C(lr.X + lr.Width - 9)} {C(lr.Y + 5)})\"/>");
                break;
            case LightType.Coaxial:
                sb.Append($"<rect x=\"{C(lr.X)}\" y=\"{C(lr.Y)}\" width=\"{C(lr.Width)}\" height=\"{C(lr.Height)}\" rx=\"2\" fill=\"{sk.Surface}\" stroke=\"{lightHex}\" stroke-width=\"1.6\"/>");
                sb.Append($"<line x1=\"{C(lr.X + 4)}\" y1=\"{C(lr.Y + lr.Height - 4)}\" x2=\"{C(lr.X + lr.Width - 4)}\" y2=\"{C(lr.Y + 4)}\" stroke=\"{lightHex}\" stroke-width=\"1.5\" stroke-dasharray=\"3 2\"/>");
                sb.Append($"<rect x=\"{C(lr.X + lr.Width + 2)}\" y=\"{C(lr.Y + lr.Height * 0.25)}\" width=\"14\" height=\"{C(lr.Height * 0.5)}\" rx=\"2\" fill=\"{lightHex}\"/>");
                break;
            default:
                sb.Append($"<rect x=\"{C(lr.X)}\" y=\"{C(lr.Y)}\" width=\"{C(lr.Width)}\" height=\"{C(lr.Height)}\" rx=\"3\" fill=\"{lightHex}\" fill-opacity=\"0.24\" stroke=\"{lightHex}\" stroke-width=\"1.8\"/>");
                break;
        }
        labels.Add(Ui.Lbl(lr.X + lr.Width + 12, lr.Y + lr.Height / 2, $"{lighting.PrimaryLabel} ({layout.Annotations.LightHeightLabel})", lightHex, 10, "left", 600));

        // Lens body
        var lensR = layout.LensRect;
        sb.Append($"<rect x=\"{C(lensR.X)}\" y=\"{C(lensR.Y)}\" width=\"{C(lensR.Width)}\" height=\"{C(lensR.Height)}\" rx=\"2\" fill=\"{sk.Subtle}\" stroke=\"{sk.Fg}\" stroke-width=\"1.4\"/>");
        var lensText = sol.Lens.LensType == LensType.Telecentric
            ? $"{sol.Lens.Model} ({Format.Raw(sol.Lens.Magnification ?? 0)}x 远心)"
            : $"{sol.Lens.Model} (f={Format.Raw(sol.Lens.FocalLengthMm)}mm)";
        labels.Add(Ui.Lbl(lensR.X + lensR.Width + 8, lensR.Y + lensR.Height / 2, lensText, sk.Secondary, 10, "left"));

        // Camera body
        var camR = layout.CameraRect;
        sb.Append($"<rect x=\"{C(camR.X)}\" y=\"{C(camR.Y)}\" width=\"{C(camR.Width)}\" height=\"{C(camR.Height)}\" rx=\"3\" fill=\"#1e293b\" stroke=\"{beam}\" stroke-width=\"1.5\"/>");
        labels.Add(Ui.Lbl(layout.CenterX, camR.Y + camR.Height / 2, sol.CameraCount > 1 ? $"CAM×{sol.CameraCount}" : "CAM", "#f8fafc", 9.5, "center", 600));
        labels.Add(Ui.Lbl(camR.X + camR.Width + 8, camR.Y + camR.Height / 2, $"{sol.Camera.Model} ({sol.Camera.SensorFormatLabel})", sk.Fg, 10, "left", 600));

        // Dimension: WD
        sb.Append($"<line x1=\"{C(dimXRight)}\" y1=\"{C(layout.Annotations.WdStartY)}\" x2=\"{C(dimXRight)}\" y2=\"{C(layout.Annotations.WdEndY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
        sb.Append($"<line x1=\"{C(dimXRight - 4)}\" y1=\"{C(layout.Annotations.WdStartY)}\" x2=\"{C(dimXRight + 4)}\" y2=\"{C(layout.Annotations.WdStartY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
        sb.Append($"<line x1=\"{C(dimXRight - 4)}\" y1=\"{C(layout.Annotations.WdEndY)}\" x2=\"{C(dimXRight + 4)}\" y2=\"{C(layout.Annotations.WdEndY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
        labels.Add(Ui.Lbl(dimXRight + 7, (layout.Annotations.WdStartY + layout.Annotations.WdEndY) / 2, layout.Annotations.WdLabel, sk.Accent, 10.5, "left", 600));

        // Dimension: Total Stack Height (left side)
        sb.Append($"<line x1=\"{C(dimXLeft)}\" y1=\"{C(layout.Annotations.StackStartY)}\" x2=\"{C(dimXLeft)}\" y2=\"{C(layout.Annotations.StackEndY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
        sb.Append($"<line x1=\"{C(dimXLeft - 4)}\" y1=\"{C(layout.Annotations.StackStartY)}\" x2=\"{C(dimXLeft + 4)}\" y2=\"{C(layout.Annotations.StackStartY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
        sb.Append($"<line x1=\"{C(dimXLeft - 4)}\" y1=\"{C(layout.Annotations.StackEndY)}\" x2=\"{C(dimXLeft + 4)}\" y2=\"{C(layout.Annotations.StackEndY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
        labels.Add(Ui.Lbl(dimXLeft - 7, (layout.Annotations.StackStartY + layout.Annotations.StackEndY) / 2 - 6, layout.Annotations.StackLabel, sk.Fg, 10, "right", 600));
        labels.Add(Ui.Lbl(dimXLeft - 7, (layout.Annotations.StackStartY + layout.Annotations.StackEndY) / 2 + 8, $"WD {Format.N(sol.Metrics.ActualWdMm, 0)}mm", sk.Secondary, 10, "right"));

        // Dimension: FOV
        var fovY = layout.Annotations.FovY;
        sb.Append($"<line x1=\"{C(layout.Annotations.FovStartX)}\" y1=\"{C(fovY)}\" x2=\"{C(layout.Annotations.FovEndX)}\" y2=\"{C(fovY)}\" stroke=\"{beam}\" stroke-width=\"1.1\"/>");
        sb.Append($"<line x1=\"{C(layout.Annotations.FovStartX)}\" y1=\"{C(fovY - 5)}\" x2=\"{C(layout.Annotations.FovStartX)}\" y2=\"{C(fovY + 5)}\" stroke=\"{beam}\" stroke-width=\"1.1\"/>");
        sb.Append($"<line x1=\"{C(layout.Annotations.FovEndX)}\" y1=\"{C(fovY - 5)}\" x2=\"{C(layout.Annotations.FovEndX)}\" y2=\"{C(fovY + 5)}\" stroke=\"{beam}\" stroke-width=\"1.1\"/>");
        labels.Add(Ui.Lbl(layout.CenterX, fovY + 12, layout.Annotations.FovLabel, sk.Accent, 10.5, "center", 600));

        // Sensor plane ticks & image circle note on camera top
        labels.Add(Ui.Lbl(18, 16, $"像面 → 工件  缩放 1:{Format.N(1 / Math.Max(1e-6, layout.ScalePxPerMm), 1)} mm/px", sk.Muted, 9.5, "left"));

        sb.Append("</svg>");
        return new SvgPanel(sb.ToString(), labels, W, H);
    }

    // =========================================================================
    // 2. 俯视 FOV 覆盖与多相机拼接
    // =========================================================================
    public static SvgPanel TopView(Requirement req, OpticalCalculation calc, CandidateEvaluation sol, Skin sk)
    {
        const double W = 640, H = 350;
        var layout = Geometry.ComputeTopViewDiagramLayout(req, calc, sol, W, H);
        var labels = new List<Node>();
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {C(W)} {C(H)}\" width=\"{C(W)}\" height=\"{C(H)}\">");

        // Required FOV (with margin)
        var reqRect = layout.RequiredFovRect;
        sb.Append($"<rect x=\"{C(reqRect.X)}\" y=\"{C(reqRect.Y)}\" width=\"{C(reqRect.Width)}\" height=\"{C(reqRect.Height)}\" fill=\"none\" stroke=\"{sk.Secondary}\" stroke-width=\"1.2\" stroke-dasharray=\"6 4\" rx=\"2\"/>");

        // Actual camera FOV rects
        foreach (var r in layout.CameraFovRects)
        {
            sb.Append($"<rect x=\"{C(r.X)}\" y=\"{C(r.Y)}\" width=\"{C(r.Width)}\" height=\"{C(r.Height)}\" fill=\"{sk.Accent}\" fill-opacity=\"0.08\" stroke=\"{sk.Accent}\" stroke-width=\"1.4\" rx=\"2\"/>");
        }
        // Overlap zones
        foreach (var o in layout.OverlapRects)
        {
            sb.Append($"<rect x=\"{C(o.X)}\" y=\"{C(o.Y)}\" width=\"{C(o.Width)}\" height=\"{C(o.Height)}\" fill=\"#f59e0b\" fill-opacity=\"0.20\" stroke=\"#f59e0b\" stroke-width=\"1\" stroke-dasharray=\"3 2\"/>");
        }

        // Workpiece
        var wp = layout.WorkpieceRect;
        sb.Append($"<rect x=\"{C(wp.X)}\" y=\"{C(wp.Y)}\" width=\"{C(wp.Width)}\" height=\"{C(wp.Height)}\" fill=\"{sk.Fg}\" fill-opacity=\"0.06\" stroke=\"{sk.Fg}\" stroke-width=\"1.3\" rx=\"2\"/>");

        // Labels
        labels.Add(Ui.Lbl(layout.ViewWidth / 2, 20, layout.Annotations.RequiredFovLabel, sk.Secondary, 11, "center", 600));
        labels.Add(Ui.Lbl(layout.ViewWidth / 2, 36, $"设计需求视野（含余量）· 实际总视场 {Format.N(sol.Metrics.ActualFovXMm * (sol.CameraCount > 1 ? sol.CameraCount / 1.08 : 1), 1)}×{Format.N(sol.Metrics.ActualFovYMm, 1)}mm", sk.Muted, 10));

        foreach (var r in layout.CameraFovRects)
        {
            labels.Add(Ui.Lbl(r.X + r.Width / 2, r.Y + 14, r.Label, sk.Accent, 10, "center", 600));
            labels.Add(Ui.Lbl(r.X + r.Width / 2, r.Y + r.Height - 13, $"利用率 {Format.N(layout.FovUtilizationPct, 1)}%", sk.Muted, 10));
        }
        labels.Add(Ui.Lbl(wp.X + wp.Width / 2, wp.Y + wp.Height / 2, layout.Annotations.WorkpieceLabel, sk.Fg, 11, "center", 600));

        // Bottom legend
        var legend = $"{layout.Annotations.ActualFovLabel} ｜ {layout.Annotations.UtilizationLabel}{(layout.CameraCount > 1 ? $" ｜ {layout.CameraCount}台拼接" : "")}";
        labels.Add(Ui.Lbl(W / 2, H - 14, legend, sk.Secondary, 10.5, "center", 500));

        // Legend markers top-left
        sb.Append($"<rect x=\"16\" y=\"52\" width=\"14\" height=\"10\" fill=\"{sk.Accent}\" fill-opacity=\"0.10\" stroke=\"{sk.Accent}\" stroke-width=\"1.2\"/>");
        labels.Add(Ui.Lbl(36, 57, "实际视场", sk.Secondary, 9.5, "left"));
        sb.Append($"<rect x=\"16\" y=\"68\" width=\"14\" height=\"10\" fill=\"none\" stroke=\"{sk.Secondary}\" stroke-width=\"1.1\" stroke-dasharray=\"4 3\"/>");
        labels.Add(Ui.Lbl(36, 73, "需求视野", sk.Secondary, 9.5, "left"));
        sb.Append($"<rect x=\"16\" y=\"84\" width=\"14\" height=\"10\" fill=\"{sk.Fg}\" fill-opacity=\"0.08\" stroke=\"{sk.Fg}\" stroke-width=\"1.1\"/>");
        labels.Add(Ui.Lbl(36, 89, "物理工件", sk.Secondary, 9.5, "left"));

        sb.Append("</svg>");
        return new SvgPanel(sb.ToString(), labels, W, H);
    }

    // =========================================================================
    // 3. WD — FOV 关系曲线
    // =========================================================================
    public static SvgPanel CurveWdFov(Requirement req, OpticalCalculation calc, CandidateEvaluation sol, Skin sk)
    {
        const double W = 330, H = 220;
        const double padL = 44, padR = 16, padT = 18, padB = 32;
        var plotW = W - padL - padR;
        var plotH = H - padT - padB;

        var wdPoints = calc.WdFovCurve;
        var minWd = wdPoints.Count > 0 ? wdPoints[0].WdMm : 100;
        var maxWd = wdPoints.Count > 0 ? wdPoints[^1].WdMm : 500;
        var maxFov = Math.Max(wdPoints.Count > 0 ? wdPoints.Max(p => p.FovXMm) : 10, Math.Max(sol.Metrics.ActualFovXMm * 1.15, 10));

        double MapX(double wd) => padL + ((wd - minWd) / Math.Max(1, maxWd - minWd)) * plotW;
        double MapY(double fov) => padT + plotH - (fov / maxFov) * plotH;

        var sb = new StringBuilder();
        var labels = new List<Node>();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {C(W)} {C(H)}\" width=\"{C(W)}\" height=\"{C(H)}\">");

        for (var i = 0; i < 5; i++)
        {
            var t = i / 4.0;
            var y = padT + plotH * t;
            var val = Format.N(maxFov * (1 - t), 0);
            sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(y)}\" x2=\"{C(W - padR)}\" y2=\"{C(y)}\" stroke=\"{sk.Border}\" stroke-width=\"0.8\"/>");
            labels.Add(Ui.Lbl(padL - 6, y, val, sk.Muted, 9, "right"));
        }
        sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(padT)}\" x2=\"{C(padL)}\" y2=\"{C(H - padB)}\" stroke=\"{sk.Muted}\" stroke-width=\"1\"/>");
        sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(H - padB)}\" x2=\"{C(W - padR)}\" y2=\"{C(H - padB)}\" stroke=\"{sk.Muted}\" stroke-width=\"1\"/>");

        var pathY = string.Join(" ", wdPoints.Select((p, i) => $"{(i == 0 ? "M" : "L")} {C(MapX(p.WdMm))} {C(MapY(p.FovYMm))}"));
        var pathX = string.Join(" ", wdPoints.Select((p, i) => $"{(i == 0 ? "M" : "L")} {C(MapX(p.WdMm))} {C(MapY(p.FovXMm))}"));
        sb.Append($"<path d=\"{pathY}\" fill=\"none\" stroke=\"{sk.Muted}\" stroke-width=\"1.4\" stroke-dasharray=\"4 3\"/>");
        sb.Append($"<path d=\"{pathX}\" fill=\"none\" stroke=\"{sk.Accent}\" stroke-width=\"2.2\"/>");

        if (sol.Metrics.ActualWdMm >= minWd && sol.Metrics.ActualWdMm <= maxWd)
        {
            sb.Append($"<circle cx=\"{C(MapX(sol.Metrics.ActualWdMm))}\" cy=\"{C(MapY(sol.Metrics.ActualFovXMm))}\" r=\"4.5\" fill=\"{sk.Accent}\" stroke=\"{sk.Surface}\" stroke-width=\"1.5\"/>");
        }

        foreach (var t in new[] { 0.0, 0.5, 1.0 })
        {
            var wd = Format.N(minWd + (maxWd - minWd) * t, 0);
            labels.Add(Ui.Lbl(MapX(Format.Round(minWd + (maxWd - minWd) * t, 0)), H - 12, $"{wd}mm", sk.Muted, 9));
        }
        labels.Add(Ui.Lbl(padL - 6, 11, "FOV(mm)", sk.Muted, 9, "right"));
        sb.Append("</svg>");
        return new SvgPanel(sb.ToString(), labels, W, H);
    }

    // =========================================================================
    // 4. 光圈 F# — DoF 与艾里斑权衡
    // =========================================================================
    public static SvgPanel CurveAperture(Requirement req, OpticalCalculation calc, CandidateEvaluation sol, Skin sk)
    {
        const double W = 330, H = 220;
        const double padL = 44, padR = 16, padT = 18, padB = 32;
        var plotW = W - padL - padR;
        var plotH = H - padT - padB;

        var apPoints = calc.ApertureCurve;
        var maxDof = Math.Max(apPoints.Count > 0 ? apPoints.Max(p => p.DofMm) : 1, Math.Max(req.WorkpieceHeightDiffMm * 1.2, 1));
        var maxAiry = Math.Max(apPoints.Count > 0 ? apPoints.Max(p => p.AiryDiskUm) : 10, 10);

        double MapX(int idx) => padL + (idx / (double)Math.Max(1, apPoints.Count - 1)) * plotW;
        double MapYDof(double dof) => padT + plotH - (dof / maxDof) * plotH;
        double MapYAiry(double airy) => padT + plotH - (airy / maxAiry) * plotH;

        var sb = new StringBuilder();
        var labels = new List<Node>();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {C(W)} {C(H)}\" width=\"{C(W)}\" height=\"{C(H)}\">");

        for (var i = 0; i < 5; i++)
        {
            var t = i / 4.0;
            var y = padT + plotH * t;
            var val = Format.N(maxDof * (1 - t), 1);
            sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(y)}\" x2=\"{C(W - padR)}\" y2=\"{C(y)}\" stroke=\"{sk.Border}\" stroke-width=\"0.8\"/>");
            labels.Add(Ui.Lbl(padL - 6, y, val, sk.Muted, 9, "right"));
        }
        sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(padT)}\" x2=\"{C(padL)}\" y2=\"{C(H - padB)}\" stroke=\"{sk.Muted}\" stroke-width=\"1\"/>");
        sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(H - padB)}\" x2=\"{C(W - padR)}\" y2=\"{C(H - padB)}\" stroke=\"{sk.Muted}\" stroke-width=\"1\"/>");

        var targetY = MapYDof(req.WorkpieceHeightDiffMm);
        sb.Append($"<line x1=\"{C(padL)}\" y1=\"{C(targetY)}\" x2=\"{C(W - padR)}\" y2=\"{C(targetY)}\" stroke=\"#e11d48\" stroke-width=\"1\" stroke-dasharray=\"4 3\"/>");
        labels.Add(Ui.Lbl(W - padR - 2, Math.Max(padT + 9, targetY - 8), $"需求 ΔH={Format.Raw(req.WorkpieceHeightDiffMm)}mm", "#e11d48", 9, "right", 500));

        var dofPath = string.Join(" ", apPoints.Select((p, i) => $"{(i == 0 ? "M" : "L")} {C(MapX(i))} {C(MapYDof(p.DofMm))}"));
        var airyPath = string.Join(" ", apPoints.Select((p, i) => $"{(i == 0 ? "M" : "L")} {C(MapX(i))} {C(MapYAiry(p.AiryDiskUm))}"));
        sb.Append($"<path d=\"{dofPath}\" fill=\"none\" stroke=\"#10b981\" stroke-width=\"2.2\"/>");
        sb.Append($"<path d=\"{airyPath}\" fill=\"none\" stroke=\"#f59e0b\" stroke-width=\"1.6\" stroke-dasharray=\"4 2\"/>");

        for (var i = 0; i < apPoints.Count; i++)
        {
            var p = apPoints[i];
            var x = MapX(i);
            var yDof = MapYDof(p.DofMm);
            var r = Math.Abs(p.FNumber - req.FNumber) < 0.8 ? 4.2 : 2.6;
            sb.Append($"<circle cx=\"{C(x)}\" cy=\"{C(yDof)}\" r=\"{C(r)}\" fill=\"{(p.DiffractionLimited ? "#f59e0b" : "#10b981")}\" stroke=\"{sk.Surface}\" stroke-width=\"1\"/>");
            labels.Add(Ui.Lbl(x, H - 12, $"F{Format.Raw(p.FNumber)}", sk.Muted, 8.5));
        }
        labels.Add(Ui.Lbl(padL - 6, 11, "DoF(mm)", sk.Muted, 9, "right"));
        sb.Append("</svg>");
        return new SvgPanel(sb.ToString(), labels, W, H);
    }
}

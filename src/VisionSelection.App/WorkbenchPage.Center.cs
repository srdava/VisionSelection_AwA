namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    static readonly (string Id, string Label, SvgDocument Icon)[] CenterTabs =
    [
        ("optical", "2D 光路", ArcIcons.ScanText),
        ("compare", "规格对比", ArcIcons.Columns2),
        ("error_budget", "进光/误差链", ArcIcons.Gauge),
        ("reverse", "硬件反推", ArcIcons.RotateCcw),
        ("pixel", "像素仿真", ArcIcons.LayoutGrid),
        ("curves", "WD/光圈", ArcIcons.Activity),
        ("formulas", "公式边界", ArcIcons.FileCode2),
    ];

    Node BuildKpiStrip(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var calc = ctx.E.Calc;
        var sol = ctx.E.ActiveSolution;
        var m = sol.Metrics;
        var isLine = req.AcquisitionMode == AcquisitionMode.LineScan;

        Node Cell(string label, string value, string unit, string sub, string? valueColor = null, Node? custom = null)
        {
            var list = new NodeList
            {
                new Text(label) { Style = $"font-size:11px; color:{sk.Muted};" },
                custom ?? new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:baseline; gap:4px; margin-top:2px;",
                    Children = new NodeList
                    {
                        new Text(value) { Style = $"font-size:17px; font-weight:700; color:{valueColor ?? sk.Fg}; font-family:Consolas, 'Cascadia Mono', monospace;" },
                        new Text(unit) { Style = $"font-size:11px; color:{sk.Muted};" },
                    },
                },
                new Text(sub) { Style = $"font-size:10px; color:{sk.Secondary}; margin-top:2px;" },
            };
            return new Div
            {
                Style = $"display:flex; flex-direction:column; gap:1px; padding:10px 14px; border-right:1px solid {sk.Border}; min-width:0;",
                Children = list,
            };
        }

        var statusLabel = sol.FailCount > 0 ? $"{sol.FailCount} 项不达标" : sol.WarnCount > 0 ? $"{sol.WarnCount} 项预警" : "全项校核通过";
        var statusColor = sol.FailCount > 0 ? sk.Danger : sol.WarnCount > 0 ? sk.Warning : sk.Success;
        var statusIcon = sol.FailCount > 0 ? ArcIcons.CircleX : sol.WarnCount > 0 ? ArcIcons.TriangleAlert : ArcIcons.CircleCheck;

        var statusNode = new Div
        {
            Style = "display:flex; flex-direction:row; align-items:center; gap:5px; margin-top:4px;",
            Children = new NodeList
            {
                Ui.IconNode(statusIcon, 15, statusColor),
                new Text(statusLabel) { Style = $"font-size:13px; font-weight:700; color:{statusColor};" },
            },
        };

        var exposureText = isLine
            ? Format.N(m.EffectiveLineRateKhz ?? 0, 1)
            : m.RecommendedExposureUs is not null
                ? Format.N(m.RecommendedExposureUs.Value, 1)
                : Format.N(calc.RequiredFps, 2);
        var exposureUnit = isLine ? "kHz" : m.RecommendedExposureUs is not null ? "µs" : "fps";

        var grid = new Div
        {
            Style = $"display:grid; grid-template-columns:repeat(5, minmax(0,1fr)); flex-shrink:0; background-color:{sk.Surface}; border-bottom:1px solid {sk.Border};",
            Children = new NodeList
            {
                Cell("实际单像素精度", Format.N(m.ActualPixelResMm, 4), "mm/px",
                    $"目标 ≤ {Format.N(calc.RequiredPixelResMm, 4)} · {Format.N(m.Magnification, 4)}x"),
                Cell("实际视场 / WD", isLine ? $"{Format.N(m.ActualFovXMm, 1)}mm" : $"{Format.N(m.ActualFovXMm, 1)}×{Format.N(m.ActualFovYMm, 1)}", $"@{Format.N(m.ActualWdMm, 0)}mm",
                    $"总安装栈高 {Format.N(m.TotalStackHeightMm, 0)} mm"),
                Cell("核算景深 DoF", Format.N(m.DofMm, 2), "mm",
                    $"高度差 {Format.Raw(req.WorkpieceHeightDiffMm)}mm · 艾里斑 {Format.N(m.AiryDiskUm, 2)}µm"),
                Cell(isLine ? "行频与带宽" : "曝光与接口带宽", exposureText, exposureUnit,
                    $"{Presets.InterfaceLabel(sol.Camera.Interface)} {Format.N(m.BandwidthMBps, 1)}/{Format.Raw(m.InterfaceMaxMBps)} MB/s"),
                new Div
                {
                    Style = "display:flex; flex-direction:column; gap:1px; padding:10px 14px; min-width:0;",
                    Children = new NodeList
                    {
                        new Text($"综合校核 · {sol.TierLabel}") { Style = $"font-size:11px; color:{sk.Muted};" },
                        statusNode,
                        new Text($"评分 {Format.N(sol.Score, 0)}/100 · 预估 ¥{Format.Money(sol.TotalPriceCny)}") { Style = $"font-size:10px; color:{sk.Secondary}; margin-top:2px;" },
                    },
                },
            },
        };
        return grid;
    }

    Node BuildVerificationStrip(Ctx ctx)
    {
        var sk = ctx.Sk;
        var sol = ctx.E.ActiveSolution;
        var strip = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; flex-wrap:wrap; gap:6px; padding:8px 14px; background-color:{sk.Surface}; border-top:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                new Text("校核状态:") { Style = $"font-size:11px; font-weight:700; color:{sk.Muted}; margin-right:2px;" },
            },
        };
        foreach (var chk in sol.Checks)
        {
            var c = chk;
            var color = sk.StatusColor(c.Status);
            var icon = c.Status == CheckStatus.Pass ? ArcIcons.CircleCheck : c.Status == CheckStatus.Warn ? ArcIcons.TriangleAlert : ArcIcons.CircleX;
            var text = CleanCheckTitle(c.Title);
            strip.Children.Add(new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:center; gap:4px; padding:2px 8px; border:1px solid {(c.Status == CheckStatus.Pass ? sk.Border : color)}; border-radius:999px; background-color:{(c.Status == CheckStatus.Pass ? "transparent" : sk.StatusSubtle(c.Status))}; cursor:pointer;",
                OnClick = _ => _centerTab.Value = c.Category is "illumination" or "error_budget" ? "error_budget" : "formulas",
                Children = new NodeList
                {
                    Ui.IconNode(icon, 12, color),
                    new Text(text) { Style = $"font-size:11px; color:{color};" },
                },
            });
        }
        return strip;
    }

    static string CleanCheckTitle(string title)
    {
        // 等价于原 .replace(/校核|匹配（防暗角）|合成预算/, '')
        foreach (var token in new[] { "校核", "匹配（防暗角）", "合成预算" })
        {
            var idx = title.IndexOf(token, StringComparison.Ordinal);
            if (idx >= 0) return title.Remove(idx, token.Length);
        }
        return title;
    }

    Node BuildCenterWorkspace(Ctx ctx)
    {
        var sk = ctx.Sk;
        var activeTab = _centerTab.Value;

        var tabBar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; gap:4px; padding:6px 12px; background-color:{sk.Bg}; border-bottom:1px solid {sk.Border}; flex-shrink:0; overflow-x:auto;",
        };
        foreach (var tab in CenterTabs)
        {
            var t = tab;
            var active = activeTab == t.Id;
            tabBar.Children.Add(new Button
            {
                Variant = active ? ButtonVariant.Primary : ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => _centerTab.Value = t.Id,
                Children = new NodeList
                {
                    new Icon { Document = t.Icon, Size = "14px" },
                    new Text(t.Label),
                },
            });
        }

        Node view = activeTab switch
        {
            "optical" => BuildOpticalView(ctx),
            "compare" => BuildCompareView(ctx),
            "error_budget" => BuildErrorBudgetView(ctx),
            "reverse" => BuildReverseView(ctx),
            "pixel" => BuildPixelView(ctx),
            "curves" => BuildCurvesView(ctx),
            "formulas" => BuildFormulaLedgerView(ctx),
            _ => BuildOpticalView(ctx),
        };

        return new Div
        {
            Class = "vs-center",
            Children = new NodeList
            {
                BuildKpiStrip(ctx),
                tabBar,
                new Div
                {
                    Style = "flex:1; min-height:0; display:flex; flex-direction:column; overflow:hidden;",
                    Children = new NodeList { view },
                },
                BuildVerificationStrip(ctx),
            },
        };
    }
}

namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    void UpdateReverse(Func<ReverseCalcInput, ReverseCalcInput> updater) => _reverseInput.Value = updater(_reverseInput.Value);

    Node BuildReverseView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var catalog = ctx.S.Catalog;
        var input = _reverseInput.Value;
        var result = Reverse.CalculateReverseCapability(input, catalog);
        var isTele = result.Lens.LensType == LensType.Telecentric;

        var camOptions = catalog.Cameras.Select(c => new SelectOption(c.Id, $"[{c.Brand.Split(' ')[0]}] {c.Model} · {c.ResolutionX}×{c.ResolutionY} · {Format.Raw(c.PixelSizeUm)}µm")).ToList();
        var lensOptions = catalog.Lenses.Select(l => new SelectOption(l.Id, $"[{l.Brand.Split(' ')[0]}] {l.Model} · {(l.LensType == LensType.Telecentric ? $"{Format.Raw(l.Magnification ?? 0)}x远心" : $"f={Format.Raw(l.FocalLengthMm)}mm")}")).ToList();

        var headerCard = new Div
        {
            Style = $"display:flex; flex-direction:column; gap:12px; padding:14px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:flex-start; justify-content:space-between; gap:8px;",
                    Children = new NodeList
                    {
                        new Div
                        {
                            Style = "display:flex; flex-direction:column; gap:3px;",
                            Children = new NodeList
                            {
                                new Text("已知硬件反推能力计算器（利旧 / 现场改造评估）") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                                new Text("选定现有相机 + 镜头 + 现场安装距离，立即反推出真实视野、可检最小缺陷、景深与最高支持线速") { Style = $"font-size:11px; color:{sk.Muted};" },
                            },
                        },
                        Ui.Btn("同步当前选型硬件", _ =>
                        {
                            var sol = ctx.E.ActiveSolution;
                            var wd = Math.Round(sol.Metrics.ActualWdMm);
                            UpdateReverse(r => r with
                            {
                                CameraId = sol.Camera.Id,
                                LensId = sol.Lens.Id,
                                WorkingDistanceMm = wd > 0 ? wd : 250,
                            });
                        }, ButtonVariant.Secondary, ControlSize.Small, ArcIcons.RotateCcw),
                    },
                },
                new Div
                {
                    Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
                    Children = new NodeList
                    {
                        Ui.Field("已有工业相机", sk, new Select
                        {
                            Value = input.CameraId,
                            Options = camOptions,
                            Size = ControlSize.Small,
                            ValueChanged = v => UpdateReverse(r => r with { CameraId = v }),
                        }),
                        Ui.Field("已有工业镜头", sk, new Select
                        {
                            Value = input.LensId,
                            Options = lensOptions,
                            Size = ControlSize.Small,
                            ValueChanged = v => UpdateReverse(r => r with { LensId = v }),
                        }),
                    },
                },
                new Div
                {
                    Style = "display:grid; grid-template-columns:repeat(5, minmax(0,1fr)); gap:10px;",
                    Children = new NodeList
                    {
                        Ui.NumField(isTele ? "固定工作距离 (mm)" : "实际工作距离 WD (mm)",
                            isTele ? result.EffectiveWdMm : input.WorkingDistanceMm,
                            v => UpdateReverse(r => r with { WorkingDistanceMm = v > 0 ? v : 100 }),
                            sk, 30, null, 10, "0.#", isTele),
                        Ui.NumField("工作光圈 F#", input.FNumber, v => UpdateReverse(r => r with { FNumber = v <= 0 ? 5.6 : v }), sk, 1.4, 22, 0.5, "0.#"),
                        Ui.NumField("设定曝光 (µs)", input.ExposureUs, v => UpdateReverse(r => r with { ExposureUs = v <= 0 ? 100 : v }), sk, 10, null, 50),
                        Ui.NumField("当前线速 (mm/s, 0=静止)", input.LineSpeedMmPerSec, v => UpdateReverse(r => r with { LineSpeedMmPerSec = Math.Max(0, v) }), sk, 0, null, 50),
                        Ui.NumField("最小缺陷覆盖 (px)", input.PixelsPerDefect, v => UpdateReverse(r => r with { PixelsPerDefect = v <= 0 ? 3 : v }), sk, 1, 10, 0.5),
                    },
                },
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:18px; flex-wrap:wrap;",
                    Children = new NodeList
                    {
                        new Checkbox { Label = "加装正交偏振片", Checked = input.UsePolarizer, CheckedChanged = v => UpdateReverse(r => r with { UsePolarizer = v }) },
                        new Checkbox { Label = "加装窄带滤光片", Checked = input.UseBandpassFilter, CheckedChanged = v => UpdateReverse(r => r with { UseBandpassFilter = v }) },
                        new Checkbox { Label = "启用高频闪过驱增亮", Checked = input.StrobeEnabled, CheckedChanged = v => UpdateReverse(r => r with { StrobeEnabled = v }) },
                    },
                },
            },
        };

        Node OutputBox(string label, string value, string sub, bool accent = false) => new Div
        {
            Style = $"display:flex; flex-direction:column; gap:3px; padding:12px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusControl)}px;",
            Children = new NodeList
            {
                new Text(label) { Style = $"font-size:11px; color:{sk.Muted};" },
                new Text(value) { Style = $"font-size:16px; font-weight:700; color:{(accent ? sk.Accent : sk.Fg)}; font-family:Consolas, monospace;" },
                new Text(sub) { Style = $"font-size:10px; color:{sk.Secondary}; font-family:Consolas, monospace;" },
            },
        };

        var kpiGrid = new Div
        {
            Style = "display:grid; grid-template-columns:repeat(4, minmax(0,1fr)); gap:12px;",
            Children = new NodeList
            {
                OutputBox("实际视场范围 FOV", $"{Format.N(result.FovXMm, 1)} × {Format.N(result.FovYMm, 1)} mm",
                    $"倍率 {Format.N(result.Magnification, 4)}x · 总高 {Format.N(result.TotalStackHeightMm, 1)}mm"),
                OutputBox("单像素精度 / 可检最小缺陷", $"{Format.N(result.PixelResMm, 4)} mm/px",
                    $"稳定检出 ≥ {Format.N(result.MinDetectableDefectMm, 3)} mm ({Format.Raw(input.PixelsPerDefect)}px)", true),
                OutputBox("估算测量重复精度 / 景深", $"±{Format.N(result.EstimatedMeasurementAccuracyMm, 4)} mm",
                    $"理论景深 DoF {Format.N(result.DofMm, 2)} mm · 艾里斑 {Format.N(result.AiryDiskUm, 2)}µm"),
                OutputBox("最高支持线速 / 进光指数", $"{Format.N(result.MaxLineSpeedMmPerSec, 0)} mm/s",
                    $"进光指数 {Format.N(result.Illumination.RelativeExposureIndex, 1)} ({result.Illumination.VerdictLabel.Split(' ')[0]})"),
            },
        };

        Node banner;
        if (result.Warnings.Count > 0)
        {
            var warnList = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                    Children = new NodeList
                    {
                        Ui.IconNode(ArcIcons.TriangleAlert, 15, sk.Warning),
                        new Text($"反推工程风险与使用边界提示（{result.Warnings.Count} 条）") { Style = $"font-size:12px; font-weight:600; color:{sk.Warning};" },
                    },
                },
            };
            foreach (var w in result.Warnings) warnList.Add(new Text($"• {w}") { Style = $"font-size:11px; color:{sk.Warning};" });
            banner = new Div
            {
                Style = $"display:flex; flex-direction:column; gap:5px; padding:12px; background-color:{sk.WarningSubtle}; border:1px solid {sk.Warning}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = warnList,
            };
        }
        else
        {
            banner = new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:center; gap:8px; padding:12px; background-color:{sk.SuccessSubtle}; border:1px solid {sk.Success}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = new NodeList
                {
                    Ui.IconNode(ArcIcons.CircleCheck, 15, sk.Success),
                    new Text("当前已有硬件搭配像圆兼容、无接圈冲突、进光与运动边界均处于安全区间。") { Style = $"font-size:12px; color:{sk.Success};" },
                },
            };
        }

        // Reverse formulas card
        var formulaRows = new NodeList();
        foreach (var f in result.Formulas)
        {
            formulaRows.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:3px; padding:10px 12px; border-top:1px solid {sk.BorderSubtle};",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                        Children = new NodeList
                        {
                            new Text(f.Name) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                            new Text($"{f.Result} {f.Unit}") { Style = $"font-size:12px; font-weight:700; color:{sk.Accent}; font-family:Consolas, monospace;" },
                        },
                    },
                    new Text($"{f.Expression} → {f.Substituted}") { Style = $"font-size:11px; color:{sk.Secondary}; font-family:Consolas, monospace;" },
                    new Text($"依据：{f.Basis} ｜ 边界：{f.Boundary}") { Style = $"font-size:11px; color:{sk.Muted};" },
                },
            });
        }
        var formulaCard = new Div
        {
            Style = $"display:flex; flex-direction:column; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; overflow:hidden;",
            Children = new NodeList
            {
                new Div
                {
                    Style = $"padding:9px 12px; background-color:{sk.Subtle};",
                    Children = new NodeList { new Text("反推公式依据与使用边界") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" } },
                },
            },
        };
        formulaCard.Children.AddRange(formulaRows);

        return new Div
        {
            Style = "flex:1; min-height:0; overflow-y:auto; display:flex; flex-direction:column; gap:14px; padding:14px;",
            Children = new NodeList { headerCard, kpiGrid, banner, formulaCard },
        };
    }
}

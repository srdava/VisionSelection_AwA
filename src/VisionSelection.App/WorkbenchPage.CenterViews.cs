namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    // =====================================================================
    // 2D 光路视图
    // =====================================================================
    Node BuildOpticalView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var sol = ctx.E.ActiveSolution;
        var mode = _geoMode.Value;

        var toolbar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; padding:6px 14px; background-color:{sk.Surface}; border-bottom:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                new SegmentedControl
                {
                    Value = mode,
                    Size = ControlSize.Small,
                    Options =
                    [
                        new SegmentedOption("side", "侧视光路剖面"),
                        new SegmentedOption("top", "俯视 FOV 覆盖"),
                        new SegmentedOption("split", "侧视 + 俯视"),
                    ],
                    ValueChanged = v => _geoMode.Value = v,
                },
                mode == "top"
                    ? new Div()
                    : new Checkbox
                    {
                        Label = "显示打光入射/反射光路",
                        Checked = _showLightRays.Value,
                        CheckedChanged = v => _showLightRays.Value = v,
                    },
            },
        };

        var side = Charts.SideOptical(req, sol, ctx.E.LightingRec, sk, _showLightRays.Value);
        var top = Charts.TopView(req, ctx.E.Calc, sol, sk);

        var canvasChildren = new NodeList();
        if (mode == "side")
        {
            canvasChildren.Add(side.Build());
        }
        else if (mode == "top")
        {
            canvasChildren.Add(top.Build());
        }
        else
        {
            canvasChildren.Add(side.Build("margin-bottom:14px;"));
            canvasChildren.Add(top.Build());
        }

        var canvas = new Div
        {
            Class = "blueprint-grid",
            Style = $"flex:1; min-height:0; overflow:auto; display:flex; flex-direction:column; align-items:center; justify-content:center; padding:12px; background-color:{sk.Bg};",
            Children = canvasChildren,
        };

        // Live quick-tuning bar
        var wdMin = Math.Max(40, Math.Round(req.MinWorkingDistanceMm * 0.6));
        var wdMax = Math.Max(600, Math.Round(req.MaxWorkingDistanceMm * 1.2));
        var infoText = sol.Metrics.ExtensionTubeMm > 0.3
            ? $"自动接圈 {Format.N(sol.Metrics.ExtensionTubeMm, 1)}mm"
            : $"靶面利用率 {Format.N(sol.Metrics.FovUtilizationPct, 1)}% · 进光 {Format.N(sol.Illumination.RelativeExposureIndex, 1)}";

        var tuneBar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; gap:16px; padding:10px 14px; background-color:{sk.Surface}; border-top:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:10px; flex:1; min-width:180px;",
                    Children = new NodeList
                    {
                        Ui.Lab("目标 WD", sk, 11, sk.Secondary, 400, "white-space:nowrap;"),
                        new Slider
                        {
                            Value = req.WorkingDistanceMm,
                            Min = wdMin,
                            Max = wdMax,
                            Step = 5,
                            Class = "flex-1",
                            ValueChanged = v => ctx.UpdateReq(r => r with { WorkingDistanceMm = v }),
                        },
                        new Text($"{Format.N(req.WorkingDistanceMm, 0)}mm") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg}; width:52px; text-align:right; font-family:Consolas, monospace;" },
                    },
                },
                Ui.VSep(sk),
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:10px; flex:1; min-width:160px;",
                    Children = new NodeList
                    {
                        Ui.Lab("光圈 F#", sk, 11, sk.Secondary, 400, "white-space:nowrap;"),
                        new Slider
                        {
                            Value = req.FNumber,
                            Min = 2,
                            Max = 16,
                            Step = 0.2,
                            Class = "flex-1",
                            ValueChanged = v => ctx.UpdateReq(r => r with { FNumber = Math.Round(v, 1) }),
                        },
                        new Text($"F{Format.Raw(req.FNumber)}") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg}; width:38px; text-align:right; font-family:Consolas, monospace;" },
                    },
                },
                new Text(infoText) { Style = $"font-size:11px; color:{sk.Muted}; font-family:Consolas, monospace; white-space:nowrap;" },
            },
        };

        return new Div
        {
            Style = "flex:1; min-height:0; display:flex; flex-direction:column; overflow:hidden;",
            Children = new NodeList { toolbar, canvas, tuneBar },
        };
    }

    // =====================================================================
    // WD / 光圈曲线视图
    // =====================================================================
    Node BuildCurvesView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var calc = ctx.E.Calc;
        var sol = ctx.E.ActiveSolution;

        Node ChartCard(string title, string subtitle, string badge, string badgeColor, SvgPanel panel) => new Div
        {
            Style = $"display:flex; flex-direction:column; gap:8px; padding:14px; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:flex-start; justify-content:space-between; gap:8px;",
                    Children = new NodeList
                    {
                        new Div
                        {
                            Style = "display:flex; flex-direction:column; gap:2px;",
                            Children = new NodeList
                            {
                                new Text(title) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                                new Text(subtitle) { Style = $"font-size:11px; color:{sk.Muted};" },
                            },
                        },
                        new Text(badge) { Style = $"font-size:11px; font-weight:600; color:{badgeColor}; font-family:Consolas, monospace;" },
                    },
                },
                panel.Build(),
            },
        };

        var chart1 = ChartCard("工作距离 WD — 视场 FOV 关系曲线", "蓝线 FOV-X · 灰虚线 FOV-Y · 标示当前核算点",
            $"WD {Format.N(sol.Metrics.ActualWdMm, 0)}mm", sk.Accent, Charts.CurveWdFov(req, calc, sol, sk));
        var chart2 = ChartCard("光圈 F# — 景深 DoF 与衍射艾里斑权衡", "绿线 DoF(mm) · 橙虚线艾里斑(µm) · 红线工件高度差",
            $"当前 F{Format.Raw(req.FNumber)}", "#059669", Charts.CurveAperture(req, calc, sol, sk));

        // Aperture reference table
        var tableRows = new NodeList();
        foreach (var pt in calc.ApertureCurve)
        {
            var meetsDof = pt.DofMm >= req.WorkpieceHeightDiffMm;
            string assessment;
            string assessColor;
            if (!meetsDof)
            {
                assessment = "景深不足（< ΔH）";
                assessColor = sk.Warning;
            }
            else if (pt.DiffractionLimited)
            {
                assessment = "景深够用，但出现衍射软化";
                assessColor = sk.Warning;
            }
            else
            {
                assessment = "推荐甜点区（景深与解析力均衡）";
                assessColor = sk.Success;
            }
            tableRows.Add(new Div
            {
                Style = $"display:grid; grid-template-columns:repeat(4, minmax(0,1fr)); gap:8px; padding:7px 12px; border-top:1px solid {sk.BorderSubtle}; align-items:center;",
                Children = new NodeList
                {
                    new Text($"F{Format.Raw(pt.FNumber)}") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text($"{Format.N(pt.DofMm, 2)} mm") { Style = $"font-size:12px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text($"{Format.N(pt.AiryDiskUm, 2)} µm") { Style = $"font-size:12px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                    new Text(assessment) { Style = $"font-size:12px; color:{assessColor}; font-weight:{(meetsDof && !pt.DiffractionLimited ? "600" : "400")};" },
                },
            });
        }

        var tableCard = new Div
        {
            Style = $"display:flex; flex-direction:column; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; overflow:hidden;",
            Children = new NodeList
            {
                new Div
                {
                    Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; padding:9px 12px;",
                    Children = new NodeList
                    {
                        new Text("各光圈档位景深与衍射对照表") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                        new Text($"相机像元 {Format.Raw(sol.Camera.PixelSizeUm)}µm · 奈奎斯特极限 {Format.N(sol.Metrics.NyquistLpMm, 1)} lp/mm") { Style = $"font-size:11px; color:{sk.Muted};" },
                    },
                },
                new Div
                {
                    Style = $"display:grid; grid-template-columns:repeat(4, minmax(0,1fr)); gap:8px; padding:8px 12px; background-color:{sk.Subtle}; border-top:1px solid {sk.BorderSubtle};",
                    Children = new NodeList
                    {
                        new Text("光圈档位") { Style = $"font-size:11px; color:{sk.Secondary};" },
                        new Text("理论景深 DoF") { Style = $"font-size:11px; color:{sk.Secondary};" },
                        new Text("艾里斑直径") { Style = $"font-size:11px; color:{sk.Secondary};" },
                        new Text("光学状态评估") { Style = $"font-size:11px; color:{sk.Secondary};" },
                    },
                },
            },
        };
        tableCard.Children.AddRange(tableRows);

        var chartsRow = new Div
        {
            Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:14px;",
            Children = new NodeList { chart1, chart2 },
        };

        return new Div
        {
            Style = "flex:1; min-height:0; overflow-y:auto; display:flex; flex-direction:column; gap:14px; padding:14px;",
            Children = new NodeList { chartsRow, tableCard },
        };
    }

    // =====================================================================
    // 公式边界账本视图
    // =====================================================================
    Node BuildFormulaLedgerView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var calc = ctx.E.Calc;
        var sol = ctx.E.ActiveSolution;
        var allChecks = sol.Checks.Concat(calc.GeneralChecks).ToList();
        var boundaryWarnings = sol.Formulas.Where(f => f.BoundaryWarning is not null).ToList();

        var root = new Div
        {
            Style = "flex:1; min-height:0; overflow-y:auto; display:flex; flex-direction:column; gap:16px; padding:14px;",
        };

        if (boundaryWarnings.Count > 0)
        {
            var warnList = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                    Children = new NodeList
                    {
                        Ui.IconNode(ArcIcons.TriangleAlert, 15, sk.Warning),
                        new Text($"公式适用边界越界提醒（{boundaryWarnings.Count} 项需现场复核）") { Style = $"font-size:12px; font-weight:600; color:{sk.Warning};" },
                    },
                },
            };
            foreach (var f in boundaryWarnings)
            {
                warnList.Add(new Text($"• {f.Name}：{f.BoundaryWarning}") { Style = $"font-size:11px; color:{sk.Warning};" });
            }
            root.Children.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:5px; padding:10px 12px; background-color:{sk.WarningSubtle}; border:1px solid {sk.Warning}; border-radius:{Ui.N(sk.RadiusPanel)}px;",
                Children = warnList,
            });
        }

        // Formula ledger table
        var formulaList = new NodeList();
        foreach (var f in sol.Formulas)
        {
            var isWarn = f.BoundaryStatus == CheckStatus.Warn;
            var isFail = f.BoundaryStatus == CheckStatus.Fail;
            var rowBg = isFail ? Ui.Css(sk.T.Danger, 0.05) : isWarn ? Ui.Css(sk.T.Warning, 0.05) : "transparent";

            var basisList = new NodeList();
            if (f.Basis is not null)
            {
                basisList.Add(new Text($"换算依据：{f.Basis}") { Style = $"font-size:11px; color:{sk.Secondary};" });
            }
            if (f.Boundary is not null)
            {
                basisList.Add(new Text($"使用边界：{f.Boundary}") { Style = $"font-size:11px; color:{sk.Muted};" });
            }
            if (f.BoundaryWarning is not null)
            {
                basisList.Add(new Text($"⚠ 越界提示：{f.BoundaryWarning}") { Style = $"font-size:11px; font-weight:600; color:{(isFail ? sk.Danger : sk.Warning)};" });
            }
            if (basisList.Count == 0) basisList.Add(new Div());

            formulaList.Add(new Div
            {
                Style = $"display:grid; grid-template-columns:repeat(3, minmax(0,1fr)); gap:12px; padding:10px 12px; border-top:1px solid {sk.BorderSubtle}; background-color:{rowBg};",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:3px;",
                        Children = new NodeList
                        {
                            new Text(f.Name) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                            new Text(f.Expression) { Style = $"font-size:11px; color:{sk.Accent}; font-family:Consolas, monospace;" },
                        },
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:3px;",
                        Children = basisList,
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:2px; align-items:flex-end;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; align-items:baseline; gap:4px;",
                                Children = new NodeList
                                {
                                    new Text(f.Result) { Style = $"font-size:12px; font-weight:700; color:{sk.Accent}; font-family:Consolas, monospace;" },
                                    new Text(f.Unit) { Style = $"font-size:10px; color:{sk.Muted};" },
                                },
                            },
                            new Text(f.Substituted) { Style = $"font-size:10px; color:{sk.Muted}; font-family:Consolas, monospace; text-align:right;" },
                        },
                    },
                },
            });
        }

        var ledger = new Div
        {
            Style = "display:flex; flex-direction:column; gap:8px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                    Children = new NodeList
                    {
                        new Text("光学换算公式、工程依据与使用边界账本") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                        new Text("透明可追溯 · 自动标注公式有效边界") { Style = $"font-size:11px; color:{sk.Muted};" },
                    },
                },
                new Div
                {
                    Style = $"display:flex; flex-direction:column; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; overflow:hidden;",
                    Children = new NodeList
                    {
                        new Div
                        {
                            Style = $"display:grid; grid-template-columns:repeat(3, minmax(0,1fr)); gap:12px; padding:8px 12px; background-color:{sk.Subtle};",
                            Children = new NodeList
                            {
                                new Text("计算项与公式") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" },
                                new Text("工程换算依据与适用边界") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary};" },
                                new Text("代入与核算结果") { Style = $"font-size:11px; font-weight:600; color:{sk.Secondary}; text-align:right;" },
                            },
                        },
                    },
                },
            },
        };
        ((Div)ledger.Children[1]).Children.AddRange(formulaList);
        root.Children.Add(ledger);

        // Engineering check matrix
        var checkList = new NodeList();
        foreach (var chk in allChecks)
        {
            var color = sk.StatusColor(chk.Status);
            var icon = chk.Status == CheckStatus.Pass ? ArcIcons.CircleCheck : chk.Status == CheckStatus.Warn ? ArcIcons.TriangleAlert : ArcIcons.CircleX;
            var detailList = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; flex-wrap:wrap;",
                    Children = new NodeList
                    {
                        new Text(chk.Title) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                        new Text($"实际 {chk.Actual} / 目标 {chk.Target}") { Style = $"font-size:11px; color:{sk.Secondary}; font-family:Consolas, monospace;" },
                    },
                },
                new Text(chk.Detail) { Style = $"font-size:11px; color:{sk.Secondary};" },
            };
            if (chk.Suggestion is not null)
            {
                detailList.Add(new Text($"优化建议：{chk.Suggestion}") { Style = $"font-size:11px; font-weight:600; color:{color};" });
            }
            checkList.Add(new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:flex-start; gap:10px; padding:10px 12px; border-top:1px solid {sk.BorderSubtle};",
                Children = new NodeList
                {
                    Ui.IconNode(icon, 16, color),
                    new Div { Style = "display:flex; flex-direction:column; gap:3px; flex:1; min-width:0;", Children = detailList },
                },
            });
        }

        root.Children.Add(new Div
        {
            Style = "display:flex; flex-direction:column; gap:8px;",
            Children = new NodeList
            {
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                    Children = new NodeList
                    {
                        new Text("全项工程校核结论清单（Pass / Warn / Fail）") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                        new Text($"通过 {sol.PassCount} · 预警 {sol.WarnCount} · 异常 {sol.FailCount}") { Style = $"font-size:11px; color:{sk.Muted}; font-family:Consolas, monospace;" },
                    },
                },
                new Div
                {
                    Style = $"display:flex; flex-direction:column; background-color:{sk.Surface}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusPanel)}px; overflow:hidden;",
                    Children = checkList,
                },
            },
        });

        return root;
    }

    // =====================================================================
    // 相对照度 / 误差链 / 标定板视图
    // =====================================================================
    Node BuildErrorBudgetView(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = ctx.Req;
        var sol = ctx.E.ActiveSolution;
        var eb = sol.ErrorBudget;
        var illum = sol.Illumination;
        var cal = eb.CalibrationBoard;

        var illumColor = sk.StatusColor(illum.Status);
        var errColor = sk.StatusColor(eb.Status);
        var illumIcon = illum.Status == CheckStatus.Pass ? ArcIcons.CircleCheck : illum.Status == CheckStatus.Warn ? ArcIcons.TriangleAlert : ArcIcons.CircleX;
        var errIcon = eb.Status == CheckStatus.Pass ? ArcIcons.CircleCheck : eb.Status == CheckStatus.Warn ? ArcIcons.TriangleAlert : ArcIcons.CircleX;

        Div MetricChip(string label, string value) => new()
        {
            Style = $"display:flex; flex-direction:column; gap:3px; padding:8px 10px; background-color:{sk.Bg}; border:1px solid {sk.BorderSubtle}; border-radius:{Ui.N(sk.RadiusControl)}px;",
            Children = new NodeList
            {
                new Text(label) { Style = $"font-size:10px; color:{sk.Muted};" },
                new Text(value) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
            },
        };

        // Section 1: illumination
        var illumSectionChildren = new NodeList
        {
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; flex-wrap:wrap;",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; gap:8px;",
                        Children = new NodeList
                        {
                            Ui.IconNode(ArcIcons.Sun, 16, sk.Accent),
                            new Text("相对照度 / 进光量预算（防欠曝暗噪校核）") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                        },
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; gap:5px;",
                        Children = new NodeList
                        {
                            Ui.IconNode(illumIcon, 14, illumColor),
                            new Text($"相对指数 {Format.N(illum.RelativeExposureIndex, 1)} · {illum.VerdictLabel}") { Style = $"font-size:12px; font-weight:600; color:{illumColor}; font-family:Consolas, monospace;" },
                        },
                    },
                },
            },
            new Div
            {
                Style = "display:grid; grid-template-columns:repeat(6, minmax(0,1fr)); gap:8px;",
                Children = new NodeList
                {
                    MetricChip("评估曝光", $"{Format.N(illum.ExposureUs, 1)} µs"),
                    MetricChip("工作光圈", $"F{Format.Raw(illum.FNumber)}"),
                    MetricChip("像元面积", $"{Format.N(illum.PixelAreaUm2, 2)} µm²"),
                    MetricChip("滤片透过率", $"{Format.N(illum.FilterTransmittance * 100, 0)}%"),
                    MetricChip("频闪倍增", $"{Format.N(illum.StrobeBoostFactor, 1)}×"),
                    MetricChip("距离衰减系数", $"{Format.N(illum.DistanceAttenuation, 3)}×"),
                },
            },
            new Text($"{illum.Summary}（公式基准 100 = 1000µs · F5.6 · 3.45µm · 15W @ 100mm 无滤片；若检测深黑吸光橡胶/碳纤维请再乘 0.25 反射率）。")
            {
                Style = $"font-size:11px; color:{sk.Secondary};",
            },
        };
        if (illum.Suggestions.Count > 0)
        {
            var sugList = new NodeList
            {
                new Text("进光量提升建议：") { Style = $"font-size:11px; font-weight:600; color:{sk.Warning};" },
            };
            foreach (var s in illum.Suggestions) sugList.Add(new Text($"• {s}") { Style = $"font-size:11px; color:{sk.Warning};" });
            illumSectionChildren.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:4px; padding:10px; background-color:{sk.WarningSubtle}; border:1px solid {sk.Warning}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = sugList,
            });
        }

        // Section 2: error budget
        var compBars = new NodeList();
        foreach (var comp in eb.Components)
        {
            var barColor = comp.SharePct > 55 ? sk.Warning : sk.Accent;
            compBars.Add(new Div
            {
                Style = "display:flex; flex-direction:column; gap:4px;",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; justify-content:space-between; align-items:center; gap:8px;",
                        Children = new NodeList
                        {
                            new Text(comp.Name) { Style = $"font-size:11.5px; font-weight:500; color:{sk.Fg};" },
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; align-items:baseline; gap:4px;",
                                Children = new NodeList
                                {
                                    new Text($"±{Format.N(comp.ValueMm, 4)} mm") { Style = $"font-size:11.5px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                                    new Text($"（方差占比 {Format.N(comp.SharePct, 1)}%）") { Style = $"font-size:11px; color:{sk.Muted};" },
                                },
                            },
                        },
                    },
                    new Div
                    {
                        Style = $"height:6px; border-radius:999px; background-color:{sk.Subtle}; overflow:hidden; width:100%;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = $"height:6px; width:{Format.N(Math.Min(100, Math.Max(2, comp.SharePct)), 1)}%; background-color:{barColor}; border-radius:999px;",
                            },
                        },
                    },
                    new Text(comp.FormulaNote) { Style = $"font-size:10px; color:{sk.Muted};" },
                },
            });
        }

        var rssColor = errColor;
        var errSection = Ui.Card(sk, [
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; flex-wrap:wrap;",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; gap:8px;",
                        Children = new NodeList
                        {
                            Ui.IconNode(ArcIcons.Gauge, 16, sk.Accent),
                            new Text("精密测量误差链 RSS 合成预算") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                        },
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; gap:5px;",
                        Children = new NodeList
                        {
                            Ui.IconNode(errIcon, 14, errColor),
                            new Text($"{eb.VerdictLabel}（安全系数 {Format.N(eb.SafetyRatio, 2)}×）") { Style = $"font-size:12px; font-weight:600; color:{errColor};" },
                        },
                    },
                },
            },
            new Div
            {
                Style = $"display:grid; grid-template-columns:repeat(4, minmax(0,1fr)); gap:12px; align-items:end; padding:10px; background-color:{sk.Bg}; border:1px solid {sk.Border}; border-radius:{Ui.N(sk.RadiusControl)}px;",
                Children = new NodeList
                {
                    Ui.NumField("目标测量总公差 (±mm)", eb.TargetToleranceMm,
                        v => { if (v > 0) ctx.UpdateReq(r => r with { MeasurementToleranceMm = v }); }, sk, 0.002, null, 0.005, "0.####"),
                    Ui.NumField("工装重复定位抖动 (±mm)", req.FixtureJitterMm ?? 0.005,
                        v => { if (v >= 0) ctx.UpdateReq(r => r with { FixtureJitterMm = v }); }, sk, 0, null, 0.002, "0.####"),
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:2px;",
                        Children = new NodeList
                        {
                            new Text("RSS 均方根合成误差") { Style = $"font-size:10px; color:{sk.Muted};" },
                            new Text($"±{Format.N(eb.RssTotalErrorMm, 4)} mm") { Style = $"font-size:14px; font-weight:700; color:{rssColor}; font-family:Consolas, monospace;" },
                        },
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:2px;",
                        Children = new NodeList
                        {
                            new Text("最劣代数叠加误差") { Style = $"font-size:10px; color:{sk.Muted};" },
                            new Text($"±{Format.N(eb.WorstCaseErrorMm, 4)} mm") { Style = $"font-size:14px; font-weight:600; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        },
                    },
                },
            },
            new Div { Style = "display:flex; flex-direction:column; gap:10px;", Children = compBars },
        ]);

        // Section 3: calibration board
        var calNotes = new NodeList();
        foreach (var n in cal.Notes) calNotes.Add(new Text($"• {n}") { Style = $"font-size:11px; color:{sk.Muted};" });
        var calSection = Ui.Card(sk, [
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                Children = new NodeList
                {
                    new Text("自动匹配标定板选型建议") { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                    new Badge { Variant = BadgeVariant.Accent, Children = [new Text($"制造精度 ±{cal.AccuracyGradeUm} µm 级")] },
                },
            },
            new Div
            {
                Style = "display:grid; grid-template-columns:repeat(4, minmax(0,1fr)); gap:10px;",
                Children = new NodeList
                {
                    MetricChip("推荐图样", cal.PatternType == PatternType.CircleGrid ? "非对称实心圆点阵" : "高精度棋盘格"),
                    MetricChip("有效图案区", $"{Format.N(cal.BoardActiveWidthMm, 1)} × {Format.N(cal.BoardActiveHeightMm, 1)} mm"),
                    MetricChip("格距 / 行列", $"{Format.Raw(cal.CellPitchMm)}mm ({cal.GridCols}×{cal.GridRows})"),
                    MetricChip("单格像素跨度", $"{Format.N(cal.PixelsPerCell, 1)} px/格"),
                },
            },
            new Text($"基板材质建议：{cal.Substrate}") { Style = $"font-size:11px; color:{sk.Secondary};" },
            new Div { Style = "display:flex; flex-direction:column; gap:3px;", Children = calNotes },
        ]);

        return new Div
        {
            Style = "flex:1; min-height:0; overflow-y:auto; display:flex; flex-direction:column; gap:14px; padding:14px;",
            Children = new NodeList
            {
                Ui.Card(sk, [.. ToNodeArray(illumSectionChildren)]),
                errSection,
                calSection,
            },
        };
    }

    static Node[] ToNodeArray(NodeList list)
    {
        var arr = new Node[list.Count];
        for (var i = 0; i < list.Count; i++) arr[i] = list[i];
        return arr;
    }
}

using System.Text;

namespace VisionSelection.App;

public sealed partial class WorkbenchPage
{
    void UpdateReq3D(Func<Requirement3D, Requirement3D> updater) => _req3D.Value = updater(_req3D.Value);

    // =====================================================================
    // 3D 测量空间与遮挡盲区示意（Beta）
    // =====================================================================
    static SvgPanel ThreeDBlueprint(Requirement3D req, Solution3DEvaluation sol, Skin sk)
    {
        const double W = 640, H = 290;
        var labels = new List<Node>();
        var sb = new StringBuilder();
        var isLaser = req.Technology == Technology3D.LaserProfiler;
        var s = sol.Sensor;
        var accent = sk.Accent;

        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Ui.N(W)} {Ui.N(H)}\" width=\"{Ui.N(W)}\" height=\"{Ui.N(H)}\">");

        if (isLaser)
        {
            // 梯形测量空间：顶部近端窄 → 底部远端宽
            var cx = 250.0;
            var topY = 34.0;
            var refY = 140.0;
            var botY = 246.0;
            var scale = 170.0 / Math.Max(1, s.FovFarMm);
            var nearHalf = s.FovNearMm * scale / 2;
            var refHalf = s.FovRefMm * scale / 2;
            var farHalf = s.FovFarMm * scale / 2;
            sb.Append($"<polygon points=\"{Ui.N(cx - nearHalf)},{Ui.N(topY)} {Ui.N(cx + nearHalf)},{Ui.N(topY)} {Ui.N(cx + farHalf)},{Ui.N(botY)} {Ui.N(cx - farHalf)},{Ui.N(botY)}\" fill=\"{accent}\" fill-opacity=\"0.08\" stroke=\"{accent}\" stroke-width=\"1.4\"/>");
            // 激光平面中轴
            sb.Append($"<line x1=\"{Ui.N(cx)}\" y1=\"{Ui.N(topY)}\" x2=\"{Ui.N(cx)}\" y2=\"{Ui.N(botY + 14)}\" stroke=\"{accent}\" stroke-width=\"1.2\" stroke-dasharray=\"5 4\"/>");
            sb.Append($"<line x1=\"{Ui.N(cx - refHalf)}\" y1=\"{Ui.N(refY)}\" x2=\"{Ui.N(cx + refHalf)}\" y2=\"{Ui.N(refY)}\" stroke=\"{sk.Fg}\" stroke-width=\"1\" stroke-dasharray=\"3 3\"/>");
            labels.Add(Ui.Lbl(cx, refY - 9, $"基准距离 CD {Format.N(s.ReferenceDistanceMm, 0)}mm · FOV {Format.N(s.FovRefMm, 0)}mm", sk.Fg, 10, "center", 600));
            labels.Add(Ui.Lbl(cx, topY + 12, $"近端 {Format.N(s.FovNearMm, 0)}mm", sk.Secondary, 9.5));
            labels.Add(Ui.Lbl(cx, botY - 12, $"远端 {Format.N(s.FovFarMm, 0)}mm", sk.Secondary, 9.5));
            sb.Append($"<rect x=\"{Ui.N(cx - 70)}\" y=\"24\" width=\"140\" height=\"20\" rx=\"3\" fill=\"{sk.Fg}\" fill-opacity=\"0.08\" stroke=\"{sk.Fg}\" stroke-width=\"1.2\"/>");
            labels.Add(Ui.Lbl(cx, 34, $"3D 线激光传感器 · {s.Model}", sk.Fg, 10, "center", 600));

            // Z 量程括号
            var bx = 336.0;
            sb.Append($"<line x1=\"{Ui.N(bx)}\" y1=\"{Ui.N(topY + 20)}\" x2=\"{Ui.N(bx)}\" y2=\"{Ui.N(botY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
            sb.Append($"<line x1=\"{Ui.N(bx - 6)}\" y1=\"{Ui.N(topY + 20)}\" x2=\"{Ui.N(bx + 6)}\" y2=\"{Ui.N(topY + 20)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
            sb.Append($"<line x1=\"{Ui.N(bx - 6)}\" y1=\"{Ui.N(botY)}\" x2=\"{Ui.N(bx + 6)}\" y2=\"{Ui.N(botY)}\" stroke=\"{sk.Secondary}\" stroke-width=\"1\"/>");
            labels.Add(Ui.Lbl(bx + 9, (topY + 20 + botY) / 2 - 7, $"测量量程 MR", sk.Secondary, 9.5, "left"));
            labels.Add(Ui.Lbl(bx + 9, (topY + 20 + botY) / 2 + 7, $"{Format.N(s.MeasurementRangeZMm, 0)} mm", sk.Fg, 10.5, "left", 600));

            // 遮挡盲区楔形（右侧工件台阶）
            var wpY = botY;
            sb.Append($"<rect x=\"{Ui.N(cx - farHalf + 12)}\" y=\"{Ui.N(wpY)}\" width=\"{(farHalf * 2 - 24).ToString("0.#", CultureInfo.InvariantCulture)}\" height=\"14\" rx=\"2\" fill=\"{sk.Muted}\" fill-opacity=\"0.25\" stroke=\"{sk.Fg}\" stroke-width=\"1.2\"/>");
            var stepX = cx + 46;
            var stepH = 26.0;
            sb.Append($"<rect x=\"{Ui.N(stepX)}\" y=\"{Ui.N(wpY - stepH)}\" width=\"44\" height=\"{Ui.N(stepH)}\" rx=\"2\" fill=\"{sk.Fg}\" fill-opacity=\"0.18\" stroke=\"{sk.Fg}\" stroke-width=\"1.2\"/>");
            var shadowW = Math.Min(110, Math.Max(16, sol.Metrics.ShadowLengthMm * 12));
            sb.Append($"<polygon points=\"{Ui.N(stepX)},{Ui.N(wpY - stepH)} {Ui.N(stepX - shadowW)},{Ui.N(wpY)} {Ui.N(stepX)},{Ui.N(wpY)}\" fill=\"#e11d48\" fill-opacity=\"0.20\" stroke=\"#e11d48\" stroke-width=\"1\" stroke-dasharray=\"3 2\"/>");
            labels.Add(Ui.Lbl(stepX + 22, wpY - stepH - 10, $"台阶 h={Format.Raw(req.StepHeightMm)}mm", sk.Secondary, 9.5));
            labels.Add(Ui.Lbl(stepX - shadowW / 2, wpY + 14, $"单侧遮挡盲区 L≈{Format.N(sol.Metrics.ShadowLengthMm, 2)}mm", "#e11d48", 10, "center", 600));

            // 多头拼接提示
            if (sol.SensorCount > 1)
            {
                labels.Add(Ui.Lbl(24, 278, $"需 {sol.SensorCount} 头横向拼接 · 总幅宽 {Format.N(sol.Metrics.TotalFovXMm, 1)}mm（含 8% 重叠标定区）", sk.Accent, 10, "left", 600));
            }
            else
            {
                labels.Add(Ui.Lbl(24, 278, $"单头覆盖 · 扫描方向 Y {Format.N(req.ScanLengthYMm, 0)}mm · 需求帧频 {Format.N(sol.Metrics.RequiredScanRateHz ?? 0, 0)}Hz", sk.Secondary, 10, "left"));
            }
        }
        else
        {
            // 结构光：点云网格与工作区域
            var x0 = 80.0; var y0 = 46.0; var w = 330.0; var h = 180.0;
            sb.Append($"<rect x=\"{Ui.N(x0)}\" y=\"{Ui.N(y0)}\" width=\"{Ui.N(w)}\" height=\"{Ui.N(h)}\" rx=\"4\" fill=\"{accent}\" fill-opacity=\"0.06\" stroke=\"{accent}\" stroke-width=\"1.4\"/>");
            for (var i = 1; i < 12; i++)
            {
                var x = x0 + w * i / 12.0;
                sb.Append($"<line x1=\"{Ui.N(x)}\" y1=\"{Ui.N(y0)}\" x2=\"{Ui.N(x)}\" y2=\"{Ui.N(y0 + h)}\" stroke=\"{accent}\" stroke-width=\"0.5\" opacity=\"0.35\"/>");
            }
            for (var j = 1; j < 8; j++)
            {
                var y = y0 + h * j / 8.0;
                sb.Append($"<line x1=\"{Ui.N(x0)}\" y1=\"{Ui.N(y)}\" x2=\"{Ui.N(x0 + w)}\" y2=\"{Ui.N(y)}\" stroke=\"{accent}\" stroke-width=\"0.5\" opacity=\"0.35\"/>");
            }
            sb.Append($"<rect x=\"{Ui.N(x0 + 60)}\" y=\"{Ui.N(y0 + 28)}\" width=\"{Ui.N(w - 120)}\" height=\"{Ui.N(h - 56)}\" rx=\"3\" fill=\"none\" stroke=\"{sk.Fg}\" stroke-width=\"1.2\" stroke-dasharray=\"5 3\"/>");
            labels.Add(Ui.Lbl(x0 + w / 2, y0 - 14, $"3D 结构光视野 {Format.N(s.FovRefMm, 0)} × {Format.N(s.FovYMm ?? s.FovRefMm * 0.75, 0)}mm · {s.ProfilePointsX}×{s.PointsY ?? 1200} 点", sk.Fg, 10.5, "center", 600));
            labels.Add(Ui.Lbl(x0 + w / 2, y0 + h + 16, $"基准距离 CD {Format.N(s.ReferenceDistanceMm, 0)}mm · 单帧采集 {Format.N(s.AcqTimeMs ?? 450, 0)}ms", sk.Secondary, 10));
            labels.Add(Ui.Lbl(x0 + w / 2, y0 + h / 2 - 8, $"工件取景区 {Format.N(req.ScanWidthXMm, 0)} × {Format.N(req.ScanLengthYMm, 0)}mm", sk.Fg, 11, "center", 600));
            labels.Add(Ui.Lbl(x0 + w / 2, y0 + h / 2 + 10, $"Z 向高度起伏 {Format.N(req.HeightRangeZMm, 0)}mm · 量程 {Format.N(s.MeasurementRangeZMm, 0)}mm", sk.Muted, 10));
            labels.Add(Ui.Lbl(24, 278, $"结构光需静止拍照 · 单件节拍 {Format.N(req.CycleTimeSec, 2)}s · 总高 {Format.N(sol.Metrics.TotalStackHeightMm, 1)}mm", sk.Secondary, 10, "left"));

            // 右侧指标列
            var rx = 470.0;
            labels.Add(Ui.Lbl(rx, 54, "点云间距", sk.Muted, 10, "left"));
            labels.Add(Ui.Lbl(rx, 70, $"ΔX {Format.N(sol.Metrics.ActualXPitchMm, 4)} mm", sk.Fg, 11, "left", 600));
            labels.Add(Ui.Lbl(rx, 92, $"ΔY {Format.N(sol.Metrics.ActualYPitchMm, 4)} mm", sk.Fg, 11, "left", 600));
            labels.Add(Ui.Lbl(rx, 122, "Z 轴重复精度裕量", sk.Muted, 10, "left"));
            labels.Add(Ui.Lbl(rx, 138, $"{Format.N(sol.Metrics.ZSafetyRatio, 1)}×", sol.Metrics.ZSafetyRatio >= 5 ? "#059669" : sol.Metrics.ZSafetyRatio >= 2.5 ? "#d97706" : "#e11d48", 14, "left", 700));
            labels.Add(Ui.Lbl(rx, 168, "最小净空 WD", sk.Muted, 10, "left"));
            labels.Add(Ui.Lbl(rx, 184, $"{Format.N(sol.Metrics.MinClearanceWdMm, 1)} mm", sk.Fg, 11, "left", 600));
        }

        sb.Append("</svg>");
        return new SvgPanel(sb.ToString(), labels, W, H);
    }

    Node BuildVision3D(Ctx ctx)
    {
        var sk = ctx.Sk;
        var req = _req3D.Value;
        var sensors = CatalogData.Default3DSensors;
        var lockedId = _lockedSensor3D.Value;
        IReadOnlyList<Solution3DEvaluation> solutions;
        if (lockedId.Length > 0 && sensors.FirstOrDefault(s => s.Id == lockedId) is Sensor3DSpec lockedSensor)
        {
            solutions = [Vision3D.Evaluate3DSensor(req, lockedSensor, SolutionTier.Recommended, "手动指定型号")];
        }
        else
        {
            solutions = Vision3D.Generate3DSolutions(req, sensors);
        }
        var activeSol = solutions.FirstOrDefault(s => s.Tier == _tier3D.Value)
            ?? solutions.FirstOrDefault(s => s.Tier == SolutionTier.Recommended)
            ?? solutions[0];
        var isLaser = req.Technology == Technology3D.LaserProfiler;

        // ------------------------------------------------------------------ left panel
        Node Section3D(string title, params Node[] children)
        {
            var list = new NodeList { Ui.SectionTitle(title, sk) };
            foreach (var c in children) list.Add(c);
            return new Div
            {
                Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
                Children = list,
            };
        }

        var presetGrid = new Div { Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:6px;" };
        foreach (var p in CatalogData.Presets3D)
        {
            var preset = p;
            var active = req.Equals(preset.Requirement);
            presetGrid.Children.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:2px; padding:8px; border:1px solid {(active ? sk.Accent : sk.Border)}; border-radius:{Ui.N(sk.RadiusControl)}px; background-color:{(active ? sk.AccentSubtle : sk.Bg)}; cursor:pointer;",
                OnClick = _ =>
                {
                    _req3D.Value = preset.Requirement;
                    _lockedSensor3D.Value = "";
                    _tier3D.Value = SolutionTier.Recommended;
                },
                Children = new NodeList
                {
                    new Text(preset.Badge) { Style = $"font-size:10px; font-weight:600; color:{sk.Accent};" },
                    new Text(preset.Name) { Style = $"font-size:11px; font-weight:500; color:{sk.Fg};" },
                },
            });
        }

        var techSwitch = new SegmentedControl
        {
            Value = Ui.EnumKey(req.Technology),
            Size = ControlSize.Small,
            FullWidth = true,
            Options =
            [
                new SegmentedOption("laser_profiler", "3D 线激光轮廓仪"),
                new SegmentedOption("structured_light", "3D 结构光面阵"),
            ],
            ValueChanged = key =>
            {
                if (!Ui.TryParseEnum<Technology3D>(key, out var tech)) return;
                _lockedSensor3D.Value = "";
                UpdateReq3D(r => r with
                {
                    Technology = tech,
                    LineSpeedMmPerSec = tech == Technology3D.StructuredLight ? 0 : (r.LineSpeedMmPerSec > 0 ? r.LineSpeedMmPerSec : 250),
                });
            },
        };

        var left = new Div
        {
            Class = "vs-left",
            Style = $"background-color:{sk.Surface}; border-right:1px solid {sk.Border};",
            Children = new NodeList
            {
                new Div
                {
                    Style = $"display:flex; flex-direction:row; align-items:center; justify-content:space-between; padding:10px 14px; background-color:{sk.WarningSubtle}; border-bottom:1px solid {sk.Border};",
                    Children = new NodeList
                    {
                        new Div
                        {
                            Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                            Children = new NodeList { Ui.IconNode(ArcIcons.Box, 14, sk.Warning), new Text("3D 视觉选型模块") { Style = $"font-size:12px; font-weight:600; color:{sk.Warning};" } },
                        },
                        new Badge { Variant = BadgeVariant.Warning, Children = [new Text("BETA")] },
                    },
                },
                Section3D("经典 3D 检测场景模板", presetGrid),
                Section3D("1. 3D 技术路线与场景",
                    Ui.Field("技术路线", sk, techSwitch),
                    Ui.SelectField("典型应用类型", req.Application, Presets.Application3DLabels, a => UpdateReq3D(r => r with { Application = a }), sk)),
                Section3D("2. 三维测量空间与精度目标",
                    new Div
                    {
                        Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
                        Children = new NodeList
                        {
                            Ui.NumField("测量幅宽 X (mm)", req.ScanWidthXMm, v => UpdateReq3D(r => r with { ScanWidthXMm = v }), sk, 5, null, 5),
                            Ui.NumField(isLaser ? "扫描行程 Y (mm)" : "视野高度 Y (mm)", req.ScanLengthYMm, v => UpdateReq3D(r => r with { ScanLengthYMm = v }), sk, 5, null, 10),
                            Ui.NumField("Z 向高度起伏 (mm)", req.HeightRangeZMm, v => UpdateReq3D(r => r with { HeightRangeZMm = v }), sk, 1, null, 2),
                            Ui.NumField("Z 轴公差要求 (±mm)", req.ZToleranceMm, v => UpdateReq3D(r => r with { ZToleranceMm = v }), sk, 0.002, null, 0.005, "0.####"),
                            Ui.NumField("目标 X/Y 点距 (mm)", req.TargetXYPitchMm, v => UpdateReq3D(r => r with { TargetXYPitchMm = v }), sk, 0.005, null, 0.01, "0.####"),
                            Ui.NumField("安装总限高 (0=不限)", req.MaxInstallHeightMm, v => UpdateReq3D(r => r with { MaxInstallHeightMm = v }), sk, 0, null, 20),
                        },
                    }),
                Section3D("3. 速度节拍、遮挡特征与材质",
                    new Div
                    {
                        Style = "display:grid; grid-template-columns:repeat(2, minmax(0,1fr)); gap:10px;",
                        Children = new NodeList
                        {
                            Ui.NumField("产线速度 (mm/s)", req.LineSpeedMmPerSec, v => UpdateReq3D(r => r with { LineSpeedMmPerSec = v }), sk, 0, null, 25),
                            Ui.NumField("单件节拍 CT (s)", req.CycleTimeSec, v => UpdateReq3D(r => r with { CycleTimeSec = v }), sk, 0.1, null, 0.1, "0.##"),
                            Ui.NumField("最大台阶/针高 h (mm)", req.StepHeightMm, v => UpdateReq3D(r => r with { StepHeightMm = v }), sk, 0.2, null, 0.5),
                            Ui.NumField("窄槽/针间距 w (mm)", req.GrooveWidthMm, v => UpdateReq3D(r => r with { GrooveWidthMm = v }), sk, 0.2, null, 0.5),
                        },
                    },
                    Ui.SelectField("被测表面材质", req.Surface, Presets.Surface3DLabels, s => UpdateReq3D(r => r with { Surface = s }), sk)),
            },
        };

        // ------------------------------------------------------------------ center
        var statusLabel = activeSol.FailCount > 0 ? $"{activeSol.FailCount} 项不达标" : activeSol.WarnCount > 0 ? $"{activeSol.WarnCount} 项预警" : "全项校核通过";
        var statusColor = activeSol.FailCount > 0 ? sk.Danger : activeSol.WarnCount > 0 ? sk.Warning : sk.Success;
        var statusIcon = activeSol.FailCount > 0 ? ArcIcons.CircleX : activeSol.WarnCount > 0 ? ArcIcons.TriangleAlert : ArcIcons.CircleCheck;

        Node kpiCell(string label, string value, string unit, string sub, string? valueColor = null) => new Div
        {
            Style = $"display:flex; flex-direction:column; gap:2px; padding:10px 14px; border-right:1px solid {sk.Border}; min-width:0;",
            Children = new NodeList
            {
                new Text(label) { Style = $"font-size:11px; color:{sk.Muted};" },
                new Div
                {
                    Style = "display:flex; flex-direction:row; align-items:baseline; gap:4px;",
                    Children = new NodeList
                    {
                        new Text(value) { Style = $"font-size:16px; font-weight:700; color:{valueColor ?? sk.Fg}; font-family:Consolas, monospace;" },
                        new Text(unit) { Style = $"font-size:11px; color:{sk.Muted};" },
                    },
                },
                new Text(sub) { Style = $"font-size:10px; color:{sk.Secondary};" },
            },
        };

        var kpiStrip = new Div
        {
            Style = $"display:grid; grid-template-columns:repeat(5, minmax(0,1fr)); background-color:{sk.Surface}; border-bottom:1px solid {sk.Border}; flex-shrink:0;",
            Children = new NodeList
            {
                kpiCell("推荐 3D 传感器", activeSol.Sensor.Model, $"×{activeSol.SensorCount}", $"{activeSol.Sensor.Brand} · {activeSol.Sensor.LightLabel}"),
                kpiCell("X / Y 点云间距", $"{Format.N(activeSol.Metrics.ActualXPitchMm, 4)} / {Format.N(activeSol.Metrics.ActualYPitchMm, 4)}", "mm", $"目标 ≤ {Format.Raw(req.TargetXYPitchMm)}mm"),
                kpiCell("Z 轴重复精度 / 裕量", $"{Format.N(activeSol.Sensor.ZRepeatabilityUm, 1)}µm", $"({Format.N(activeSol.Metrics.ZSafetyRatio, 1)}×)", $"公差 ±{Format.Raw(req.ZToleranceMm)}mm", activeSol.Metrics.ZSafetyRatio >= 5 ? sk.Success : activeSol.Metrics.ZSafetyRatio >= 2.5 ? sk.Warning : sk.Danger),
                kpiCell("遮挡盲区 / 槽宽占比", Format.N(activeSol.Metrics.ShadowLengthMm, 2), "mm", $"槽宽 {Format.Raw(req.GrooveWidthMm)}mm · α={Format.Raw(activeSol.Sensor.TriangulationAngleDeg)}°"),
                new Div
                {
                    Style = "display:flex; flex-direction:column; gap:2px; padding:10px 14px; min-width:0;",
                    Children = new NodeList
                    {
                        new Text($"3D Beta 校核 · {activeSol.TierLabel}") { Style = $"font-size:11px; color:{sk.Muted};" },
                        new Div
                        {
                            Style = "display:flex; flex-direction:row; align-items:center; gap:5px; margin-top:2px;",
                            Children = new NodeList { Ui.IconNode(statusIcon, 15, statusColor), new Text(statusLabel) { Style = $"font-size:13px; font-weight:700; color:{statusColor};" } },
                        },
                        new Text($"评分 {Format.N(activeSol.Score, 0)}/100 · 预估 ¥{Format.Money(activeSol.TotalPriceCny)}") { Style = $"font-size:10px; color:{sk.Secondary};" },
                    },
                },
            },
        };

        // toolbar
        async void Export3DReport()
        {
            try
            {
                var md = Vision3D.Format3DMarkdownReport(req, activeSol);
                var path = await Exporters.SaveBytesAsync(Root.Platform, $"3D选型评估报告_{DateTime.Now:yyyy-MM-dd}.md", "md", Encoding.UTF8.GetBytes(md), "导出 3D 报告 (.md)");
                _exportBusy.Value = path is null ? "" : $"已导出：{path}";
            }
            catch (Exception ex)
            {
                _exportBusy.Value = "导出失败：" + ex.Message;
            }
        }

        var subTab = _subTab3D.Value;
        var toolbar = new Div
        {
            Style = $"display:flex; flex-direction:row; align-items:center; gap:8px; padding:8px 14px; background-color:{sk.Surface}; border-bottom:1px solid {sk.Border}; flex-shrink:0; flex-wrap:wrap;",
            Children = new NodeList
            {
                new SegmentedControl
                {
                    Value = subTab,
                    Size = ControlSize.Small,
                    Options =
                    [
                        new SegmentedOption("checks", $"3D 工程校核清单 ({activeSol.Checks.Count})"),
                        new SegmentedOption("formulas", $"3D 换算公式与使用边界 ({activeSol.Formulas.Count})"),
                    ],
                    ValueChanged = v => _subTab3D.Value = v,
                },
                Ui.Spacer(),
                Ui.Btn("导出 3D 报告 (.md)", _ => Export3DReport(), ButtonVariant.Secondary, ControlSize.Small, ArcIcons.Download),
            },
        };

        var centerBody = new NodeList
        {
            new Div
            {
                Style = $"display:flex; flex-direction:column; align-items:center; gap:8px; padding:14px; background-color:{sk.Bg}; border-bottom:1px solid {sk.Border}; flex-shrink:0;",
                Children = new NodeList { ThreeDBlueprint(req, activeSol, sk).Build() },
            },
        };

        if (subTab == "checks")
        {
            var list = new NodeList();
            foreach (var chk in activeSol.Checks)
            {
                var c = chk;
                var color = sk.StatusColor(c.Status);
                var icon = c.Status == CheckStatus.Pass ? ArcIcons.CircleCheck : c.Status == CheckStatus.Warn ? ArcIcons.TriangleAlert : ArcIcons.CircleX;
                Node[] extra = c.Suggestion is not null
                    ? [new Text($"优化建议：{c.Suggestion}") { Style = $"font-size:11px; font-weight:600; color:{color};" }]
                    : [];
                list.Add(new Div
                {
                    Style = $"display:flex; flex-direction:row; align-items:flex-start; gap:10px; padding:11px 14px; border-bottom:1px solid {sk.BorderSubtle}; background-color:{sk.Surface};",
                    Children = new NodeList
                    {
                        Ui.IconNode(icon, 16, color),
                        new Div
                        {
                            Style = "display:flex; flex-direction:column; gap:3px; flex:1; min-width:0;",
                            Children = new NodeList
                            {
                                new Div
                                {
                                    Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px; flex-wrap:wrap;",
                                    Children = new NodeList
                                    {
                                        new Text(c.Title) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                                        new Text($"实际 {c.Actual} / 目标 {c.Target}") { Style = $"font-size:11px; color:{sk.Secondary}; font-family:Consolas, monospace;" },
                                    },
                                },
                                new Text(c.Detail) { Style = $"font-size:11px; color:{sk.Secondary};" },
                                c.Suggestion is not null ? new Text($"优化建议：{c.Suggestion}") { Style = $"font-size:11px; font-weight:600; color:{color};" } : new Div(),
                            },
                        },
                    },
                });
            }
            centerBody.Add(new Div { Style = "display:flex; flex-direction:column; flex:1; min-height:0; overflow-y:auto;", Children = list });
        }
        else
        {
            var list = new NodeList();
            foreach (var f in activeSol.Formulas)
            {
                var isWarn = f.BoundaryStatus == CheckStatus.Warn;
                var isFail = f.BoundaryStatus == CheckStatus.Fail;
                var rowChildren = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                        Children = new NodeList
                        {
                            new Text(f.Name) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; align-items:baseline; gap:4px;",
                                Children = new NodeList
                                {
                                    new Text(f.Result) { Style = $"font-size:12px; font-weight:700; color:{sk.Accent}; font-family:Consolas, monospace;" },
                                    new Text(f.Unit) { Style = $"font-size:10px; color:{sk.Muted};" },
                                },
                            },
                        },
                    },
                    new Text($"{f.Expression} → {f.Substituted}") { Style = $"font-size:11px; color:{sk.Secondary}; font-family:Consolas, monospace;" },
                    new Text($"依据：{f.Basis} ｜ 边界：{f.Boundary}") { Style = $"font-size:11px; color:{sk.Muted};" },
                };
                if (f.BoundaryWarning is not null)
                {
                    rowChildren.Add(new Text($"⚠ 越界提示：{f.BoundaryWarning}") { Style = $"font-size:11px; font-weight:600; color:{(isFail ? sk.Danger : sk.Warning)};" });
                }
                list.Add(new Div
                {
                    Style = $"display:flex; flex-direction:column; gap:3px; padding:11px 14px; border-bottom:1px solid {sk.BorderSubtle}; background-color:{(isFail ? Ui.Css(sk.T.Danger, 0.05) : isWarn ? Ui.Css(sk.T.Warning, 0.05) : sk.Surface)};",
                    Children = rowChildren,
                });
            }
            centerBody.Add(new Div { Style = "display:flex; flex-direction:column; flex:1; min-height:0; overflow-y:auto;", Children = list });
        }

        var center = new Div
        {
            Class = "vs-center",
            Children = new NodeList { kpiStrip, toolbar, new Div { Style = "flex:1; min-height:0; display:flex; flex-direction:column; overflow:hidden;", Children = centerBody } },
        };
        if (_exportBusy.Value.Length > 0)
        {
            center.Children.Add(new Div
            {
                Style = $"padding:6px 14px; font-size:11px; color:{sk.Secondary}; background-color:{sk.Surface}; border-top:1px solid {sk.Border};",
                Children = new NodeList { new Text(_exportBusy.Value) },
            });
        }

        // ------------------------------------------------------------------ right panel
        var right = new Div
        {
            Class = "vs-right",
            Style = $"background-color:{sk.Surface}; border-left:1px solid {sk.Border};",
            Children = new NodeList
            {
                new Div
                {
                    Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
                    Children = new NodeList
                    {
                        Ui.SectionTitle("3D 推荐方案对比", sk),
                        new Div
                        {
                            Style = "display:flex; flex-direction:column; gap:8px;",
                            Children = Build3DSolutionCards(sk, solutions, activeSol),
                        },
                        Ui.Field("手动指定 3D 传感器型号（锁定重算）", sk, new Select
                        {
                            Value = lockedId.Length > 0 ? lockedId : "__auto__",
                            Size = ControlSize.Small,
                            Options = Build3DSensorOptions(sensors, req.Technology),
                            ValueChanged = v =>
                            {
                                _lockedSensor3D.Value = v == "__auto__" ? "" : v;
                                _tier3D.Value = SolutionTier.Recommended;
                            },
                        }),
                    },
                },
                new Div
                {
                    Style = $"display:flex; flex-direction:column; gap:10px; padding:14px; border-bottom:1px solid {sk.Border};",
                    Children = Build3DBomSection(sk, activeSol),
                },
            },
        };

        return new Div
        {
            Class = "vs-main",
            Children = new NodeList { left, center, right },
        };
    }

    static List<SelectOption> Build3DSensorOptions(IReadOnlyList<Sensor3DSpec> sensors, Technology3D tech)
    {
        var list = new List<SelectOption> { new("__auto__", "自动推荐（按技术路线匹配最优档位）") };
        foreach (var s in sensors.Where(s => s.Technology == tech))
        {
            list.Add(new SelectOption(s.Id, $"[{s.Brand.Split(' ')[0]}] {s.Model} · {s.LightLabel} · {Format.Raw(s.ZRepeatabilityUm)}µm"));
        }
        return list;
    }

    NodeList Build3DSolutionCards(Skin sk, IReadOnlyList<Solution3DEvaluation> solutions, Solution3DEvaluation activeSol)
    {
        var list = new NodeList();
        foreach (var s in solutions)
        {
            var sol = s;
            var active = s.Tier == activeSol.Tier && s.Sensor.Id == activeSol.Sensor.Id;
            var statusColor = s.FailCount > 0 ? sk.Danger : s.WarnCount > 0 ? sk.Warning : sk.Success;
            list.Add(new Div
            {
                Style = $"display:flex; flex-direction:column; gap:4px; padding:10px; border:1px solid {(active ? sk.Accent : sk.Border)}; border-radius:{Ui.N(sk.RadiusControl)}px; background-color:{(active ? sk.AccentSubtle : sk.Bg)}; cursor:pointer;",
                OnClick = _ => _tier3D.Value = sol.Tier,
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:8px;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; align-items:center; gap:6px;",
                                Children = new NodeList
                                {
                                    new Text(s.TierLabel) { Style = $"font-size:12px; font-weight:600; color:{sk.Fg};" },
                                    new Badge { Variant = BadgeVariant.Accent, Children = [new Text($"{Format.N(s.Score, 0)}分")] },
                                },
                            },
                            new Text($"¥{Format.Money(s.TotalPriceCny)}") { Style = $"font-size:12px; font-weight:700; color:{sk.Fg}; font-family:Consolas, monospace;" },
                        },
                    },
                    new Text($"{s.Sensor.Model} ×{s.SensorCount} · {s.Sensor.LightLabel}") { Style = $"font-size:11px; color:{sk.Secondary};" },
                    new Div
                    {
                        Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between; gap:6px;",
                        Children = new NodeList
                        {
                            new Text($"ΔX {Format.N(s.Metrics.ActualXPitchMm, 4)} · ΔY {Format.N(s.Metrics.ActualYPitchMm, 4)} · Z {Format.N(s.Sensor.ZRepeatabilityUm, 1)}µm")
                            {
                                Style = $"font-size:10px; color:{sk.Muted}; font-family:Consolas, monospace;",
                            },
                            new Text($"{(s.FailCount > 0 ? $"{s.FailCount}异常" : s.WarnCount > 0 ? $"{s.WarnCount}预警" : "全过")}") { Style = $"font-size:10px; font-weight:600; color:{statusColor};" },
                        },
                    },
                },
            });
        }
        return list;
    }

    static NodeList Build3DBomSection(Skin sk, Solution3DEvaluation sol)
    {
        var list = new NodeList
        {
            new Div
            {
                Style = "display:flex; flex-direction:row; align-items:center; justify-content:space-between;",
                Children = new NodeList
                {
                    Ui.SectionTitle("3D 工位参考 BOM 明细", sk),
                    new Text($"¥{Format.Money(sol.TotalPriceCny)}") { Style = $"font-size:12px; font-weight:700; color:{sk.Accent}; font-family:Consolas, monospace;" },
                },
            },
        };
        list.AddRange(Build3DBomList(sk, sol));
        return list;
    }

    static NodeList Build3DBomList(Skin sk, Solution3DEvaluation sol)
    {
        var list = new NodeList();
        foreach (var item in sol.Bom)
        {
            list.Add(new Div
            {
                Style = $"display:flex; flex-direction:row; align-items:flex-start; justify-content:space-between; gap:8px; padding:7px 0; border-top:1px solid {sk.BorderSubtle};",
                Children = new NodeList
                {
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; gap:2px; flex:1; min-width:0;",
                        Children = new NodeList
                        {
                            new Div
                            {
                                Style = "display:flex; flex-direction:row; gap:4px; flex-wrap:wrap;",
                                Children = new NodeList
                                {
                                    new Text($"[{item.Category}]") { Style = $"font-size:11px; color:{sk.Muted};" },
                                    new Text(item.Model) { Style = $"font-size:11px; font-weight:500; color:{sk.Fg};" },
                                },
                            },
                            new Text(item.SpecSummary) { Style = $"font-size:10px; color:{sk.Muted};" },
                        },
                    },
                    new Div
                    {
                        Style = "display:flex; flex-direction:column; align-items:flex-end; gap:1px;",
                        Children = new NodeList
                        {
                            new Text($"¥{Format.Money(item.SubtotalCny)}") { Style = $"font-size:11px; color:{sk.Fg}; font-family:Consolas, monospace;" },
                            new Text($"×{Format.Raw(item.Quantity)}") { Style = $"font-size:10px; color:{sk.Muted};" },
                        },
                    },
                },
            });
        }
        return list;
    }
}

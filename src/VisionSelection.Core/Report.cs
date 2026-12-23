using System.Text;
using static VisionSelection.Core.Format;

namespace VisionSelection.Core;

public static class Report
{
    public static ProjectSummaryReport BuildProjectReport(VisionProject project, HardwareCatalog catalog)
    {
        var stations = new List<StationEvaluationBundle>();
        foreach (var st in project.Stations)
        {
            var calc = Optics.CalculateOpticalRequirements(st.Requirement);
            var lighting = Lighting.RecommendLighting(st.Requirement, calc);
            var solutions = Matcher.GenerateSolutions(st.Requirement, calc, lighting, catalog, st.LockedHardware);
            var selected =
                solutions.FirstOrDefault(s => s.Tier == st.SelectedTier)
                ?? solutions.FirstOrDefault(s => s.Tier == SolutionTier.Recommended)
                ?? solutions[0];
            stations.Add(new StationEvaluationBundle
            {
                StationId = st.Id,
                StationCode = st.Code,
                StationName = st.Name,
                Requirement = st.Requirement,
                Calc = calc,
                Lighting = lighting,
                Solution = selected,
                Notes = st.Notes,
            });
        }

        var consolidatedBom = new List<BomLineItem>();
        var indexByKey = new Dictionary<string, int>();
        foreach (var st in stations)
        {
            foreach (var item in st.Solution.Bom)
            {
                var key = $"{item.Category}|{item.Brand}|{item.Model}";
                if (indexByKey.TryGetValue(key, out var idx))
                {
                    var existing = consolidatedBom[idx];
                    consolidatedBom[idx] = existing with
                    {
                        Quantity = existing.Quantity + item.Quantity,
                        SubtotalCny = existing.SubtotalCny + item.SubtotalCny,
                    };
                }
                else
                {
                    indexByKey[key] = consolidatedBom.Count;
                    consolidatedBom.Add(item);
                }
            }
        }

        var grandTotalCny = consolidatedBom.Sum(i => i.SubtotalCny);
        var infrastructure = Infrastructure.PlanLineInfrastructure(stations);
        var turnkeyTotalCny = grandTotalCny + infrastructure.InfraTotalCny;

        return new ProjectSummaryReport
        {
            Project = project,
            Stations = stations,
            ConsolidatedBom = consolidatedBom,
            GrandTotalCny = grandTotalCny,
            Infrastructure = infrastructure,
            TurnkeyTotalCny = turnkeyTotalCny,
        };
    }

    public static string FormatStationMarkdownReport(
        string stationName,
        Requirement req,
        OpticalCalculation calc,
        LightingRecommendation lighting,
        CandidateEvaluation sol)
    {
        var lines = new List<string>
        {
            $"# 机器视觉方案选型评估报告 — {stationName}",
            "",
            $"> 生成时间：{DateTime.Now:yyyy/M/d HH:mm:ss} · 推荐档位：**{sol.TierLabel}**（综合评分 {N(sol.Score, 0)}/100）",
            "",
            "## 1. 工艺与检测需求摘要",
            $"- **应用场景**：{Presets.ApplicationLabels[req.Application]} / {Presets.AcquisitionLabels[req.AcquisitionMode]}",
            $"- **被测物尺寸**：{Raw(req.WorkpieceLengthMm)} × {Raw(req.WorkpieceWidthMm)} mm（高度差 {Raw(req.WorkpieceHeightDiffMm)} mm），设计视场 {N(calc.FovXMm, 2)} × {N(calc.FovYMm, 2)} mm",
            $"- **精度要求**：单像素目标 ≤ {N(calc.RequiredPixelResMm, 4)} mm/px（最小特征 {Raw(req.MinFeatureMm)} mm / {Raw(req.PixelsPerFeature)} px 覆盖）",
            $"- **工件材质与特征**：{Presets.MaterialLabels[req.Material]} / {Presets.FeatureLabels[req.FeatureType]}",
            $"- **空间与节拍**：目标 WD {Raw(req.WorkingDistanceMm)} mm（限高 {(req.MaxInstallHeightMm > 0 ? $"{Raw(req.MaxInstallHeightMm)} mm" : "不限")}），节拍 {Raw(req.CycleTimeSec)}s{(req.LineSpeedMmPerSec > 0 ? $"，线速 {Raw(req.LineSpeedMmPerSec)} mm/s" : "")}",
            "",
            "## 2. 推荐配置与光学核算指标",
            $"- **工业相机**：{sol.Camera.Brand} `{sol.Camera.Model}` × {sol.CameraCount}",
            $"- **工业镜头**：{sol.Lens.Brand} `{sol.Lens.Model}` × {sol.CameraCount}",
            $"- **主视觉光源**：{sol.Light.Brand} `{sol.Light.Model}`（{lighting.PrimaryLabel} / {lighting.ColorLabel}）",
        };
        if (sol.SecondaryLight is not null)
        {
            lines.Add($"- **分时辅光源**：{sol.SecondaryLight.Brand} `{sol.SecondaryLight.Model}`（{lighting.SecondaryLabel}）");
        }
        lines.AddRange(
        [
            $"- **实际单像素精度**：`{N(sol.Metrics.ActualPixelResMm, 5)} mm/px`（倍率 {N(sol.Metrics.Magnification, 4)}x · 视野利用率 {N(sol.Metrics.FovUtilizationPct, 1)}%）",
            $"- **实际视野与工作距离**：{N(sol.Metrics.ActualFovXMm, 1)} × {N(sol.Metrics.ActualFovYMm, 1)} mm @ WD {N(sol.Metrics.ActualWdMm, 1)} mm（总高 {N(sol.Metrics.TotalStackHeightMm, 1)} mm）",
            $"- **景深与衍射**：DoF {N(sol.Metrics.DofMm, 2)} mm · 艾里斑 {N(sol.Metrics.AiryDiskUm, 2)} µm · 奈奎斯特 {N(sol.Metrics.NyquistLpMm, 1)} lp/mm",
            $"- **相对进光量校核**：相对照度指数 **{N(sol.Illumination.RelativeExposureIndex, 1)}**（{sol.Illumination.VerdictLabel}）",
            $"- **测量误差链预算**：RSS 合成误差 ±{N(sol.ErrorBudget.RssTotalErrorMm, 5)} mm vs 目标公差 ±{N(sol.ErrorBudget.TargetToleranceMm, 4)} mm（安全系数 {N(sol.ErrorBudget.SafetyRatio, 2)}×）；推荐标定板 {sol.ErrorBudget.CalibrationBoard.GridCols}×{sol.ErrorBudget.CalibrationBoard.GridRows} ({Raw(sol.ErrorBudget.CalibrationBoard.CellPitchMm)}mm 格距)",
            $"- **接口与带宽**：{sol.Camera.Interface} 占用 {N(sol.Metrics.BandwidthMBps, 1)} / {Raw(sol.Metrics.InterfaceMaxMBps)} MB/s ({N(sol.Metrics.BandwidthUtilizationPct, 1)}%)",
            "",
            "## 3. 工程校核结论",
        ]);
        lines.AddRange(sol.Checks.Select(c =>
            $"- [{(c.Status == CheckStatus.Pass ? "通过" : c.Status == CheckStatus.Warn ? "预警" : "不达标")}] **{c.Title}**：实际 {c.Actual}（要求 {c.Target}）— {c.Detail}{(c.Suggestion is not null ? $" 建议：{c.Suggestion}" : "")}"));
        lines.Add("");
        lines.Add("## 4. 打光策略与打样 Checklist");
        lines.AddRange(lighting.Rationale.Select(r => $"- {r}"));
        if (lighting.EliminatedTypes.Count > 0)
        {
            lines.Add("");
            lines.Add("**因现场约束排除的光源：**");
            lines.AddRange(lighting.EliminatedTypes.Select(e => $"- ~~{e.Label}~~：{e.Reason}"));
        }
        if (lighting.RiskTips.Count > 0)
        {
            lines.Add("");
            lines.Add("**现场风险提示：**");
            lines.AddRange(lighting.RiskTips.Select(t => $"- {t}"));
        }
        lines.Add("");
        lines.Add("**现场打样验证清单：**");
        lines.AddRange(lighting.SamplingChecklist.Select(s => $"- [ ] {s}"));
        lines.Add("");
        lines.Add("## 5. 硬件 BOM 报价明细（参考价）");
        lines.Add("| 类别 | 品牌 | 型号/名称 | 规格摘要 | 数量 | 参考单价(¥) | 小计(¥) |");
        lines.Add("| :--- | :--- | :--- | :--- | ---: | ---: | ---: |");
        lines.AddRange(sol.Bom.Select(b =>
            $"| {b.Category} | {b.Brand} | {b.Model} | {b.SpecSummary} | {Raw(b.Quantity)} | {Raw(b.UnitPriceCny)} | {Raw(b.SubtotalCny)} |"));
        lines.Add("");
        lines.Add($"**工位预估总价：¥{Money(sol.TotalPriceCny)}**");

        return string.Join("\n", lines);
    }

    public static string FormatBomCsv(IReadOnlyList<BomLineItem> bom)
    {
        string[] header = ["类别", "品牌", "型号/名称", "规格摘要", "数量", "参考单价(CNY)", "小计(CNY)", "备注"];
        static string Escape(string? v)
        {
            var str = v ?? "";
            return str.IndexOfAny(['"', ',', '\n']) >= 0 ? $"\"{str.Replace("\"", "\"\"")}\"" : str;
        }
        var rows = bom.Select(b => string.Join(",", new[]
        {
            Escape(b.Category),
            Escape(b.Brand),
            Escape(b.Model),
            Escape(b.SpecSummary),
            Raw(b.Quantity),
            Raw(b.UnitPriceCny),
            Raw(b.SubtotalCny),
            Escape(b.Note),
        }));
        var sb = new StringBuilder();
        sb.Append('\uFEFF');
        sb.Append(string.Join(",", header));
        sb.Append('\n');
        sb.Append(string.Join("\n", rows));
        return sb.ToString();
    }
}

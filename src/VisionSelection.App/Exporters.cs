using System.IO.Compression;
using System.Text;
using AwAUI.Platform;

namespace VisionSelection.App;

/// <summary>导出服务：多表 Excel BOM (.xlsx)、Word 方案书 (.docx)、打印版 HTML/PDF 报告、Markdown 与 CSV。零外部依赖手写 OOXML。</summary>
public static class Exporters
{
    // ===================================================================
    // 通用保存（使用 AwAUI 平台文件选择器）
    // ===================================================================
    public static async Task<string?> SaveBytesAsync(PlatformServices platform, string suggestedName, string ext, byte[] data, string title)
    {
        try
        {
            var save = await platform.Files.PickSaveFileAsync(new FilePickerOptions
            {
                Title = title,
                SuggestedFileName = suggestedName,
                DefaultExtension = ext,
            });
            if (save.Status != PickerStatus.Ok || save.Value is null) return null;
            await using var stream = await save.Value.OpenWriteAsync();
            await stream.WriteAsync(data);
            await stream.FlushAsync();
            return save.Value.Path ?? suggestedName;
        }
        catch
        {
            return null;
        }
    }

    // ===================================================================
    // XLSX writer (multi-sheet, inline strings)
    // ===================================================================
    public sealed class XlsxBuilder
    {
        readonly List<(string Name, List<string> Headers, List<List<object?>> Rows, double[]? Widths)> _sheets = new();

        public void AddSheet(string name, IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows, double[]? widths = null)
        {
            _sheets.Add((name, headers.ToList(), rows.Select(r => r.ToList()).ToList(), widths));
        }

        static string XmlEsc(string s) => System.Security.SecurityElement.Escape(s) ?? "";

        static string ColName(int idx)
        {
            var sb = new StringBuilder();
            var n = idx + 1;
            while (n > 0)
            {
                var rem = (n - 1) % 26;
                sb.Insert(0, (char)('A' + rem));
                n = (n - 1) / 26;
            }
            return sb.ToString();
        }

        static string SheetXml(List<string> headers, List<List<object?>> rows, double[]? widths)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            if (widths is not null && widths.Length > 0)
            {
                sb.Append("<cols>");
                for (var i = 0; i < widths.Length; i++) sb.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{widths[i].ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
                sb.Append("</cols>");
            }
            sb.Append("<sheetData>");
            void AppendRow(int rowIdx, IReadOnlyList<object?> cells)
            {
                sb.Append($"<row r=\"{rowIdx}\">");
                for (var c = 0; c < cells.Count; c++)
                {
                    var cellRef = ColName(c) + rowIdx;
                    var v = cells[c];
                    if (v is null) { sb.Append($"<c r=\"{cellRef}\"/>"); continue; }
                    if (v is double d)
                    {
                        sb.Append($"<c r=\"{cellRef}\"><v>{d.ToString("G15", CultureInfo.InvariantCulture)}</v></c>");
                    }
                    else if (v is int i)
                    {
                        sb.Append($"<c r=\"{cellRef}\"><v>{i}</v></c>");
                    }
                    else if (v is bool b)
                    {
                        sb.Append($"<c r=\"{cellRef}\" t=\"b\"><v>{(b ? 1 : 0)}</v></c>");
                    }
                    else
                    {
                        sb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{XmlEsc(v.ToString() ?? "")}</t></is></c>");
                    }
                }
                sb.Append("</row>");
            }
            AppendRow(1, headers.Cast<object?>().ToList());
            for (var r = 0; r < rows.Count; r++) AppendRow(r + 2, rows[r]);
            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        static string SafeSheetName(string name)
        {
            var cleaned = new string(name.Select(ch => "\\/?*[]:".Contains(ch) ? '_' : ch).ToArray());
            if (cleaned.Length == 0) cleaned = "Sheet";
            if (cleaned.Length > 31) cleaned = cleaned[..31];
            return cleaned;
        }

        public byte[] Build()
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                void AddEntry(string path, string content)
                {
                    var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
                    using var s = entry.Open();
                    var bytes = Encoding.UTF8.GetBytes(content);
                    s.Write(bytes, 0, bytes.Length);
                }

                var sheetNames = _sheets.Select((s, i) => SafeSheetName(s.Name + (s.Name.Length > 31 ? "" : ""))).ToList();
                // ensure uniqueness
                for (var i = 0; i < sheetNames.Count; i++)
                {
                    var baseName = sheetNames[i];
                    var suffix = 1;
                    while (sheetNames.Take(i).Contains(sheetNames[i])) sheetNames[i] = SafeSheetName(baseName[..Math.Min(baseName.Length, 28)] + "_" + (++suffix));
                }

                var ct = new StringBuilder();
                ct.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
                ct.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
                ct.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
                ct.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
                for (var i = 0; i < _sheets.Count; i++)
                    ct.Append($"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
                ct.Append("</Types>");
                AddEntry("[Content_Types].xml", ct.ToString());
                AddEntry("_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");

                var wb = new StringBuilder();
                wb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
                for (var i = 0; i < sheetNames.Count; i++)
                    wb.Append($"<sheet name=\"{XmlEsc(sheetNames[i])}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
                wb.Append("</sheets></workbook>");
                AddEntry("xl/workbook.xml", wb.ToString());

                var rels = new StringBuilder();
                rels.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
                for (var i = 0; i < _sheets.Count; i++)
                    rels.Append($"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>");
                rels.Append("</Relationships>");
                AddEntry("xl/_rels/workbook.xml.rels", rels.ToString());

                for (var i = 0; i < _sheets.Count; i++)
                {
                    var sh = _sheets[i];
                    AddEntry($"xl/worksheets/sheet{i + 1}.xml", SheetXml(sh.Headers, sh.Rows, sh.Widths));
                }
            }
            return ms.ToArray();
        }
    }

    // ===================================================================
    // Excel BOM (.xlsx) —— 对应原 exportProjectExcelBom
    // ===================================================================
    public static byte[] BuildProjectExcelBom(ProjectSummaryReport report)
    {
        var wb = new XlsxBuilder();

        // Sheet 1: 整线BOM汇总
        var summaryRows = new List<List<object?>>();
        for (var i = 0; i < report.ConsolidatedBom.Count; i++)
        {
            var item = report.ConsolidatedBom[i];
            summaryRows.Add([i + 1, item.Category, item.Brand, item.Model, item.SpecSummary, item.Quantity, item.UnitPriceCny, item.SubtotalCny, item.Note ?? ""]);
        }
        summaryRows.Add([null, "合计", "", $"共 {report.Stations.Count} 个视觉工位", "", report.ConsolidatedBom.Sum(x => x.Quantity), null, report.GrandTotalCny, "参考预算价（不含税/不含工控机与现场调试）"]);
        wb.AddSheet("整线BOM汇总", ["序号", "类别", "品牌", "型号 / 名称", "规格参数摘要", "总数量", "参考单价(¥)", "小计(¥)", "备注"], summaryRows,
            [6, 12, 20, 24, 46, 8, 13, 13, 26]);

        // Sheet 2: 各工位光学摘要
        var stationRows = report.Stations.Select(st => (IEnumerable<object?>)
        [
            st.StationCode, st.StationName, Presets.ApplicationLabels[st.Requirement.Application], Presets.AcquisitionLabels[st.Requirement.AcquisitionMode],
            $"{Format.N(st.Calc.FovXMm, 2)} × {Format.N(st.Calc.FovYMm, 2)}",
            st.Solution.Metrics.ActualPixelResMm,
            st.Solution.Metrics.ActualWdMm,
            st.Solution.Metrics.DofMm,
            $"{st.Solution.Camera.Brand} {st.Solution.Camera.Model} ×{st.Solution.CameraCount}",
            $"{st.Solution.Lens.Brand} {st.Solution.Lens.Model}",
            $"{st.Solution.Light.Brand} {st.Solution.Light.Model}",
            $"{st.Solution.PassCount}通过 / {st.Solution.WarnCount}预警 / {st.Solution.FailCount}异常",
            st.Solution.TotalPriceCny,
        ]).ToList();
        wb.AddSheet("各工位光学摘要", ["工位编号", "工位名称", "应用场景", "采集模式", "设计视野(mm)", "实际精度(mm/px)", "工作距离WD(mm)", "景深DoF(mm)", "推荐相机", "推荐镜头", "推荐光源", "校核结果", "工位小计(¥)"], stationRows,
            [10, 22, 16, 14, 16, 15, 15, 12, 30, 26, 26, 20, 14]);

        // Sheet 3: 整线工控机与配套算力
        var infra = report.Infrastructure;
        var infraRows = new List<List<object?>>();
        for (var i = 0; i < infra.InfraBom.Count; i++)
        {
            var item = infra.InfraBom[i];
            infraRows.Add([i + 1, item.Category, item.Brand, item.Model, item.SpecSummary, item.Quantity, item.UnitPriceCny, item.SubtotalCny]);
        }
        infraRows.Add([null, "整线汇总", "", $"视觉核心 ¥{Format.Money(report.GrandTotalCny)} + 配套 ¥{Format.Money(infra.InfraTotalCny)}",
            $"总带宽 {Format.N(infra.TotalBandwidthMBps, 1)}MB/s · 24V负载 {Format.N(infra.PowerBudget.TotalLoadW, 1)}W",
            infra.InfraBom.Sum(x => x.Quantity), null, report.TurnkeyTotalCny]);
        wb.AddSheet("整线工控机与配套算力", ["序号", "类别", "品牌", "型号 / 推荐配置", "规划依据与规格", "数量", "参考单价(¥)", "小计(¥)"], infraRows,
            [6, 14, 18, 32, 48, 8, 13, 14]);

        // Per-station BOM sheets
        foreach (var st in report.Stations)
        {
            var rows = st.Solution.Bom.Select((b, i) => (IEnumerable<object?>)
            [
                i + 1, b.Category, b.Brand, b.Model, b.SpecSummary, b.Quantity, b.UnitPriceCny, b.SubtotalCny, b.Note ?? "",
            ]).ToList();
            var safeSheetName = $"{st.StationCode}_{st.StationName}";
            if (safeSheetName.Length > 28) safeSheetName = safeSheetName[..28];
            wb.AddSheet(safeSheetName, ["序号", "类别", "品牌", "型号", "规格摘要", "数量", "参考单价(¥)", "小计(¥)", "备注"], rows,
                [6, 12, 18, 24, 46, 8, 12, 12, 22]);
        }

        return wb.Build();
    }

    // ===================================================================
    // DOCX writer (minimal OOXML: paragraphs + tables)
    // ===================================================================
    sealed class DocxBuilder
    {
        readonly StringBuilder _body = new();
        const string Font = "Microsoft YaHei";

        static string X(string s) => System.Security.SecurityElement.Escape(s) ?? "";

        void Run(StringBuilder sb, string text, int halfPointSize = 20, bool bold = false, string color = "0F172A")
        {
            sb.Append("<w:r><w:rPr>");
            sb.Append($"<w:rFonts w:ascii=\"{Font}\" w:eastAsia=\"{Font}\" w:hAnsi=\"{Font}\"/>");
            if (bold) sb.Append("<w:b/>");
            sb.Append($"<w:color w:val=\"{color}\"/><w:sz w:val=\"{halfPointSize}\"/><w:szCs w:val=\"{halfPointSize}\"/>");
            sb.Append("</w:rPr>");
            sb.Append($"<w:t xml:space=\"preserve\">{X(text)}</w:t></w:r>");
        }

        public void Paragraph(string text, int halfPointSize = 20, bool bold = false, string color = "0F172A", int before = 0, int after = 80)
        {
            _body.Append("<w:p><w:pPr>");
            _body.Append($"<w:spacing w:before=\"{before}\" w:after=\"{after}\"/>");
            _body.Append("</w:pPr>");
            Run(_body, text, halfPointSize, bold, color);
            _body.Append("</w:p>");
        }

        public void Table(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows, IReadOnlyList<int>? widths = null, string headerFill = "EFF6FF")
        {
            var totalW = 9360;
            var cols = headers.Count;
            var colW = widths ?? Enumerable.Repeat(totalW / Math.Max(1, cols), cols).ToArray();

            _body.Append("<w:tbl><w:tblPr><w:tblW w:w=\"5000\" w:type=\"pct\"/>");
            _body.Append("<w:tblBorders>");
            foreach (var side in new[] { "top", "left", "bottom", "right", "insideH", "insideV" })
                _body.Append($"<w:{side} w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"CBD5E1\"/>");
            _body.Append("</w:tblBorders></w:tblPr><w:tblGrid>");
            foreach (var w in colW) _body.Append($"<w:gridCol w:w=\"{w}\"/>");
            _body.Append("</w:tblGrid>");

            void Row(IReadOnlyList<string> cells, bool header)
            {
                _body.Append("<w:tr>");
                for (var i = 0; i < cells.Count; i++)
                {
                    _body.Append("<w:tc><w:tcPr>");
                    _body.Append($"<w:tcW w:w=\"{colW[Math.Min(i, colW.Count - 1)]}\" w:type=\"dxa\"/>");
                    if (header) _body.Append($"<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{headerFill}\"/>");
                    _body.Append("</w:tcPr><w:p><w:pPr><w:spacing w:after=\"20\"/></w:pPr>");
                    Run(_body, cells[i], 19, header, "0F172A");
                    _body.Append("</w:p></w:tc>");
                }
                _body.Append("</w:tr>");
            }

            Row(headers, true);
            foreach (var r in rows) Row(r, false);
            _body.Append("</w:tbl>");
            _body.Append("<w:p><w:pPr><w:spacing w:after=\"60\"/></w:pPr></w:p>");
        }

        public byte[] Build()
        {
            var documentXml = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>"
                + "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>"
                + _body
                + "<w:sectPr><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1134\" w:header=\"720\" w:footer=\"720\" w:gutter=\"0\"/></w:sectPr>"
                + "</w:body></w:document>";

            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                void Add(string path, string content)
                {
                    var e = zip.CreateEntry(path, CompressionLevel.Optimal);
                    using var s = e.Open();
                    var b = Encoding.UTF8.GetBytes(content);
                    s.Write(b, 0, b.Length);
                }
                Add("[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/></Types>");
                Add("_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
                Add("word/document.xml", documentXml);
            }
            return ms.ToArray();
        }
    }

    // ===================================================================
    // Word 方案书 (.docx) —— 对应原 exportProjectWordDocx
    // ===================================================================
    public static byte[] BuildProjectWordDocx(ProjectSummaryReport report)
    {
        var doc = new DocxBuilder();
        doc.Paragraph($"{report.Project.Name} — 机器视觉方案选型评估报告", 32, true, "0F172A", 0, 120);
        doc.Paragraph(
            $"客户名称：{report.Project.Customer}    |    负责人：{report.Project.Owner}    |    生成日期：{DateTime.Now:yyyy/M/d}    |    工位数：{report.Stations.Count}    |    整线参考预算：¥{Format.Money(report.GrandTotalCny)}",
            20, false, "475569", 0, 200);

        var idx = 0;
        foreach (var st in report.Stations)
        {
            idx++;
            doc.Paragraph($"{idx}. [{st.StationCode}] {st.StationName}（{st.Solution.TierLabel} · 评分 {Format.N(st.Solution.Score, 0)}/100）", 26, true, "0F172A", 260, 100);
            doc.Paragraph($"应用场景：{Presets.ApplicationLabels[st.Requirement.Application]} / {Presets.AcquisitionLabels[st.Requirement.AcquisitionMode]}；材质与特征：{Presets.MaterialLabels[st.Requirement.Material]} / {Presets.FeatureLabels[st.Requirement.FeatureType]}", 20, false, "334155");
            doc.Table(
                ["核心光学参数", "核算结果", "硬件选型推荐", "规格摘要"],
                [
                    ["实际视场 FOV", $"{Format.N(st.Solution.Metrics.ActualFovXMm, 1)} × {Format.N(st.Solution.Metrics.ActualFovYMm, 1)} mm", "工业相机", $"{st.Solution.Camera.Brand} {st.Solution.Camera.Model} ×{st.Solution.CameraCount}"],
                    ["单像素精度 / 倍率", $"{Format.N(st.Solution.Metrics.ActualPixelResMm, 5)} mm/px ({Format.N(st.Solution.Metrics.Magnification, 4)}x)", "工业镜头", $"{st.Solution.Lens.Brand} {st.Solution.Lens.Model}"],
                    ["工作距离 / 总安装高", $"WD {Format.N(st.Solution.Metrics.ActualWdMm, 1)} mm / 总高 {Format.N(st.Solution.Metrics.TotalStackHeightMm, 1)} mm", "视觉光源", $"{st.Solution.Light.Brand} {st.Solution.Light.Model} ({st.Lighting.PrimaryLabel})"],
                    ["景深 DoF / 相对进光指数", $"{Format.N(st.Solution.Metrics.DofMm, 2)} mm · 进光 {Format.N(st.Solution.Illumination.RelativeExposureIndex, 1)} ({st.Solution.Illumination.VerdictLabel.Split(' ')[0]})", "接口带宽 / 工位预算", $"{Format.N(st.Solution.Metrics.BandwidthMBps, 1)}/{Format.Raw(st.Solution.Metrics.InterfaceMaxMBps)} MB/s · ¥{Format.Money(st.Solution.TotalPriceCny)}"],
                    ["测量误差链 RSS", $"±{Format.N(st.Solution.ErrorBudget.RssTotalErrorMm, 4)} mm (公差 ±{Format.Raw(st.Solution.ErrorBudget.TargetToleranceMm)}mm · {Format.N(st.Solution.ErrorBudget.SafetyRatio, 2)}×)", "推荐标定板", $"{st.Solution.ErrorBudget.CalibrationBoard.GridCols}×{st.Solution.ErrorBudget.CalibrationBoard.GridRows} ({Format.Raw(st.Solution.ErrorBudget.CalibrationBoard.CellPitchMm)}mm格距 · ±{st.Solution.ErrorBudget.CalibrationBoard.AccuracyGradeUm}µm)"],
                ],
                [2300, 2900, 2100, 2060]);

            doc.Paragraph("工程校核与打光建议：", 20, true, "0F172A", 120, 60);
            foreach (var c in st.Solution.Checks)
            {
                doc.Paragraph($"• [{(c.Status == CheckStatus.Pass ? "通过" : c.Status == CheckStatus.Warn ? "预警" : "不达标")}] {c.Title}：{c.Actual}（目标 {c.Target}）— {c.Detail}", 19, false, "0F172A", 0, 30);
            }
            foreach (var r in st.Lighting.Rationale)
            {
                doc.Paragraph($"• 打光依据：{r}", 19, false, "334155", 0, 30);
            }
        }

        var infra = report.Infrastructure;
        doc.Paragraph($"整线配套工控机、采集卡与 24V 电源规划（配套预算 ¥{Format.Money(infra.InfraTotalCny)} · 整线总计 ¥{Format.Money(report.TurnkeyTotalCny)}）", 24, true, "0F172A", 280, 100);
        doc.Table(
            ["配套类别", "推荐型号 / 档位", "规划依据与规格", "数量", "参考小计(¥)"],
            infra.InfraBom.Select(i => (IReadOnlyList<string>)[i.Category, i.Model, i.SpecSummary, Format.Raw(i.Quantity), Format.Money(i.SubtotalCny)]).ToList(),
            [1600, 2600, 3400, 700, 1060]);

        doc.Paragraph($"整线视觉核心 BOM 汇总清单（视觉核心参考价：¥{Format.Money(report.GrandTotalCny)}）", 26, true, "0F172A", 280, 100);
        doc.Table(
            ["类别", "品牌", "型号 / 名称", "规格摘要", "数量", "参考小计(¥)"],
            report.ConsolidatedBom.Select(i => (IReadOnlyList<string>)[i.Category, i.Brand, i.Model, i.SpecSummary, Format.Raw(i.Quantity), Format.Money(i.SubtotalCny)]).ToList(),
            [1100, 1400, 1900, 3200, 660, 1100],
            "F1F5F9");

        return doc.Build();
    }

    // ===================================================================
    // 打印版 HTML 报告（浏览器打印/另存 PDF） —— 对应原 openPrintablePdfReport
    // ===================================================================
    public static string BuildPrintableHtml(ProjectSummaryReport report, string? activeSvgMarkup)
    {
        var sb = new StringBuilder();
        static string H(string s) => System.Net.WebUtility.HtmlEncode(s);

        sb.Append("<!doctype html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"/>");
        sb.Append($"<title>{H(report.Project.Name)} - 视觉方案选型评估报告</title>");
        sb.Append("<style>");
        sb.Append("body{font-family:'Microsoft YaHei','PingFang SC',sans-serif;color:#0f172a;margin:28px;line-height:1.5;}");
        sb.Append("header{border-bottom:2px solid #0b63ce;padding-bottom:12px;margin-bottom:20px;display:flex;justify-content:space-between;align-items:flex-end;}");
        sb.Append("h1{font-size:20px;margin:0;} h2{font-size:15px;margin:22px 0 8px;border-left:3px solid #0b63ce;padding-left:8px;}");
        sb.Append(".meta{font-size:12px;color:#475569;margin:4px 0 10px;}");
        sb.Append(".badge{font-size:11px;background:#e8f1fc;color:#0b63ce;padding:2px 8px;border-radius:4px;font-weight:600;margin-left:6px;}");
        sb.Append(".grid-metrics{display:grid;grid-template-columns:repeat(3,1fr);gap:8px;margin-bottom:12px;}");
        sb.Append(".grid-metrics div{border:1px solid #dce3ec;padding:8px 10px;border-radius:4px;}");
        sb.Append(".grid-metrics label{display:block;font-size:11px;color:#64748b;} .grid-metrics strong{font-size:13px;font-family:Consolas,monospace;}");
        sb.Append(".svg-box{border:1px solid #dce3ec;border-radius:4px;padding:8px;margin:12px 0;text-align:center;background:#fafcff;} .svg-box svg{max-height:280px;width:100%;}");
        sb.Append("table{width:100%;border-collapse:collapse;font-size:11.5px;margin:10px 0;} th,td{border:1px solid #cbd5e1;padding:6px 8px;text-align:left;} th{background:#f1f5f9;}");
        sb.Append(".checks{font-size:11.5px;padding-left:18px;margin:8px 0;} .checks li.pass{color:#065f46;} .checks li.warn{color:#92400e;} .checks li.fail{color:#9f1239;}");
        sb.Append(".total-bar{margin-top:20px;padding:12px 16px;background:#f8fafc;border:1px solid #cbd5e1;font-size:14px;font-weight:700;display:flex;justify-content:space-between;}");
        sb.Append("@media print{body{margin:10mm;} .no-print{display:none;}}");
        sb.Append("</style></head><body>");
        sb.Append("<div class=\"no-print\" style=\"margin-bottom:14px;text-align:right;\"><button onclick=\"window.print()\" style=\"background:#0b63ce;color:#fff;border:none;padding:8px 16px;border-radius:4px;cursor:pointer;font-size:13px;\">打印 / 另存为 PDF</button></div>");
        sb.Append("<header><div><h1>" + H(report.Project.Name) + " · 机器视觉选型评估报告</h1>");
        sb.Append($"<div class=\"meta\">客户：{H(report.Project.Customer)} · 负责人：{H(report.Project.Owner)} · 日期：{DateTime.Now:yyyy/M/d}</div></div>");
        sb.Append("<div style=\"font-size:12px;color:#0b63ce;font-weight:700;\">VisionSelection Engineering Report</div></header>");

        for (var idx = 0; idx < report.Stations.Count; idx++)
        {
            var st = report.Stations[idx];
            var sol = st.Solution;
            sb.Append("<section class=\"station\">");
            sb.Append($"<h2>{idx + 1}. [{H(st.StationCode)}] {H(st.StationName)} <span class=\"badge\">{H(sol.TierLabel)} · {Format.N(sol.Score, 0)}分</span></h2>");
            sb.Append($"<p class=\"meta\">应用：{H(Presets.ApplicationLabels[st.Requirement.Application])} / {H(Presets.AcquisitionLabels[st.Requirement.AcquisitionMode])} · 材质：{H(Presets.MaterialLabels[st.Requirement.Material])} · 特征：{H(Presets.FeatureLabels[st.Requirement.FeatureType])}</p>");
            sb.Append("<div class=\"grid-metrics\">");
            sb.Append($"<div><label>实际视野 FOV</label><strong>{Format.N(sol.Metrics.ActualFovXMm, 1)} × {Format.N(sol.Metrics.ActualFovYMm, 1)} mm</strong></div>");
            sb.Append($"<div><label>实际单像素精度</label><strong>{Format.N(sol.Metrics.ActualPixelResMm, 5)} mm/px</strong></div>");
            sb.Append($"<div><label>工作距离 / 总高</label><strong>{Format.N(sol.Metrics.ActualWdMm, 1)} / {Format.N(sol.Metrics.TotalStackHeightMm, 1)} mm</strong></div>");
            sb.Append($"<div><label>景深 DoF</label><strong>{Format.N(sol.Metrics.DofMm, 2)} mm</strong></div>");
            sb.Append($"<div><label>带宽占用</label><strong>{Format.N(sol.Metrics.BandwidthMBps, 1)} / {Format.Raw(sol.Metrics.InterfaceMaxMBps)} MB/s</strong></div>");
            sb.Append($"<div><label>工位参考预算</label><strong>¥{Format.Money(sol.TotalPriceCny)}</strong></div>");
            sb.Append("</div>");
            if (idx == 0 && !string.IsNullOrEmpty(activeSvgMarkup))
            {
                sb.Append("<div class=\"svg-box\">").Append(activeSvgMarkup).Append("</div>");
            }
            sb.Append("<table><thead><tr><th>类别</th><th>品牌</th><th>型号</th><th>核心规格</th><th>数量</th><th>小计(¥)</th></tr></thead><tbody>");
            foreach (var b in sol.Bom)
            {
                sb.Append($"<tr><td>{H(b.Category)}</td><td>{H(b.Brand)}</td><td><b>{H(b.Model)}</b></td><td>{H(b.SpecSummary)}</td><td>{Format.Raw(b.Quantity)}</td><td>¥{Format.Money(b.SubtotalCny)}</td></tr>");
            }
            sb.Append("</tbody></table><ul class=\"checks\">");
            foreach (var c in sol.Checks)
            {
                var cls = c.Status == CheckStatus.Pass ? "pass" : c.Status == CheckStatus.Warn ? "warn" : "fail";
                sb.Append($"<li class=\"{cls}\"><b>[{(c.Status == CheckStatus.Pass ? "通过" : c.Status == CheckStatus.Warn ? "预警" : "异常")}] {H(c.Title)}</b>：{H(c.Actual)}（目标 {H(c.Target)}）— {H(c.Detail)}</li>");
            }
            sb.Append("</ul></section>");
        }

        sb.Append("<div class=\"total-bar\"><span>");
        sb.Append($"整线硬件参考总预算（共 {report.Stations.Count} 个视觉工位 · {Format.Raw(report.ConsolidatedBom.Sum(i => i.Quantity))} 件物料）");
        sb.Append($"</span><span>¥{Format.Money(report.GrandTotalCny)}</span></div></body></html>");
        return sb.ToString();
    }
}

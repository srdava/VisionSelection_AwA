using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using AwA.Arc;
using VisionSelection.App;
using VisionSelection.Core;

namespace VisionSelection.App.Tests;

/// <summary>导出物与图形生成冒烟验证：验证 xlsx/docx 压缩包结构、XML 合法性、模板导入导出闭环及 SVG 无 NaN。</summary>
public static class Program
{
    static int _fail;

    static void Check(string name, bool ok, string? msg = null)
    {
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(ok || msg is null ? "" : " — " + msg)}");
        if (!ok) _fail++;
    }

    public static int Main()
    {
        // 构建默认项目报告（内置初始 2 工位）
        var ts = "2026-01-01T00:00:00.000Z";
        var project = new VisionProject
        {
            Id = "proj-test",
            Name = "导出冒烟测试项目",
            Customer = "测试客户",
            Owner = "FAE",
            CreatedAt = ts,
            UpdatedAt = ts,
            Stations =
            [
                new VisionStation
                {
                    Id = "st1", Code = "ST01", Name = "铝壳表面划痕检测",
                    Requirement = Presets.ScenarioPresets[0].Requirement,
                    LockedHardware = new LockedHardware(),
                    SelectedTier = SolutionTier.Recommended,
                    Notes = "重点抑制镜面高光",
                    UpdatedAt = ts,
                },
                new VisionStation
                {
                    Id = "st2", Code = "ST02", Name = "连接器端子精密测量",
                    Requirement = Presets.ScenarioPresets[1].Requirement,
                    LockedHardware = new LockedHardware(),
                    SelectedTier = SolutionTier.Recommended,
                    Notes = "消除透视误差",
                    UpdatedAt = ts,
                },
            ],
        };
        var report = Report.BuildProjectReport(project, CatalogData.DefaultCatalog);

        // ---- XLSX ----
        var xlsx = Exporters.BuildProjectExcelBom(report);
        try
        {
            using var zip = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);
            var names = zip.Entries.Select(e => e.FullName).ToList();
            Check("xlsx has [Content_Types].xml", names.Contains("[Content_Types].xml"));
            Check("xlsx has workbook.xml", names.Contains("xl/workbook.xml"));
            Check("xlsx sheet count", names.Count(n => n.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)) == 3 + report.Stations.Count,
                string.Join(",", names));
            var xmlOk = true;
            foreach (var e in zip.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
            {
                using var s = e.Open();
                try { XDocument.Load(s); } catch { xmlOk = false; }
            }
            Check("xlsx xml well-formed", xmlOk);
            var wbText = ReadEntry(zip, "xl/workbook.xml");
            Check("xlsx sheet names", wbText.Contains("整线BOM汇总") && wbText.Contains("各工位光学摘要") && wbText.Contains("整线工控机与配套算力"));
            var s1 = ReadEntry(zip, "xl/worksheets/sheet1.xml");
            Check("xlsx numeric cell", s1.Contains("<v>") && s1.Contains("合计"));
            Console.WriteLine($"  xlsx bytes = {xlsx.Length}");
        }
        catch (Exception ex)
        {
            Check("xlsx open", false, ex.Message);
        }

        // ---- DOCX ----
        var docx = Exporters.BuildProjectWordDocx(report);
        try
        {
            using var zip = new ZipArchive(new MemoryStream(docx), ZipArchiveMode.Read);
            var names = zip.Entries.Select(e => e.FullName).ToList();
            Check("docx has document", names.Contains("word/document.xml"));
            var doc = ReadEntry(zip, "word/document.xml");
            var xdoc = XDocument.Parse(doc);
            Check("docx contains project title", doc.Contains("导出冒烟测试项目"));
            Check("docx contains tables", xdoc.Descendants().Any(d => d.Name.LocalName == "tbl"));
            Check("docx contains station codes", doc.Contains("ST01") && doc.Contains("ST02"));
            Console.WriteLine($"  docx bytes = {docx.Length}");
        }
        catch (Exception ex)
        {
            Check("docx open", false, ex.Message);
        }

        // ---- HTML 打印版 ----
        var html = Exporters.BuildPrintableHtml(report, "<svg viewBox=\"0 0 10 10\"></svg>");
        Check("html contains stations and svg", html.Contains("铝壳表面划痕检测") && html.Contains("<svg"));

        // ---- Catalog template roundtrip ----
        try
        {
            var catalog = CatalogData.DefaultCatalog;
            var template = CatalogIO.BuildTemplateXlsx(catalog);
            var (parsed, msg) = CatalogIO.ParseXlsx(template);
            Check("catalog template parse", parsed is not null, msg);
            if (parsed is not null)
            {
                Check("catalog roundtrip cameras", parsed.Cameras.Count == catalog.Cameras.Count, $"{parsed.Cameras.Count} vs {catalog.Cameras.Count}");
                Check("catalog roundtrip lenses", parsed.Lenses.Count == catalog.Lenses.Count, $"{parsed.Lenses.Count} vs {catalog.Lenses.Count}");
                Check("catalog roundtrip lights", parsed.Lights.Count == catalog.Lights.Count, $"{parsed.Lights.Count} vs {catalog.Lights.Count}");
                var c0 = catalog.Cameras[0];
                var p0 = parsed.Cameras[0];
                Check("catalog roundtrip camera fields", p0.Model == c0.Model && p0.ResolutionX == c0.ResolutionX && Math.Abs(p0.PriceCny - c0.PriceCny) < 1e-6 && p0.Interface == c0.Interface, $"{p0.Model} / {p0.Interface}");
                var l0 = catalog.Lenses.First(l => l.LensType == LensType.Telecentric);
                var pl0 = parsed.Lenses.FirstOrDefault(l => l.Id == l0.Id);
                Check("catalog roundtrip telecentric lens", pl0 is not null && pl0.LensType == LensType.Telecentric && pl0.Magnification == l0.Magnification);
            }
            Console.WriteLine($"  template xlsx bytes = {template.Length}");
        }
        catch (Exception ex)
        {
            Check("catalog template", false, ex.Message);
        }

        // ---- SVG chart generation ----
        try
        {
            var sk = new Skin(new ArcDesignTokens());
            var req = Presets.ScenarioPresets[0].Requirement;
            var calc = Optics.CalculateOpticalRequirements(req);
            var lighting = Lighting.RecommendLighting(req, calc);
            var sol = Matcher.GenerateSolutions(req, calc, lighting, CatalogData.DefaultCatalog).First(s => s.Tier == SolutionTier.Recommended);
            var side = Charts.SideOptical(req, sol, lighting, sk);
            var top = Charts.TopView(req, calc, sol, sk);
            var wd = Charts.CurveWdFov(req, calc, sol, sk);
            var ap = Charts.CurveAperture(req, calc, sol, sk);
            foreach (var (name, panel) in new[] { ("side", side), ("top", top), ("wd", wd), ("ap", ap) })
            {
                Check($"svg {name} starts with <svg", panel.Svg.StartsWith("<svg", StringComparison.Ordinal));
                Check($"svg {name} no NaN/Infinity", !panel.Svg.Contains("NaN") && !panel.Svg.Contains("Infinity"));
            }
            var xdoc = XDocument.Parse(side.Svg);
            Check("svg side well-formed", xdoc.Root?.Name.LocalName == "svg");
        }
        catch (Exception ex)
        {
            Check("svg generation", false, ex.Message);
        }

        // 持久化快照 JSON 往返（源生成元数据）：序列化 → 反序列化 → 再序列化，文本必须逐字节一致
        try
        {
            var state = new PersistedState
            {
                Projects = [new VisionProject { Id = "p-json", Name = "往返测试·中文与符号 <>&+", Stations = [new VisionStation { Id = "s-json" }] }],
                ActiveProjectId = "p-json",
                ActiveStationId = "s-json",
                Catalog = CatalogData.CloneCatalog(CatalogData.DefaultCatalog),
                DarkMode = true,
            };
            var json1 = WorkbenchJson.Serialize(state);
            var json2 = WorkbenchJson.Serialize(WorkbenchJson.Deserialize(json1)!);
            Check("persisted json roundtrip", json1 == json2, $"len {json1.Length} vs {json2.Length}");
            Check("persisted json camelCase keys", json1.Contains("\"catalogVersion\"", StringComparison.Ordinal) && json1.Contains("\"activeProjectId\"", StringComparison.Ordinal));
            Check("persisted json keeps non-ascii", json1.Contains("往返测试·中文", StringComparison.Ordinal) && !json1.Contains("\\u", StringComparison.Ordinal));
        }
        catch (Exception ex)
        {
            Check("persisted json roundtrip", false, ex.ToString());
        }

        Console.WriteLine(_fail == 0 ? "\nALL PASS" : $"\n{_fail} FAILED");
        return _fail == 0 ? 0 : 1;
    }

    static string ReadEntry(ZipArchive zip, string name)
    {
        var e = zip.GetEntry(name) ?? throw new InvalidOperationException("missing " + name);
        using var s = e.Open();
        using var r = new StreamReader(s, Encoding.UTF8);
        return r.ReadToEnd();
    }
}

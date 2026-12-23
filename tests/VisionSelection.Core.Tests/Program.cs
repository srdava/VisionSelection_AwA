using System.Text.Json;
using VisionSelection.Core;

namespace VisionSelection.Core.Tests;

/// <summary>
/// 引擎一致性验证：将 C# 重写版输出与 TypeScript 原版引擎生成的金标准（golden.json）逐字段比对。
/// 运行：dotnet run --project tests/VisionSelection.Core.Tests
/// </summary>
public static class Program
{
    static int _failures;
    static int _checks;

    public static int Main()
    {
        var goldenPath = Path.Combine(AppContext.BaseDirectory, "Data", "golden.json");
        if (!File.Exists(goldenPath))
        {
            Console.Error.WriteLine($"golden.json not found: {goldenPath}");
            return 2;
        }
        using var doc = JsonDocument.Parse(File.ReadAllText(goldenPath));
        var root = doc.RootElement;
        var catalog = CatalogData.DefaultCatalog;

        // ---- Catalog parity -------------------------------------------------
        var goldenCatalog = root.GetProperty("catalog");
        Check("catalog.counts", goldenCatalog.GetProperty("cameras").GetArrayLength() == catalog.Cameras.Count
            && goldenCatalog.GetProperty("lenses").GetArrayLength() == catalog.Lenses.Count
            && goldenCatalog.GetProperty("lights").GetArrayLength() == catalog.Lights.Count, "catalog count mismatch");
        CompareJson("catalog", goldenCatalog, JsonSerializer.SerializeToElement(catalog, JsonDefaults.Options));

        // ---- Presets parity -------------------------------------------------
        CompareJson("defaultRequirement", root.GetProperty("defaultRequirement"),
            JsonSerializer.SerializeToElement(Presets.DefaultRequirement, JsonDefaults.Options));
        CompareJson("presets", root.GetProperty("presets"),
            JsonSerializer.SerializeToElement(Presets.ScenarioPresets, JsonDefaults.Options));

        // ---- 2D engine cases ------------------------------------------------
        foreach (var c in root.GetProperty("cases").EnumerateObject())
        {
            var name = c.Name;
            var requirement = c.Value.GetProperty("requirement").Deserialize<Requirement>(JsonDefaults.Options)!;
            var locked = c.Value.GetProperty("locked").Deserialize<LockedHardware>(JsonDefaults.Options) ?? new LockedHardware();
            var expected = c.Value.GetProperty("result");

            var calc = Optics.CalculateOpticalRequirements(requirement);
            var lighting = Lighting.RecommendLighting(requirement, calc);
            var solutions = Matcher.GenerateSolutions(requirement, calc, lighting, catalog, locked);

            CompareJson($"case[{name}].calc", expected.GetProperty("calc"), JsonSerializer.SerializeToElement(calc, JsonDefaults.Options));
            CompareJson($"case[{name}].lighting", expected.GetProperty("lighting"), JsonSerializer.SerializeToElement(lighting, JsonDefaults.Options));
            CompareJson($"case[{name}].solutions", expected.GetProperty("solutions"), JsonSerializer.SerializeToElement(solutions, JsonDefaults.Options));
        }

        // ---- Reverse calc ---------------------------------------------------
        {
            var input = root.GetProperty("reverse").GetProperty("input").Deserialize<ReverseCalcInput>(JsonDefaults.Options)!;
            var result = Reverse.CalculateReverseCapability(input, catalog);
            CompareJson("reverse", root.GetProperty("reverse").GetProperty("result"),
                JsonSerializer.SerializeToElement(result, JsonDefaults.Options));
        }

        // ---- Geometry -------------------------------------------------------
        {
            var req = root.GetProperty("cases").GetProperty("preset0").GetProperty("requirement").Deserialize<Requirement>(JsonDefaults.Options)!;
            var calc = Optics.CalculateOpticalRequirements(req);
            var lighting = Lighting.RecommendLighting(req, calc);
            var solutions = Matcher.GenerateSolutions(req, calc, lighting, catalog, new LockedHardware());
            var sol = solutions.FirstOrDefault(s => s.Tier == SolutionTier.Recommended) ?? solutions[0];
            var side = Geometry.ComputeOpticalDiagramLayout(req, sol, lighting, 640, 400);
            var top = Geometry.ComputeTopViewDiagramLayout(req, calc, sol, 640, 360);
            CompareJson("geometry.side", root.GetProperty("geometry").GetProperty("side"), JsonSerializer.SerializeToElement(side, JsonDefaults.Options));
            CompareJson("geometry.top", root.GetProperty("geometry").GetProperty("top"), JsonSerializer.SerializeToElement(top, JsonDefaults.Options));
        }

        // ---- Report ---------------------------------------------------------
        {
            var project = root.GetProperty("reportProject").GetProperty("project").Deserialize<VisionProject>(JsonDefaults.Options)!;
            var report = Report.BuildProjectReport(project, catalog);
            CompareJson("reportProject.report", root.GetProperty("reportProject").GetProperty("report"),
                JsonSerializer.SerializeToElement(report, JsonDefaults.Options));

            var expectedCsv = root.GetProperty("bomCsv").GetString()!;
            var p0Req = root.GetProperty("cases").GetProperty("preset0").GetProperty("requirement").Deserialize<Requirement>(JsonDefaults.Options)!;
            var p0Calc = Optics.CalculateOpticalRequirements(p0Req);
            var p0Lighting = Lighting.RecommendLighting(p0Req, p0Calc);
            var p0Solutions = Matcher.GenerateSolutions(p0Req, p0Calc, p0Lighting, catalog, new LockedHardware());
            var csv = Report.FormatBomCsv(p0Solutions[0].Bom);
            Check("bomCsv", expectedCsv == csv, DiffFirst(expectedCsv, csv));

            var mdExpected = root.GetProperty("markdownStation").GetString()!;
            var st0 = report.Stations[0];
            var md = Report.FormatStationMarkdownReport(st0.StationName, st0.Requirement, st0.Calc, st0.Lighting, st0.Solution);
            var normExp = string.Join("\n", mdExpected.Split('\n').Skip(3));
            var normAct = string.Join("\n", md.Split('\n').Skip(3));
            Check("markdownStation", normExp == normAct, FirstLineDiff(normExp, normAct));
        }

        // ---- 3D engine ------------------------------------------------------
        {
            CompareJson("sensors3d", root.GetProperty("sensors3d"),
                JsonSerializer.SerializeToElement(CatalogData.Default3DSensors, JsonDefaults.Options));
            CompareJson("presets3d", root.GetProperty("presets3d"),
                JsonSerializer.SerializeToElement(CatalogData.Presets3D, JsonDefaults.Options));

            foreach (var c in root.GetProperty("cases3d").EnumerateObject())
            {
                var req = c.Value.GetProperty("requirement").Deserialize<Requirement3D>(JsonDefaults.Options)!;
                var sols = Vision3D.Generate3DSolutions(req, CatalogData.Default3DSensors);
                CompareJson($"case3d[{c.Name}].solutions", c.Value.GetProperty("solutions"),
                    JsonSerializer.SerializeToElement(sols, JsonDefaults.Options));
                var md = Vision3D.Format3DMarkdownReport(req, sols[0]);
                Check($"case3d[{c.Name}].markdown", c.Value.GetProperty("markdown").GetString() == md,
                    DiffFirst(c.Value.GetProperty("markdown").GetString()!, md));
            }
        }

        Console.WriteLine();
        Console.WriteLine(_failures == 0
            ? $"ALL PASS ({_checks} checks)"
            : $"{_failures} FAILED / {_checks} checks");
        return _failures == 0 ? 0 : 1;
    }

    static void Check(string name, bool ok, string? message = null)
    {
        _checks++;
        if (ok) return;
        _failures++;
        Console.WriteLine($"FAIL {name}: {message}");
    }

    static void CompareJson(string name, JsonElement expected, JsonElement actual)
    {
        var diff = DeepDiff(expected, actual, "$");
        Check(name, diff is null, diff);
    }

    static string? DeepDiff(JsonElement e, JsonElement a, string path)
    {
        if (e.ValueKind == JsonValueKind.Null || e.ValueKind == JsonValueKind.Undefined)
        {
            return a.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
                ? null
                : $"{path}: expected null, got {Trunc(a)}";
        }
        if (e.ValueKind != a.ValueKind)
        {
            if (e.ValueKind == JsonValueKind.Number && a.ValueKind == JsonValueKind.Number) { }
            else return $"{path}: kind {e.ValueKind} vs {a.ValueKind} ({Trunc(e)} vs {Trunc(a)})";
        }

        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var names = new HashSet<string>();
                foreach (var p in e.EnumerateObject())
                {
                    names.Add(p.Name);
                    if (!a.TryGetProperty(p.Name, out var av))
                    {
                        if (p.Value.ValueKind == JsonValueKind.Null) continue; // TS 显式 null 与 C# 省略 null 等价
                        return $"{path}.{p.Name}: missing in actual (expected {Trunc(p.Value)})";
                    }
                    var d = DeepDiff(p.Value, av, $"{path}.{p.Name}");
                    if (d is not null) return d;
                }
                foreach (var p in a.EnumerateObject())
                {
                    if (names.Contains(p.Name)) continue;
                    if (p.Value.ValueKind == JsonValueKind.Null) continue;
                    return $"{path}.{p.Name}: unexpected in actual = {Trunc(p.Value)}";
                }
                return null;
            }
            case JsonValueKind.Array:
            {
                var el = e.GetArrayLength();
                var al = a.GetArrayLength();
                if (el != al) return $"{path}: array length {el} vs {al}";
                for (var i = 0; i < el; i++)
                {
                    var d = DeepDiff(e[i], a[i], $"{path}[{i}]");
                    if (d is not null) return d;
                }
                return null;
            }
            case JsonValueKind.String:
                return e.GetString() == a.GetString() ? null : $"{path}: \"{Trunc(e)}\" vs \"{Trunc(a)}\"";
            case JsonValueKind.Number:
            {
                var ev = e.GetDouble();
                var av = a.GetDouble();
                var tol = Math.Max(1e-9, 1e-6 * Math.Max(Math.Abs(ev), Math.Abs(av)));
                return Math.Abs(ev - av) <= tol ? null : $"{path}: {ev} vs {av}";
            }
            case JsonValueKind.True:
            case JsonValueKind.False:
                return e.GetBoolean() == a.GetBoolean() ? null : $"{path}: {e.GetBoolean()} vs {a.GetBoolean()}";
            default:
                return null;
        }
    }

    static string Trunc(JsonElement e) => e.GetRawText().Length > 160 ? e.GetRawText()[..160] + "…" : e.GetRawText();

    static string DiffFirst(string a, string b)
    {
        var la = a.Split('\n');
        var lb = b.Split('\n');
        for (var i = 0; i < Math.Max(la.Length, lb.Length); i++)
        {
            var x = i < la.Length ? la[i] : "<EOF>";
            var y = i < lb.Length ? lb[i] : "<EOF>";
            if (x != y) return $"line {i + 1}:\n  exp: {x}\n  act: {y}";
        }
        return "identical?";
    }

    static string FirstLineDiff(string a, string b) => DiffFirst(a, b);
}

using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace VisionSelection.App;

/// <summary>器件库 Excel 模板导出与导入（对应原 exporters.ts 的 exportCatalogExcel / parseCatalogExcel）。</summary>
public static class CatalogIO
{
    public static byte[] BuildTemplateXlsx(HardwareCatalog catalog)
    {
        var wb = new Exporters.XlsxBuilder();

        string[] camHeaders = ["id", "brand", "model", "sensorType", "resolutionX", "resolutionY", "pixelSizeUm", "sensorWidthMm", "sensorHeightMm", "sensorFormatLabel", "mount", "shutter", "maxFps", "maxLineRateKhz", "interface", "colorType", "bodyLengthMm", "priceCny", "notes"];
        wb.AddSheet("Cameras", camHeaders, catalog.Cameras.Select(c => (IEnumerable<object?>)
        [
            c.Id, c.Brand, c.Model, Ui.EnumKey(c.SensorType), c.ResolutionX, c.ResolutionY, c.PixelSizeUm, c.SensorWidthMm, c.SensorHeightMm,
            c.SensorFormatLabel, Ui.EnumKey(c.Mount), Ui.EnumKey(c.Shutter), c.MaxFps, c.MaxLineRateKhz, Ui.EnumKey(c.Interface),
            Ui.EnumKey(c.ColorType), c.BodyLengthMm, c.PriceCny, c.Notes ?? "",
        ]).ToList());

        string[] lensHeaders = ["id", "brand", "model", "lensType", "focalLengthMm", "magnification", "fixedWorkingDistanceMm", "maxImageCircleMm", "sensorFormatLabel", "minFNumber", "maxFNumber", "mount", "minWorkingDistanceMm", "resolutionClassMp", "distortionPct", "lengthMm", "priceCny", "notes"];
        wb.AddSheet("Lenses", lensHeaders, catalog.Lenses.Select(l => (IEnumerable<object?>)
        [
            l.Id, l.Brand, l.Model, Ui.EnumKey(l.LensType), l.FocalLengthMm, l.Magnification, l.FixedWorkingDistanceMm, l.MaxImageCircleMm,
            l.SensorFormatLabel, l.MinFNumber, l.MaxFNumber, Ui.EnumKey(l.Mount), l.MinWorkingDistanceMm, l.ResolutionClassMp, l.DistortionPct,
            l.LengthMm, l.PriceCny, l.Notes ?? "",
        ]).ToList());

        string[] lightHeaders = ["id", "brand", "model", "lightType", "color", "sizeMm", "widthMm", "minWorkingDistanceMm", "maxWorkingDistanceMm", "powerW", "strobeSupported", "priceCny", "notes"];
        wb.AddSheet("Lights", lightHeaders, catalog.Lights.Select(l => (IEnumerable<object?>)
        [
            l.Id, l.Brand, l.Model, Ui.EnumKey(l.LightType), Ui.EnumKey(l.Color), l.SizeMm, l.WidthMm, l.MinWorkingDistanceMm,
            l.MaxWorkingDistanceMm, l.PowerW, l.StrobeSupported ? "true" : "false", l.PriceCny, l.Notes ?? "",
        ]).ToList());

        return wb.Build();
    }

    // ------------------------------------------------------------------ xlsx reader
    sealed class SheetTable
    {
        public Dictionary<string, int> HeaderIndex { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string?[]> Rows { get; } = [];
        public string? Get(string?[] row, string col)
        {
            if (!HeaderIndex.TryGetValue(col, out var idx) || idx >= row.Length) return null;
            var v = row[idx];
            return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        }
    }

    static string? ColumnLettersToIndex(string cellRef)
    {
        var letters = new string(cellRef.TakeWhile(char.IsLetter).ToArray());
        if (letters.Length == 0) return null;
        var idx = 0;
        foreach (var ch in letters.ToUpperInvariant()) idx = idx * 26 + (ch - 'A' + 1);
        return (idx - 1).ToString(CultureInfo.InvariantCulture);
    }

    static List<SheetTable> ReadXlsx(byte[] data)
    {
        using var zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace relNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace pkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";

        string? ReadEntry(string path)
        {
            var entry = zip.GetEntry(path);
            if (entry is null) return null;
            using var s = entry.Open();
            using var r = new StreamReader(s);
            return r.ReadToEnd();
        }

        var shared = new List<string>();
        var ssXml = ReadEntry("xl/sharedStrings.xml");
        if (ssXml is not null)
        {
            var ssDoc = XDocument.Parse(ssXml);
            foreach (var si in ssDoc.Descendants(ns + "si"))
            {
                shared.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
            }
        }

        var relMap = new Dictionary<string, string>();
        var relXml = ReadEntry("xl/_rels/workbook.xml.rels");
        if (relXml is not null)
        {
            foreach (var rel in XDocument.Parse(relXml).Descendants(pkgRel + "Relationship"))
            {
                var id = rel.Attribute("Id")?.Value;
                var target = rel.Attribute("Target")?.Value;
                if (id is not null && target is not null)
                    relMap[id] = target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) ? target : "xl/" + target.TrimStart('/');
            }
        }

        var result = new List<SheetTable>();
        var wbXml = ReadEntry("xl/workbook.xml");
        if (wbXml is null) return result;
        foreach (var sheet in XDocument.Parse(wbXml).Descendants(ns + "sheet"))
        {
            var name = sheet.Attribute("name")?.Value ?? "";
            var rid = sheet.Attribute(relNs + "id")?.Value;
            if (rid is null || !relMap.TryGetValue(rid, out var target)) continue;
            var sheetXml = ReadEntry(target);
            if (sheetXml is null) continue;

            var table = new SheetTable();
            foreach (var rowEl in XDocument.Parse(sheetXml).Descendants(ns + "row"))
            {
                var cells = new Dictionary<int, string>();
                var maxCol = -1;
                foreach (var c in rowEl.Elements(ns + "c"))
                {
                    var cellRef = c.Attribute("r")?.Value ?? "";
                    if (!int.TryParse(ColumnLettersToIndex(cellRef), out var colIdx)) continue;
                    if (colIdx > 400) continue;
                    var type = c.Attribute("t")?.Value;
                    string value;
                    if (type == "s")
                    {
                        var v = c.Element(ns + "v")?.Value;
                        value = int.TryParse(v, out var si) && si >= 0 && si < shared.Count ? shared[si] : "";
                    }
                    else if (type == "inlineStr")
                    {
                        value = string.Concat(c.Descendants(ns + "t").Select(t => t.Value));
                    }
                    else
                    {
                        value = c.Element(ns + "v")?.Value ?? "";
                    }
                    cells[colIdx] = value;
                    if (colIdx > maxCol) maxCol = colIdx;
                }
                if (maxCol < 0) continue;
                var arr = new string?[maxCol + 1];
                foreach (var kv in cells) arr[kv.Key] = kv.Value;
                table.Rows.Add(arr);
            }
            if (table.Rows.Count == 0) continue;
            var headerRow = table.Rows[0];
            for (var i = 0; i < headerRow.Length; i++)
            {
                var h = headerRow[i]?.Trim();
                if (!string.IsNullOrEmpty(h) && !table.HeaderIndex.ContainsKey(h)) table.HeaderIndex[h!] = i;
            }
            table.Rows.RemoveAt(0);
            result.Add(table);
        }
        return result;
    }

    static double D(string? s, double fallback) =>
        double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    static double? DOrNull(string? s) =>
        double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : null;

    static T EnumOr<T>(string? s, T fallback) where T : struct, Enum =>
        s is not null && Ui.TryParseEnum<T>(s.Trim(), out var v) ? v : fallback;

    /// <summary>解析上传的 Excel 器件库，返回按 id 合并的硬件集合。</summary>
    public static (HardwareCatalog? Catalog, string Message) ParseXlsx(byte[] bytes)
    {
        try
        {
            var sheets = ReadXlsx(bytes);
            if (sheets.Count == 0) return (null, "未在表格中识别到有效工作表，请先点击「导出模板」按相同表头填写。");
            var cameras = new List<CameraSpec>();
            var lenses = new List<LensSpec>();
            var lights = new List<LightSpec>();
            var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var i = 0;

            foreach (var t in sheets)
            {
                var isCam = t.HeaderIndex.ContainsKey("model") && t.HeaderIndex.ContainsKey("resolutionX");
                var isLens = t.HeaderIndex.ContainsKey("model") && t.HeaderIndex.ContainsKey("lensType");
                var isLight = t.HeaderIndex.ContainsKey("model") && t.HeaderIndex.ContainsKey("lightType");
                foreach (var r in t.Rows)
                {
                    var model = t.Get(r, "model");
                    if (string.IsNullOrEmpty(model)) continue;
                    if (isCam)
                    {
                        i++;
                        cameras.Add(new CameraSpec
                        {
                            Id = t.Get(r, "id") ?? $"cam-imp-{ts}-{i}",
                            Brand = t.Get(r, "brand") ?? "自定义品牌",
                            Model = model!,
                            SensorType = string.Equals(t.Get(r, "sensorType"), "line", StringComparison.OrdinalIgnoreCase) ? SensorKind.Line : SensorKind.Area,
                            ResolutionX = (int)D(t.Get(r, "resolutionX"), 2448),
                            ResolutionY = (int)D(t.Get(r, "resolutionY"), 2048),
                            PixelSizeUm = D(t.Get(r, "pixelSizeUm"), 3.45),
                            SensorWidthMm = D(t.Get(r, "sensorWidthMm"), 8.45),
                            SensorHeightMm = D(t.Get(r, "sensorHeightMm"), 7.07),
                            SensorFormatLabel = t.Get(r, "sensorFormatLabel") ?? "2/3\"",
                            Mount = EnumOr(t.Get(r, "mount"), CameraMount.C),
                            Shutter = string.Equals(t.Get(r, "shutter"), "rolling", StringComparison.OrdinalIgnoreCase) ? ShutterType.Rolling : ShutterType.Global,
                            MaxFps = D(t.Get(r, "maxFps"), 24),
                            MaxLineRateKhz = DOrNull(t.Get(r, "maxLineRateKhz")),
                            Interface = EnumOr(t.Get(r, "interface"), CameraInterface.GigE),
                            ColorType = string.Equals(t.Get(r, "colorType"), "color", StringComparison.OrdinalIgnoreCase) ? ColorType.Color : ColorType.Mono,
                            BodyLengthMm = D(t.Get(r, "bodyLengthMm"), 44),
                            PriceCny = D(t.Get(r, "priceCny"), 2500),
                            Notes = t.Get(r, "notes"),
                        });
                    }
                    else if (isLens)
                    {
                        i++;
                        lenses.Add(new LensSpec
                        {
                            Id = t.Get(r, "id") ?? $"lens-imp-{ts}-{i}",
                            Brand = t.Get(r, "brand") ?? "自定义品牌",
                            Model = model!,
                            LensType = EnumOr(t.Get(r, "lensType"), LensType.Fa),
                            FocalLengthMm = D(t.Get(r, "focalLengthMm"), 16),
                            Magnification = DOrNull(t.Get(r, "magnification")),
                            FixedWorkingDistanceMm = DOrNull(t.Get(r, "fixedWorkingDistanceMm")),
                            MaxImageCircleMm = D(t.Get(r, "maxImageCircleMm"), 11),
                            SensorFormatLabel = t.Get(r, "sensorFormatLabel") ?? "2/3\"",
                            MinFNumber = D(t.Get(r, "minFNumber"), 2.8),
                            MaxFNumber = D(t.Get(r, "maxFNumber"), 16),
                            Mount = EnumOr(t.Get(r, "mount"), CameraMount.C),
                            MinWorkingDistanceMm = D(t.Get(r, "minWorkingDistanceMm"), 100),
                            ResolutionClassMp = D(t.Get(r, "resolutionClassMp"), 12),
                            DistortionPct = D(t.Get(r, "distortionPct"), 0.15),
                            LengthMm = D(t.Get(r, "lengthMm"), 45),
                            PriceCny = D(t.Get(r, "priceCny"), 1200),
                            Notes = t.Get(r, "notes"),
                        });
                    }
                    else if (isLight)
                    {
                        i++;
                        lights.Add(new LightSpec
                        {
                            Id = t.Get(r, "id") ?? $"light-imp-{ts}-{i}",
                            Brand = t.Get(r, "brand") ?? "自定义品牌",
                            Model = model!,
                            LightType = EnumOr(t.Get(r, "lightType"), LightType.RingHigh),
                            Color = EnumOr(t.Get(r, "color"), LightColor.White),
                            SizeMm = D(t.Get(r, "sizeMm"), 120),
                            WidthMm = DOrNull(t.Get(r, "widthMm")),
                            MinWorkingDistanceMm = D(t.Get(r, "minWorkingDistanceMm"), 30),
                            MaxWorkingDistanceMm = D(t.Get(r, "maxWorkingDistanceMm"), 200),
                            PowerW = D(t.Get(r, "powerW"), 15),
                            StrobeSupported = !string.Equals(t.Get(r, "strobeSupported"), "false", StringComparison.OrdinalIgnoreCase),
                            PriceCny = D(t.Get(r, "priceCny"), 850),
                            Notes = t.Get(r, "notes"),
                        });
                    }
                }
            }

            if (cameras.Count == 0 && lenses.Count == 0 && lights.Count == 0)
                return (null, "未在表格中识别到 Cameras/Lenses/Lights 工作表，请先点击「导出模板」按相同表头填写。");

            var parts = new List<string>();
            if (cameras.Count > 0) parts.Add($"相机 {cameras.Count}");
            if (lenses.Count > 0) parts.Add($"镜头 {lenses.Count}");
            if (lights.Count > 0) parts.Add($"光源 {lights.Count}");
            return (new HardwareCatalog { Cameras = cameras, Lenses = lenses, Lights = lights }, $"成功导入并合并：{string.Join(" / ", parts)}");
        }
        catch
        {
            return (null, "解析 Excel 失败，请先点击「导出模板」按相同表头填写。");
        }
    }
}

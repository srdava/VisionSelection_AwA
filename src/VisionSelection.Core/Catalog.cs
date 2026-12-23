using System.Reflection;
using System.Text.Json;

namespace VisionSelection.Core;

/// <summary>内嵌器件库与 3D 传感器数据加载器（对应原 packages/core/src/catalog.ts 与 vision3d.ts 数据部分）。</summary>
public static class CatalogData
{
    public static readonly HardwareCatalog DefaultCatalog = LoadHardwareCatalog();

    public static readonly IReadOnlyList<Sensor3DSpec> Default3DSensors;
    public static readonly IReadOnlyList<Preset3D> Presets3D;

    static CatalogData()
    {
        (Default3DSensors, Presets3D) = LoadVision3D();
    }

    static string ReadResource(string logicalName)
    {
        var asm = typeof(CatalogData).Assembly;
        using var stream = asm.GetManifestResourceStream(logicalName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {logicalName}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    static HardwareCatalog LoadHardwareCatalog()
    {
        var json = ReadResource("VisionSelection.Core.Data.catalog.json");
        var catalog = JsonSerializer.Deserialize<HardwareCatalog>(json, JsonDefaults.Options)
            ?? throw new InvalidOperationException("Failed to parse embedded hardware catalog.");
        return new HardwareCatalog
        {
            Cameras = catalog.Cameras ?? [],
            Lenses = catalog.Lenses ?? [],
            Lights = catalog.Lights ?? [],
        };
    }

    static (IReadOnlyList<Sensor3DSpec>, IReadOnlyList<Preset3D>) LoadVision3D()
    {
        var json = ReadResource("VisionSelection.Core.Data.vision3d.json");
        using var doc = JsonDocument.Parse(json);
        var sensors = doc.RootElement.GetProperty("sensors").Deserialize<List<Sensor3DSpec>>(JsonDefaults.Options) ?? [];
        var presets = doc.RootElement.GetProperty("presets").Deserialize<List<Preset3D>>(JsonDefaults.Options) ?? [];
        return (sensors, presets);
    }

    /// <summary>创建一份可安全修改的深拷贝（对应原 DEFAULT_CATALOG 展开拷贝）。</summary>
    public static HardwareCatalog CloneCatalog(HardwareCatalog catalog) => new()
    {
        Cameras = [.. catalog.Cameras],
        Lenses = [.. catalog.Lenses],
        Lights = [.. catalog.Lights],
    };
}

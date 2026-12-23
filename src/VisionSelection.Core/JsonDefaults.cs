using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Serialization;

namespace VisionSelection.Core;

/// <summary>
/// 与 TypeScript 版引擎一致的 JSON 约定：camelCase 属性名、camelCase 枚举值、忽略 null。
/// 采用 System.Text.Json 源生成（<see cref="VisionSelectionJsonContext"/>），不依赖反射：
/// 这样桌面版可以裁剪 / Native AOT，浏览器版可以裁剪 / AOT。
/// </summary>
public static class JsonDefaults
{
    /// <summary>紧凑格式选项（已绑定源生成上下文）。</summary>
    public static readonly JsonSerializerOptions Options = Bind(CreateOptions(indented: false));

    /// <summary>创建并绑定源生成上下文的选项；供需要自定义选项的调用方使用。</summary>
    public static JsonSerializerOptions Create(bool indented) => Bind(CreateOptions(indented));

    /// <summary>未绑定解析器的原始选项（其他程序集可绑定自己的上下文，例如 App 层的持久化模型）。</summary>
    public static JsonSerializerOptions CreateOptions(bool indented) => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = indented,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        // 泛型枚举转换器逐个列出：非泛型 JsonStringEnumConverter 需要运行时代码生成，AOT 下不可用。
        Converters =
        {
            new JsonStringEnumConverter<ApplicationType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<AcquisitionMode>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<SurfaceMaterial>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<FeatureType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<CameraMount>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<CameraInterface>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<ShutterType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<ColorType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<LensType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<LightType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<LightColor>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<CheckStatus>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<SolutionTier>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<TargetHue>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<SensorKind>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<PrecisionMode>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<LightingMode>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<PatternType>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<AccessoryCategory>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<Technology3D>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<Application3D>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<Surface3D>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<Sensor3DInterface>(JsonNamingPolicy.CamelCase),
        },
    };

    static JsonSerializerOptions Bind(JsonSerializerOptions options)
    {
        // 上下文必须用同一份 options 构造：命名策略、枚举转换器与编码器才会在源生成元数据中生效。
        // options 被上下文封装后即只读，后续统一使用上下文暴露的有效选项实例。
        var effective = new VisionSelectionJsonContext(options).Options;
        if (effective.TypeInfoResolver is null)
        {
            throw new InvalidOperationException("JsonSerializerContext did not bind a type info resolver.");
        }
        return effective;
    }

    public static string Serialize<T>(T value, bool indented = false)
    {
        var options = indented ? Create(indented: true) : Options;
        return JsonSerializer.Serialize(value, (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T)));
    }

    public static T? Deserialize<T>(string json) =>
        JsonSerializer.Deserialize(json, (JsonTypeInfo<T>)Options.GetTypeInfo(typeof(T)));
}

/// <summary>
/// Core 层 JSON 源生成上下文。这里列出的类型都可以作为序列化根；
/// 枚举类型显式列出，供 <c>EnumKey&lt;T&gt;</c> / <c>TryParseEnum&lt;T&gt;</c> 这类泛型辅助方法按运行时类型查找元数据。
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DictionaryKeyPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(HardwareCatalog))]
[JsonSerializable(typeof(List<Sensor3DSpec>))]
[JsonSerializable(typeof(List<Preset3D>))]
[JsonSerializable(typeof(IReadOnlyList<Sensor3DSpec>))]
[JsonSerializable(typeof(IReadOnlyList<Preset3D>))]
[JsonSerializable(typeof(Requirement))]
[JsonSerializable(typeof(LockedHardware))]
[JsonSerializable(typeof(ReverseCalcInput))]
[JsonSerializable(typeof(ReverseCalcResult))]
[JsonSerializable(typeof(VisionProject))]
[JsonSerializable(typeof(ScenarioPreset))]
[JsonSerializable(typeof(IReadOnlyList<ScenarioPreset>))]
[JsonSerializable(typeof(OpticalCalculation))]
[JsonSerializable(typeof(LightingRecommendation))]
[JsonSerializable(typeof(IReadOnlyList<CandidateEvaluation>))]
[JsonSerializable(typeof(OpticalDiagramLayout))]
[JsonSerializable(typeof(TopViewDiagramLayout))]
[JsonSerializable(typeof(ProjectSummaryReport))]
[JsonSerializable(typeof(Requirement3D))]
[JsonSerializable(typeof(IReadOnlyList<Solution3DEvaluation>))]
[JsonSerializable(typeof(ApplicationType))]
[JsonSerializable(typeof(AcquisitionMode))]
[JsonSerializable(typeof(SurfaceMaterial))]
[JsonSerializable(typeof(FeatureType))]
[JsonSerializable(typeof(CameraMount))]
[JsonSerializable(typeof(CameraInterface))]
[JsonSerializable(typeof(ShutterType))]
[JsonSerializable(typeof(ColorType))]
[JsonSerializable(typeof(LensType))]
[JsonSerializable(typeof(LightType))]
[JsonSerializable(typeof(LightColor))]
[JsonSerializable(typeof(CheckStatus))]
[JsonSerializable(typeof(SolutionTier))]
[JsonSerializable(typeof(TargetHue))]
[JsonSerializable(typeof(SensorKind))]
[JsonSerializable(typeof(PrecisionMode))]
[JsonSerializable(typeof(LightingMode))]
[JsonSerializable(typeof(PatternType))]
[JsonSerializable(typeof(AccessoryCategory))]
[JsonSerializable(typeof(Technology3D))]
[JsonSerializable(typeof(Application3D))]
[JsonSerializable(typeof(Surface3D))]
[JsonSerializable(typeof(Sensor3DInterface))]
public sealed partial class VisionSelectionJsonContext : JsonSerializerContext;

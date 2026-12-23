using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Serialization;
using VisionSelection.Core;

namespace VisionSelection.App;

/// <summary>
/// 工作台快照（<see cref="PersistedState"/>）的 JSON 读写：沿用 Core 的命名 / 枚举 / 编码约定，
/// 元数据由 App 层源生成上下文提供，不依赖反射。
/// </summary>
public static class WorkbenchJson
{
    private static readonly JsonSerializerOptions Options = Create();

    private static JsonSerializerOptions Create()
    {
        // 上下文用同一份 options 构造（命名策略 / 枚举转换器 / 编码器随之生效）；封装后以上下文的有效选项为准。
        var options = new WorkbenchJsonContext(JsonDefaults.CreateOptions(indented: true)).Options;
        if (options.TypeInfoResolver is null)
        {
            throw new InvalidOperationException("JsonSerializerContext did not bind a type info resolver.");
        }
        return options;
    }

    public static string Serialize(PersistedState state) =>
        JsonSerializer.Serialize(state, (JsonTypeInfo<PersistedState>)Options.GetTypeInfo(typeof(PersistedState)));

    public static PersistedState? Deserialize(string json) =>
        JsonSerializer.Deserialize(json, (JsonTypeInfo<PersistedState>)Options.GetTypeInfo(typeof(PersistedState)));
}

/// <summary>App 层 JSON 源生成上下文：目前只有持久化快照这一个根类型。</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DictionaryKeyPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(PersistedState))]
public sealed partial class WorkbenchJsonContext : JsonSerializerContext;

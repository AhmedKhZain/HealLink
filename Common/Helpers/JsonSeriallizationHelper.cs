using Common.AuditLogs;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Common.Helpers;

public static class JsonSeriallizationHelper
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        WriteIndented = false,
        Converters =
        {
            new JsonStringEnumConverter()
        }

    };

    public static void AddConverter(JsonConverter converter)
    {
        _options.Converters.Add(converter);
    }
    // Serialize any object
    public static string Serialize<T>(this T value)
        where T : IAuditable
    {
        if (value is null)
            return string.Empty;

        return JsonSerializer.Serialize(
            value,
            value.GetType(),
            _options
        );
    }


    // Deserialize into any type
    public static T? Deserialize<T>(this string? json)
        where T : IAuditable
    {
        if (string.IsNullOrWhiteSpace(json))
            return default;

        return JsonSerializer.Deserialize<T>(json, _options);
    }
}

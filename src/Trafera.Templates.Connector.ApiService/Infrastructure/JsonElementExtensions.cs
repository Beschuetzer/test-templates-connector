using System.Text.Json;

namespace Trafera.Templates.Connector.ApiService.Infrastructure;

// Templates returns fixed-width string fields with leading/trailing space padding.
// Trimming here prevents padded values from polluting our domain models and storage keys.
internal static class JsonElementExtensions
{
    internal static string? GetStringOrDefault(this JsonElement element, string propertyName)
    {
        if (
            element.TryGetProperty(propertyName, out var prop)
            && prop.ValueKind == JsonValueKind.String
        )
        {
            return prop.GetString()?.Trim();
        }

        return null;
    }

    internal static decimal? GetDecimalOrDefault(this JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop))
        {
            return null;
        }

        if (prop.ValueKind == JsonValueKind.Number)
        {
            return prop.GetDecimal();
        }

        // Templates returns numeric values as strings in some IDO responses.
        if (prop.ValueKind == JsonValueKind.String)
        {
            var raw = prop.GetString()?.Trim();
            return decimal.TryParse(
                raw,
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out var parsed
            )
                ? parsed
                : null;
        }

        return null;
    }

    internal static string? GetTrimmedString(this JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString()?.Trim();
        }

        return null;
    }
}

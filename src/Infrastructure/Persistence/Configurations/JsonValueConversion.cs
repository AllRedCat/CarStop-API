using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CarStop.Infrastructure.Persistence.Configurations;

internal static class JsonValueConversion
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static ValueConverter<T, string> CreateNonNullConverter<T>(Func<T> fallbackFactory)
        where T : class =>
        new(
            v => JsonSerializer.Serialize(v, JsonOptions),
            v => string.IsNullOrWhiteSpace(v)
                ? fallbackFactory()
                : (JsonSerializer.Deserialize<T>(v, JsonOptions) ?? fallbackFactory()));

    public static ValueConverter<T?, string?> CreateNullableConverter<T>()
        where T : class =>
        new(
            v => v == null ? null : JsonSerializer.Serialize(v, JsonOptions),
            v => string.IsNullOrWhiteSpace(v) ? null : JsonSerializer.Deserialize<T>(v, JsonOptions));

    public static ValueComparer<T> CreateValueComparer<T>() =>
        new(
            (l, r) => JsonSerializer.Serialize(l, JsonOptions) == JsonSerializer.Serialize(r, JsonOptions),
            v => v == null ? 0 : JsonSerializer.Serialize(v, JsonOptions).GetHashCode(StringComparison.Ordinal),
            v => v == null
                ? default!
                : JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, JsonOptions), JsonOptions)!);
}

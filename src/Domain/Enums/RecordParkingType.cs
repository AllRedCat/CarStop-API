namespace CarStop.Domain.Enums;

public enum RecordParkingType
{
    Public = 0,
    Private = 1
}

public static class RecordParkingTypeExtensions
{
    public static string ToWireValue(this RecordParkingType type) => type switch
    {
        RecordParkingType.Public => "public",
        RecordParkingType.Private => "private",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Invalid RecordParkingType.")
    };

    public static bool TryParseWireValue(string? value, out RecordParkingType type)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "public":
                type = RecordParkingType.Public;
                return true;
            case "private":
                type = RecordParkingType.Private;
                return true;
            default:
                type = default;
                return false;
        }
    }

    public static RecordParkingType ParseWireValue(string value) =>
        TryParseWireValue(value, out var type)
            ? type
            : throw new ArgumentException($"Unknown RecordParkingType wire value '{value}'.", nameof(value));
}

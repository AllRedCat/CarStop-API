namespace CarStop.Domain.Enums;

public enum RecordParkingOrigin
{
    App = 0,
    Site = 1
}

public static class RecordParkingOriginExtensions
{
    public static string ToWireValue(this RecordParkingOrigin origin) => origin switch
    {
        RecordParkingOrigin.App => "app",
        RecordParkingOrigin.Site => "site",
        _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Invalid RecordParkingOrigin.")
    };

    public static bool TryParseWireValue(string? value, out RecordParkingOrigin origin)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "app":
                origin = RecordParkingOrigin.App;
                return true;
            case "site":
                origin = RecordParkingOrigin.Site;
                return true;
            default:
                origin = default;
                return false;
        }
    }

    public static RecordParkingOrigin ParseWireValue(string value) =>
        TryParseWireValue(value, out var origin)
            ? origin
            : throw new ArgumentException($"Unknown RecordParkingOrigin wire value '{value}'.", nameof(value));
}

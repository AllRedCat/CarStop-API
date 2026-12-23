namespace CarStop.Domain.Enums;

public enum ParkingLotStatus
{
    Default = 0,
    Pending = 1,
    Deleted = 2
}

public static class ParkingLotStatusExtensions
{
    /// <summary>
    /// Preserves legacy wire spelling ("peding") from docs/swagger.json.
    /// </summary>
    public static string ToWireValue(this ParkingLotStatus status) => status switch
    {
        ParkingLotStatus.Default => "default",
        ParkingLotStatus.Pending => "peding",
        ParkingLotStatus.Deleted => "deleted",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Invalid ParkingLotStatus.")
    };

    public static bool TryParseWireValue(string? value, out ParkingLotStatus status)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "default":
                status = ParkingLotStatus.Default;
                return true;
            case "peding":
            case "pending":
                status = ParkingLotStatus.Pending;
                return true;
            case "deleted":
                status = ParkingLotStatus.Deleted;
                return true;
            default:
                status = default;
                return false;
        }
    }

    public static ParkingLotStatus ParseWireValue(string value) =>
        TryParseWireValue(value, out var status)
            ? status
            : throw new ArgumentException($"Unknown ParkingLotStatus wire value '{value}'.", nameof(value));
}

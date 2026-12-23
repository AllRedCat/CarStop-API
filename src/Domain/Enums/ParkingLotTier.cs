namespace CarStop.Domain.Enums;

public enum ParkingLotTier
{
    Info = 0,
    Bronze = 1,
    Silver = 2,
    Gold = 3,
    Franchisee = 4
}

public static class ParkingLotTierExtensions
{
    public static string ToWireValue(this ParkingLotTier tier) => tier switch
    {
        ParkingLotTier.Info => "info",
        ParkingLotTier.Bronze => "bronze",
        ParkingLotTier.Silver => "silver",
        ParkingLotTier.Gold => "gold",
        ParkingLotTier.Franchisee => "franchisee",
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "Invalid ParkingLotTier.")
    };

    public static bool TryParseWireValue(string? value, out ParkingLotTier tier)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "info":
                tier = ParkingLotTier.Info;
                return true;
            case "bronze":
                tier = ParkingLotTier.Bronze;
                return true;
            case "silver":
                tier = ParkingLotTier.Silver;
                return true;
            case "gold":
                tier = ParkingLotTier.Gold;
                return true;
            case "franchisee":
                tier = ParkingLotTier.Franchisee;
                return true;
            default:
                tier = default;
                return false;
        }
    }

    public static ParkingLotTier ParseWireValue(string value) =>
        TryParseWireValue(value, out var tier)
            ? tier
            : throw new ArgumentException($"Unknown ParkingLotTier wire value '{value}'.", nameof(value));
}

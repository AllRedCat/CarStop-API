namespace CarStop.Domain.Enums;

public enum JourneyStatus
{
    ROUTING = 0,
    ARRIVED = 1,
    PARKED = 2,
    PAYMENT_PENDING = 3,
    COMPLETED = 4,
    CANCELLED = 5,
    SIGNAL_LOST = 6
}

public static class JourneyStatusExtensions
{
    public static string ToWireValue(this JourneyStatus status) => status.ToString();

    public static bool TryParseWireValue(string? value, out JourneyStatus status) =>
        Enum.TryParse(value?.Trim(), ignoreCase: true, out status);

    public static JourneyStatus ParseWireValue(string value) =>
        TryParseWireValue(value, out var status)
            ? status
            : throw new ArgumentException($"Unknown JourneyStatus wire value '{value}'.", nameof(value));
}

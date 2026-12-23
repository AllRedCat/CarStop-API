namespace CarStop.Domain.Enums;

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Overdue = 2,
    Cancel = 3
}

public static class PaymentStatusExtensions
{
    public static string ToWireValue(this PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "pending",
        PaymentStatus.Paid => "paid",
        PaymentStatus.Overdue => "overdue",
        PaymentStatus.Cancel => "cancel",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Invalid PaymentStatus.")
    };

    public static bool TryParseWireValue(string? value, out PaymentStatus status)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "pending":
                status = PaymentStatus.Pending;
                return true;
            case "paid":
                status = PaymentStatus.Paid;
                return true;
            case "overdue":
                status = PaymentStatus.Overdue;
                return true;
            case "cancel":
            case "cancelled":
            case "canceled":
                status = PaymentStatus.Cancel;
                return true;
            default:
                status = default;
                return false;
        }
    }

    public static PaymentStatus ParseWireValue(string value) =>
        TryParseWireValue(value, out var status)
            ? status
            : throw new ArgumentException($"Unknown PaymentStatus wire value '{value}'.", nameof(value));
}

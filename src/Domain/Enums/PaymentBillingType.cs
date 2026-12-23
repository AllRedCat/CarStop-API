namespace CarStop.Domain.Enums;

public enum PaymentBillingType
{
    PIX = 0,
    CREDIT_CARD = 1,
    VOUCHER = 2,
    CASH = 3
}

public static class PaymentBillingTypeExtensions
{
    public static string ToWireValue(this PaymentBillingType billingType) => billingType switch
    {
        PaymentBillingType.PIX => "PIX",
        PaymentBillingType.CREDIT_CARD => "CREDIT_CARD",
        PaymentBillingType.VOUCHER => "VOUCHER",
        PaymentBillingType.CASH => "CASH",
        _ => throw new ArgumentOutOfRangeException(nameof(billingType), billingType, "Invalid PaymentBillingType.")
    };

    public static bool TryParseWireValue(string? value, out PaymentBillingType billingType)
    {
        switch (value?.Trim().ToUpperInvariant())
        {
            case "PIX":
                billingType = PaymentBillingType.PIX;
                return true;
            case "CREDIT_CARD":
                billingType = PaymentBillingType.CREDIT_CARD;
                return true;
            case "VOUCHER":
                billingType = PaymentBillingType.VOUCHER;
                return true;
            case "CASH":
                billingType = PaymentBillingType.CASH;
                return true;
            default:
                billingType = default;
                return false;
        }
    }

    public static PaymentBillingType ParseWireValue(string value) =>
        TryParseWireValue(value, out var billingType)
            ? billingType
            : throw new ArgumentException($"Unknown PaymentBillingType wire value '{value}'.", nameof(value));
}

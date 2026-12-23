namespace CarStop.Domain.Enums;

public enum JourneyConfirmationAction
{
    CONFIRM_PARKED = 0,
    CONFIRM_PAYMENT = 1,
    CANCEL = 2
}

public static class JourneyConfirmationActionExtensions
{
    public static string ToWireValue(this JourneyConfirmationAction action) => action.ToString();

    public static bool TryParseWireValue(string? value, out JourneyConfirmationAction action) =>
        Enum.TryParse(value?.Trim(), ignoreCase: true, out action);

    public static JourneyConfirmationAction ParseWireValue(string value) =>
        TryParseWireValue(value, out var action)
            ? action
            : throw new ArgumentException($"Unknown JourneyConfirmationAction wire value '{value}'.", nameof(value));
}

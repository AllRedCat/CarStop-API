namespace CarStop.Domain.Enums;

public enum UserRole
{
    Admin = 0,
    Client = 1,
    User = 2
}

public static class UserRoleExtensions
{
    public static string ToWireValue(this UserRole role) => role switch
    {
        UserRole.Admin => "admin",
        UserRole.Client => "client",
        UserRole.User => "user",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Invalid UserRole.")
    };

    public static bool TryParseWireValue(string? value, out UserRole role)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "admin":
                role = UserRole.Admin;
                return true;
            case "client":
                role = UserRole.Client;
                return true;
            case "user":
                role = UserRole.User;
                return true;
            default:
                role = default;
                return false;
        }
    }

    public static UserRole ParseWireValue(string value) =>
        TryParseWireValue(value, out var role)
            ? role
            : throw new ArgumentException($"Unknown UserRole wire value '{value}'.", nameof(value));
}

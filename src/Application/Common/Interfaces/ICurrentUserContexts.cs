using CarStop.Domain.Enums;

namespace CarStop.Application.Common.Interfaces;

public interface ICurrentBackofficeUser
{
    bool IsAuthenticated { get; }
    int? UserId { get; }
    string? Email { get; }
    string? Name { get; }
    UserRole? Role { get; }
    string? TokenId { get; }
    DateTime? TokenExpiresAtUtc { get; }
    IReadOnlyList<int> AssignedParkingLotIds { get; }

    int GetRequiredUserId();
}

public interface ICurrentAppUser
{
    bool IsAuthenticated { get; }
    int? AppUserId { get; }
    string? Email { get; }
    string? Name { get; }
    string? TokenId { get; }
    DateTime? TokenExpiresAtUtc { get; }

    int GetRequiredAppUserId();
}

using CarStop.Domain.Enums;

namespace CarStop.Application.Common.Interfaces;

public interface IPasswordHasherService
{
    string HashPassword(string plainPassword);
    bool VerifyPassword(string hashedPassword, string providedPassword);
}

public sealed record JwtTokenResult(
    string AccessToken,
    string TokenId,
    DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    JwtTokenResult GenerateBackofficeToken(
        int userId,
        string email,
        string name,
        UserRole role,
        IEnumerable<int>? parkingLotIds = null);

    JwtTokenResult GenerateAppUserToken(
        int appUserId,
        string email,
        string name);
}

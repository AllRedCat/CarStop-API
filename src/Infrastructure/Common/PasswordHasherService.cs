using CarStop.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CarStop.Infrastructure.Common;

public sealed class PasswordHasherService : IPasswordHasherService
{
    private static readonly object MarkerUser = new();
    private readonly PasswordHasher<object> _hasher = new();

    public string HashPassword(string plainPassword)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plainPassword);
        return _hasher.HashPassword(MarkerUser, plainPassword);
    }

    public bool VerifyPassword(string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(hashedPassword) || string.IsNullOrEmpty(providedPassword))
        {
            return false;
        }

        var result = _hasher.VerifyHashedPassword(MarkerUser, hashedPassword, providedPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}

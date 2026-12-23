using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CarStop.Application.Common.Interfaces;
using CarStop.Application.Common.Security;
using CarStop.Domain.Common;
using CarStop.Domain.Enums;

namespace CarStop.WebApi.Security;

public sealed class HttpContextCurrentBackofficeUser : ICurrentBackofficeUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentBackofficeUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated =>
        Principal?.Identity?.IsAuthenticated == true &&
        string.Equals(
            Principal.FindFirstValue(AuthClaimTypes.Realm),
            AuthRealms.Backoffice,
            StringComparison.Ordinal);

    public int? UserId
    {
        get
        {
            if (!IsAuthenticated)
            {
                return null;
            }

            var raw = Principal?.FindFirstValue(AuthClaimTypes.UserId)
                      ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null;
        }
    }

    public string? Email => IsAuthenticated
        ? (Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Email))
        : null;

    public string? Name => IsAuthenticated ? Principal?.FindFirstValue(ClaimTypes.Name) : null;

    public UserRole? Role
    {
        get
        {
            if (!IsAuthenticated)
            {
                return null;
            }

            var raw = Principal?.FindFirstValue(ClaimTypes.Role);
            return UserRoleExtensions.TryParseWireValue(raw, out var role) ? role : null;
        }
    }

    public string? TokenId => IsAuthenticated ? Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti) : null;

    public DateTime? TokenExpiresAtUtc => IsAuthenticated ? ParseExpClaim(Principal) : null;

    public IReadOnlyList<int> AssignedParkingLotIds
    {
        get
        {
            if (!IsAuthenticated)
            {
                return [];
            }

            var raw = Principal?.FindFirstValue(AuthClaimTypes.ParkingLots);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return [];
            }

            return raw
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? (int?)id : null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToArray();
        }
    }

    public int GetRequiredUserId() =>
        UserId ?? throw new UnauthorizedDomainException("Sessão administrativa inválida ou expirada.");

    internal static DateTime? ParseExpClaim(ClaimsPrincipal? principal)
    {
        var raw = principal?.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
        }

        return null;
    }
}

public sealed class HttpContextCurrentAppUser : ICurrentAppUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentAppUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated =>
        Principal?.Identity?.IsAuthenticated == true &&
        string.Equals(
            Principal.FindFirstValue(AuthClaimTypes.Realm),
            AuthRealms.AppUser,
            StringComparison.Ordinal);

    public int? AppUserId
    {
        get
        {
            if (!IsAuthenticated)
            {
                return null;
            }

            var raw = Principal?.FindFirstValue(AuthClaimTypes.UserId)
                      ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null;
        }
    }

    public string? Email => IsAuthenticated
        ? (Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Email))
        : null;

    public string? Name => IsAuthenticated ? Principal?.FindFirstValue(ClaimTypes.Name) : null;

    public string? TokenId => IsAuthenticated ? Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti) : null;

    public DateTime? TokenExpiresAtUtc => IsAuthenticated ? HttpContextCurrentBackofficeUser.ParseExpClaim(Principal) : null;

    public int GetRequiredAppUserId() =>
        AppUserId ?? throw new UnauthorizedDomainException("Usuário do aplicativo não autenticado.");
}

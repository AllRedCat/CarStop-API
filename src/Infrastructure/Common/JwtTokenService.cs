using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CarStop.Application.Common.Interfaces;
using CarStop.Application.Common.Security;
using CarStop.Domain.Common;
using CarStop.Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CarStop.Infrastructure.Common;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public JwtRealmOptions Backoffice { get; set; } = new()
    {
        Issuer = "CarStop.Backoffice",
        Audience = "CarStop.Backoffice.Clients",
        SecretKey = "CarStop_Dev_Backoffice_Secret_Key_Must_Be_At_Least_32_Bytes_Long!",
        ExpirationMinutes = 480
    };

    public JwtRealmOptions AppUser { get; set; } = new()
    {
        Issuer = "CarStop.App",
        Audience = "CarStop.App.Drivers",
        SecretKey = "CarStop_Dev_MobileApp_Secret_Key_Must_Be_At_Least_32_Bytes_Long!!",
        ExpirationMinutes = 10080
    };
}

public sealed class JwtRealmOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, IDateTimeProvider dateTimeProvider)
    {
        _options = options.Value;
        _dateTimeProvider = dateTimeProvider;
    }

    public JwtTokenResult GenerateBackofficeToken(
        int userId,
        string email,
        string name,
        UserRole role,
        IEnumerable<int>? parkingLotIds = null)
    {
        var jti = Guid.NewGuid().ToString("N");
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.NameIdentifier, userId.ToString(CultureInfo.InvariantCulture)),
            new(AuthClaimTypes.UserId, userId.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Email, email),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Role, role.ToWireValue()),
            new(AuthClaimTypes.Realm, AuthRealms.Backoffice),
            new(JwtRegisteredClaimNames.Jti, jti)
        };

        if (parkingLotIds is not null)
        {
            var idsCsv = string.Join(",", parkingLotIds.Distinct());
            if (!string.IsNullOrEmpty(idsCsv))
            {
                claims.Add(new Claim(AuthClaimTypes.ParkingLots, idsCsv));
            }
        }

        return CreateToken(_options.Backoffice, claims, jti);
    }

    public JwtTokenResult GenerateAppUserToken(
        int appUserId,
        string email,
        string name)
    {
        var jti = Guid.NewGuid().ToString("N");
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, appUserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.NameIdentifier, appUserId.ToString(CultureInfo.InvariantCulture)),
            new(AuthClaimTypes.UserId, appUserId.ToString(CultureInfo.InvariantCulture)),
            new(JwtRegisteredClaimNames.Email, email),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Name, name),
            new(AuthClaimTypes.Realm, AuthRealms.AppUser),
            new(JwtRegisteredClaimNames.Jti, jti)
        };

        return CreateToken(_options.AppUser, claims, jti);
    }

    private JwtTokenResult CreateToken(JwtRealmOptions realmOptions, IEnumerable<Claim> claims, string jti)
    {
        var now = _dateTimeProvider.UtcNow;
        var expiresAt = now.AddMinutes(realmOptions.ExpirationMinutes > 0 ? realmOptions.ExpirationMinutes : 60);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(realmOptions.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var descriptor = new JwtSecurityToken(
            issuer: realmOptions.Issuer,
            audience: realmOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var encoded = new JwtSecurityTokenHandler().WriteToken(descriptor);
        return new JwtTokenResult(encoded, jti, expiresAt);
    }
}

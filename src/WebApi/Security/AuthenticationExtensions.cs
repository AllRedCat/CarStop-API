using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CarStop.Application.Common.Interfaces;
using CarStop.Application.Common.Models;
using CarStop.Application.Common.Security;
using CarStop.Domain.Enums;
using CarStop.Infrastructure.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CarStop.WebApi.Security;

public static class AuthenticationExtensions
{
    public const string SmartDualRealmScheme = "SmartDualRealm";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static IServiceCollection AddCarStopAuthenticationAndAuthorization(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = SmartDualRealmScheme;
                options.DefaultAuthenticateScheme = SmartDualRealmScheme;
                options.DefaultChallengeScheme = SmartDualRealmScheme;
            })
            .AddPolicyScheme(SmartDualRealmScheme, "Dual-Realm Selector", options =>
            {
                options.ForwardDefaultSelector = SelectSchemeForRequest;
            })
            .AddJwtBearer(AuthSchemes.Backoffice, options =>
            {
                ConfigureJwtBearer(
                    options,
                    jwtOptions.Backoffice,
                    expectedRealm: AuthRealms.Backoffice,
                    blacklistKeyFactory: RedisKeyNamespaces.BackofficeBlacklist,
                    cookieNames: ["carstop_session", "session", "token"]);
            })
            .AddJwtBearer(AuthSchemes.AppUser, options =>
            {
                ConfigureJwtBearer(
                    options,
                    jwtOptions.AppUser,
                    expectedRealm: AuthRealms.AppUser,
                    blacklistKeyFactory: RedisKeyNamespaces.AppUserBlacklist,
                    cookieNames: ["carstop_app_token"]);
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.AdminOnly, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.Backoffice);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(AuthClaimTypes.Realm, AuthRealms.Backoffice);
                policy.RequireRole(UserRole.Admin.ToWireValue());
            })
            .AddPolicy(AuthPolicies.ClientOrAdmin, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.Backoffice);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(AuthClaimTypes.Realm, AuthRealms.Backoffice);
                policy.RequireRole(
                    UserRole.Admin.ToWireValue(),
                    UserRole.Client.ToWireValue());
            })
            .AddPolicy(AuthPolicies.OperatorOrAbove, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.Backoffice);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(AuthClaimTypes.Realm, AuthRealms.Backoffice);
                policy.RequireRole(
                    UserRole.Admin.ToWireValue(),
                    UserRole.Client.ToWireValue(),
                    UserRole.User.ToWireValue());
            })
            .AddPolicy(AuthPolicies.AppUserOnly, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.AppUser);
                policy.RequireAuthenticatedUser();
                policy.RequireClaim(AuthClaimTypes.Realm, AuthRealms.AppUser);
            });

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentBackofficeUser, HttpContextCurrentBackofficeUser>();
        services.AddScoped<ICurrentAppUser, HttpContextCurrentAppUser>();

        return services;
    }

    private static void ConfigureJwtBearer(
        JwtBearerOptions options,
        JwtRealmOptions realmOptions,
        string expectedRealm,
        Func<string, string> blacklistKeyFactory,
        string[] cookieNames)
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = realmOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = realmOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(realmOptions.SecretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var authHeader = context.Request.Headers.Authorization.ToString();
                if (!string.IsNullOrWhiteSpace(authHeader) &&
                    authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.CompletedTask;
                }

                foreach (var cookieName in cookieNames)
                {
                    if (context.Request.Cookies.TryGetValue(cookieName, out var cookieToken) &&
                        !string.IsNullOrWhiteSpace(cookieToken))
                    {
                        context.Token = cookieToken;
                        return Task.CompletedTask;
                    }
                }

                if (context.HttpContext.WebSockets.IsWebSocketRequest &&
                    context.Request.Query.TryGetValue("access_token", out var wsToken) &&
                    !string.IsNullOrWhiteSpace(wsToken))
                {
                    context.Token = wsToken.ToString();
                }

                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var realm = context.Principal?.FindFirstValue(AuthClaimTypes.Realm);
                if (!string.Equals(realm, expectedRealm, StringComparison.Ordinal))
                {
                    context.Fail("Token realm mismatch.");
                    return;
                }

                var jti = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
                if (!string.IsNullOrWhiteSpace(jti))
                {
                    var cache = context.HttpContext.RequestServices.GetRequiredService<ICacheService>();
                    var isRevoked = await cache.ExistsAsync(blacklistKeyFactory(jti), context.HttpContext.RequestAborted);
                    if (isRevoked)
                    {
                        context.Fail("Token has been revoked.");
                    }
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var payload = new ErrorMessageResponse("Não autorizado.");
                    await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
                }
            },
            OnForbidden = async context =>
            {
                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var payload = new ErrorMessageResponse("Acesso negado.");
                    await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
                }
            }
        };
    }

    private static string SelectSchemeForRequest(HttpContext context)
    {
        var token = ExtractBearerOrCookieToken(context);
        if (!string.IsNullOrWhiteSpace(token))
        {
            try
            {
                var handler = new JwtSecurityTokenHandler();
                if (handler.CanReadToken(token))
                {
                    var jwt = handler.ReadJwtToken(token);
                    var realm = jwt.Claims.FirstOrDefault(c => c.Type == AuthClaimTypes.Realm)?.Value;
                    if (string.Equals(realm, AuthRealms.AppUser, StringComparison.Ordinal))
                    {
                        return AuthSchemes.AppUser;
                    }

                    if (string.Equals(realm, AuthRealms.Backoffice, StringComparison.Ordinal))
                    {
                        return AuthSchemes.Backoffice;
                    }
                }
            }
            catch
            {
                // Fall through to path heuristic
            }
        }

        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/app/users/me", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/app/users/logout", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/app/users/campaigns", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/app/users/vouchers", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/cards", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/payment", StringComparison.OrdinalIgnoreCase))
        {
            return AuthSchemes.AppUser;
        }

        return AuthSchemes.Backoffice;
    }

    private static string? ExtractBearerOrCookieToken(HttpContext context)
    {
        var authHeader = context.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authHeader) &&
            authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authHeader["Bearer ".Length..].Trim();
        }

        if (context.Request.Cookies.TryGetValue("carstop_app_token", out var appCookie) &&
            !string.IsNullOrWhiteSpace(appCookie))
        {
            return appCookie;
        }

        if (context.Request.Cookies.TryGetValue("carstop_session", out var boCookie) &&
            !string.IsNullOrWhiteSpace(boCookie))
        {
            return boCookie;
        }

        return null;
    }
}

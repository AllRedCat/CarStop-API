using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CarStop.Application.Common.Interfaces;
using CarStop.Application.Common.Security;
using CarStop.Domain.Common;
using CarStop.Domain.Enums;
using CarStop.Infrastructure.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using Xunit;

namespace CarStop.Tests.Foundation;

[ApiController]
[Route("__test")]
public sealed class FoundationProbeController : ControllerBase
{
    public sealed record SampleValidatedRequest([Required(ErrorMessage = "O campo nome é obrigatório.")] string? Name);

    [HttpGet("auth/admin")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public IActionResult AdminEndpoint([FromServices] ICurrentBackofficeUser user) =>
        Ok(new { userId = user.UserId, role = user.Role?.ToWireValue() });

    [HttpGet("auth/client-or-admin")]
    [Authorize(Policy = AuthPolicies.ClientOrAdmin)]
    public IActionResult ClientOrAdminEndpoint([FromServices] ICurrentBackofficeUser user) =>
        Ok(new { userId = user.UserId, role = user.Role?.ToWireValue() });

    [HttpGet("auth/operator-or-above")]
    [Authorize(Policy = AuthPolicies.OperatorOrAbove)]
    public IActionResult OperatorOrAboveEndpoint([FromServices] ICurrentBackofficeUser user) =>
        Ok(new
        {
            userId = user.UserId,
            role = user.Role?.ToWireValue(),
            lots = user.AssignedParkingLotIds
        });

    [HttpGet("auth/app-user")]
    [Authorize(Policy = AuthPolicies.AppUserOnly)]
    public IActionResult AppUserEndpoint([FromServices] ICurrentAppUser appUser) =>
        Ok(new { appUserId = appUser.AppUserId, email = appUser.Email });

    [HttpPost("validation")]
    public IActionResult ValidationEndpoint([FromBody] SampleValidatedRequest request) =>
        Ok(new { name = request.Name });

    [HttpGet("errors/{code:int}")]
    public IActionResult ErrorEndpoint(int code) =>
        throw (code switch
        {
            400 => new DomainValidationException("Campo inválido."),
            401 => new UnauthorizedDomainException("Credenciais inválidas."),
            403 => new ForbiddenDomainException("Sem permissão."),
            404 => new NotFoundDomainException("Registro não encontrado."),
            409 => new ConflictDomainException("Conflito de estado."),
            422 => new UnprocessableDomainException("Regra de negócio violada."),
            _ => new InvalidOperationException("Explosão interna simulada.")
        });
}

public sealed class FoundationWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = ""
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IConnectionMultiplexer>();
            services.RemoveAll<ICacheService>();
            services.AddSingleton<ICacheService>(new RedisCacheService(NullLogger<RedisCacheService>.Instance, null));

            services.AddControllers()
                .PartManager.ApplicationParts.Add(new AssemblyPart(typeof(FoundationProbeController).Assembly));
        });
    }
}

public sealed class WebApiFoundationIntegrationTests : IClassFixture<FoundationWebApplicationFactory>
{
    private readonly FoundationWebApplicationFactory _factory;

    public WebApiFoundationIntegrationTests(FoundationWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthAndSwagger_ShouldRespondOk()
    {
        using var client = _factory.CreateClient();

        var healthResp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
        using var healthJson = JsonDocument.Parse(await healthResp.Content.ReadAsStringAsync());
        Assert.Equal("healthy", healthJson.RootElement.GetProperty("status").GetString());

        var swaggerResp = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, swaggerResp.StatusCode);
    }

    [Theory]
    [InlineData(400, "Campo inválido.")]
    [InlineData(401, "Credenciais inválidas.")]
    [InlineData(403, "Sem permissão.")]
    [InlineData(404, "Registro não encontrado.")]
    [InlineData(409, "Conflito de estado.")]
    [InlineData(422, "Regra de negócio violada.")]
    [InlineData(500, "Erro interno do servidor.")]
    public async Task GlobalExceptionMiddleware_ShouldReturnStandardLegacyMessageJson(
        int statusCode,
        string expectedMessage)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync($"/__test/errors/{statusCode}");

        Assert.Equal(statusCode, (int)response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedMessage, json.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task InvalidModelState_ShouldReturnLegacyMessageJsonInsteadOfProblemDetails()
    {
        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/__test/validation", new { name = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("O campo nome é obrigatório.", json.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task DualRealmAuthAndRbacPolicies_ShouldEnforceRolesRealmIsolationAndRevocation()
    {
        var jwtService = _factory.Services.GetRequiredService<IJwtTokenService>();
        var cacheService = _factory.Services.GetRequiredService<ICacheService>();

        var adminToken = jwtService.GenerateBackofficeToken(1, "admin@carstop.com.br", "Admin", UserRole.Admin);
        var clientToken = jwtService.GenerateBackofficeToken(2, "owner@carstop.com.br", "Owner", UserRole.Client, [10, 20]);
        var operatorToken = jwtService.GenerateBackofficeToken(3, "op@carstop.com.br", "Operator", UserRole.User, [10]);
        var driverToken = jwtService.GenerateAppUserToken(99, "driver@carstop.com.br", "Driver");

        // 1. Unauthenticated request returns 401 with { "message": "..." }
        using var anonClient = _factory.CreateClient();
        var unauthResp = await anonClient.GetAsync("/__test/auth/admin");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthResp.StatusCode);
        using var unauthDoc = JsonDocument.Parse(await unauthResp.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(unauthDoc.RootElement.GetProperty("message").GetString()));

        // 2. Admin passes AdminOnly, ClientOrAdmin, OperatorOrAbove, but is rejected on AppUserOnly
        using var adminHttp = CreateAuthenticatedClient(adminToken.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await adminHttp.GetAsync("/__test/auth/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminHttp.GetAsync("/__test/auth/client-or-admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await adminHttp.GetAsync("/__test/auth/operator-or-above")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await adminHttp.GetAsync("/__test/auth/app-user")).StatusCode);

        // 3. Client (Owner) gets 403 on AdminOnly, 200 on ClientOrAdmin & OperatorOrAbove
        using var ownerHttp = CreateAuthenticatedClient(clientToken.AccessToken);
        var ownerAdminResp = await ownerHttp.GetAsync("/__test/auth/admin");
        Assert.Equal(HttpStatusCode.Forbidden, ownerAdminResp.StatusCode);
        using var forbiddenDoc = JsonDocument.Parse(await ownerAdminResp.Content.ReadAsStringAsync());
        Assert.False(string.IsNullOrWhiteSpace(forbiddenDoc.RootElement.GetProperty("message").GetString()));
        Assert.Equal(HttpStatusCode.OK, (await ownerHttp.GetAsync("/__test/auth/client-or-admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ownerHttp.GetAsync("/__test/auth/operator-or-above")).StatusCode);

        // 4. Operator (user) gets 403 on AdminOnly & ClientOrAdmin, 200 on OperatorOrAbove with parking lot IDs
        using var operatorHttp = CreateAuthenticatedClient(operatorToken.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorHttp.GetAsync("/__test/auth/admin")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operatorHttp.GetAsync("/__test/auth/client-or-admin")).StatusCode);
        var opOkResp = await operatorHttp.GetAsync("/__test/auth/operator-or-above");
        Assert.Equal(HttpStatusCode.OK, opOkResp.StatusCode);
        using var opDoc = JsonDocument.Parse(await opOkResp.Content.ReadAsStringAsync());
        Assert.Equal(3, opDoc.RootElement.GetProperty("userId").GetInt32());
        Assert.Equal("user", opDoc.RootElement.GetProperty("role").GetString());
        Assert.Equal(10, opDoc.RootElement.GetProperty("lots")[0].GetInt32());

        // 5. AppUser passes AppUserOnly, rejected on all Backoffice endpoints
        using var driverHttp = CreateAuthenticatedClient(driverToken.AccessToken);
        var driverOkResp = await driverHttp.GetAsync("/__test/auth/app-user");
        Assert.Equal(HttpStatusCode.OK, driverOkResp.StatusCode);
        using var driverDoc = JsonDocument.Parse(await driverOkResp.Content.ReadAsStringAsync());
        Assert.Equal(99, driverDoc.RootElement.GetProperty("appUserId").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, (await driverHttp.GetAsync("/__test/auth/operator-or-above")).StatusCode);

        // 6. Token revocation via Redis blacklist key immediately invalidates session
        await cacheService.SetStringAsync(
            RedisKeyNamespaces.AppUserBlacklist(driverToken.TokenId),
            "revoked",
            TimeSpan.FromMinutes(10));
        Assert.Equal(HttpStatusCode.Unauthorized, (await driverHttp.GetAsync("/__test/auth/app-user")).StatusCode);
    }

    private HttpClient CreateAuthenticatedClient(string bearerToken)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        return client;
    }
}

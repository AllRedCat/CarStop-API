using CarStop.Application.Common.Interfaces;
using CarStop.Infrastructure.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CarStop.Tests.Foundation;

public sealed class ModuleInstallerAndServicesTests
{
    public interface ISampleWaveModuleService
    {
        string ModuleName { get; }
    }

    private sealed class SampleWaveModuleService : ISampleWaveModuleService
    {
        public string ModuleName => "WS-Sample";
    }

    public sealed class ProbeModuleInstaller : IModuleInstaller
    {
        public void Install(IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<ISampleWaveModuleService, SampleWaveModuleService>();
        }
    }

    [Fact]
    public void InstallModulesFromAssemblies_ShouldAutoDiscoverAndRegisterModuleServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Redis"] = ""
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCarStopInfrastructure(configuration, typeof(ProbeModuleInstaller).Assembly);

        using var provider = services.BuildServiceProvider();
        var moduleService = provider.GetService<ISampleWaveModuleService>();

        Assert.NotNull(moduleService);
        Assert.Equal("WS-Sample", moduleService!.ModuleName);

        // Verify cross-module default stubs are registered
        Assert.NotNull(provider.GetService<IEmailService>());
        Assert.NotNull(provider.GetService<IImageStorageService>());
        Assert.NotNull(provider.GetService<IParkingAvailabilityCache>());
        Assert.NotNull(provider.GetService<IPaymentNotificationHub>());
    }

    [Fact]
    public void PasswordHasherService_ShouldHashAndVerifyPasswords()
    {
        var hasher = new PasswordHasherService();
        var hash = hasher.HashPassword("S3cur3P@ss!");

        Assert.NotEqual("S3cur3P@ss!", hash);
        Assert.True(hasher.VerifyPassword(hash, "S3cur3P@ss!"));
        Assert.False(hasher.VerifyPassword(hash, "WrongPassword"));
    }

    [Fact]
    public async Task RedisCacheService_FallbackMode_ShouldSupportStringsTtlIdempotencyAndSets()
    {
        var cache = new RedisCacheService(NullLogger<RedisCacheService>.Instance, multiplexer: null);

        await cache.SetAsync("test:obj", new { Count = 7 }, TimeSpan.FromMinutes(5));
        Assert.True(await cache.ExistsAsync("test:obj"));

        var ttl = await cache.GetTimeToLiveAsync("test:obj");
        Assert.NotNull(ttl);
        Assert.True(ttl!.Value > TimeSpan.Zero);

        var firstLock = await cache.SetIfNotExistsAsync(
            RedisKeyNamespaces.AsaasWebhookIdempotency("evt_123"),
            "1",
            TimeSpan.FromHours(1));
        var duplicateLock = await cache.SetIfNotExistsAsync(
            RedisKeyNamespaces.AsaasWebhookIdempotency("evt_123"),
            "1",
            TimeSpan.FromHours(1));

        Assert.True(firstLock);
        Assert.False(duplicateLock);

        var setKey = RedisKeyNamespaces.LotActiveJourneys(15);
        await cache.SetAddAsync(setKey, "101");
        await cache.SetAddAsync(setKey, "102");
        var members = await cache.SetMembersAsync(setKey);
        Assert.Contains("101", members);
        Assert.Contains("102", members);

        await cache.SetRemoveAsync(setKey, "101");
        members = await cache.SetMembersAsync(setKey);
        Assert.Single(members);
        Assert.Contains("102", members);
    }
}

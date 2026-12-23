using System.Xml.Linq;
using CarStop.Application.Common.Models;
using CarStop.Domain.Common;
using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using CarStop.Infrastructure.Persistence;
using Xunit;

namespace CarStop.Tests.Foundation;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_ShouldHaveZeroExternalOrLayerDependencies()
    {
        var domainAssembly = typeof(Entity<>).Assembly;
        var referencedNames = domainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedNames, n => n.StartsWith("CarStop.", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("StackExchange.Redis", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Pomelo.", StringComparison.Ordinal));
    }

    [Fact]
    public void Domain_Csproj_ShouldContainZeroNuGetPackagesOrProjectReferences()
    {
        var repoRoot = FindRepoRoot();
        var domainCsproj = Path.Combine(repoRoot, "src", "Domain", "CarStop.Domain.csproj");
        var doc = XDocument.Load(domainCsproj);

        Assert.Empty(doc.Descendants("PackageReference"));
        Assert.Empty(doc.Descendants("ProjectReference"));
    }

    [Fact]
    public void Application_ShouldOnlyReferenceDomainLayer()
    {
        var appAssembly = typeof(PagedResponse<>).Assembly;
        var referencedNames = appAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("CarStop.Domain", referencedNames);
        Assert.DoesNotContain("CarStop.Infrastructure", referencedNames);
        Assert.DoesNotContain("CarStop.WebApi", referencedNames);
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("StackExchange.Redis", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedNames, n => n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Infrastructure_ShouldNotReferenceWebApi()
    {
        var infraAssembly = typeof(CarStopDbContext).Assembly;
        var referencedNames = infraAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("CarStop.Domain", referencedNames);
        Assert.Contains("CarStop.Application", referencedNames);
        Assert.DoesNotContain("CarStop.WebApi", referencedNames);
    }

    [Fact]
    public void Domain_ShouldContainAllNineEnumsAndAllCoreEntities()
    {
        var expectedEnums = new[]
        {
            typeof(UserRole),
            typeof(ParkingLotStatus),
            typeof(ParkingLotTier),
            typeof(RecordParkingType),
            typeof(RecordParkingOrigin),
            typeof(PaymentBillingType),
            typeof(PaymentStatus),
            typeof(JourneyStatus),
            typeof(JourneyConfirmationAction)
        };

        Assert.Equal(9, expectedEnums.Length);
        Assert.All(expectedEnums, t => Assert.True(t.IsEnum));

        var expectedEntities = new[]
        {
            typeof(User),
            typeof(ParkingLotOperator),
            typeof(ParkingLot),
            typeof(WaitListEntry),
            typeof(AppUser),
            typeof(Vehicle),
            typeof(CreditCard),
            typeof(TransportDepartment),
            typeof(PublicParkingLot),
            typeof(Sensor),
            typeof(RecordParking),
            typeof(Payment),
            typeof(Campaign),
            typeof(Voucher),
            typeof(UserVoucher),
            typeof(Journey),
            typeof(Ticket),
            typeof(Image)
        };

        Assert.All(expectedEntities, t => Assert.Equal(typeof(Entity<>).Assembly, t.Assembly));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CarStop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Could not locate CarStop.sln root directory.");
    }
}

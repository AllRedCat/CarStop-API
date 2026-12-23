using CarStop.Domain.Entities;
using CarStop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace CarStop.Tests.Foundation;

public sealed class PersistenceModelTests
{
    private static CarStopDbContext CreateDesignTimeContext() =>
        new CarStopDbContextFactory().CreateDbContext([]);

    [Fact]
    public void Model_ShouldNeverUseFloatOrDoubleColumns()
    {
        using var context = CreateDesignTimeContext();
        foreach (var entityType in context.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                Assert.NotEqual(typeof(float), property.ClrType);
                Assert.NotEqual(typeof(float?), property.ClrType);
                Assert.NotEqual(typeof(double), property.ClrType);
                Assert.NotEqual(typeof(double?), property.ClrType);
            }
        }
    }

    [Theory]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.FirstHourPrice), 10, 2)]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.AdditionalHourPrice), 10, 2)]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.PriceWeek), 10, 2)]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.PriceMonth), 10, 2)]
    [InlineData(typeof(WaitListEntry), nameof(WaitListEntry.PriceFirstHour), 10, 2)]
    [InlineData(typeof(WaitListEntry), nameof(WaitListEntry.PriceOtherHours), 10, 2)]
    [InlineData(typeof(WaitListEntry), nameof(WaitListEntry.PriceWeek), 10, 2)]
    [InlineData(typeof(WaitListEntry), nameof(WaitListEntry.PriceMonth), 10, 2)]
    [InlineData(typeof(TransportDepartment), nameof(TransportDepartment.Price), 10, 2)]
    [InlineData(typeof(Payment), nameof(Payment.Value), 10, 2)]
    [InlineData(typeof(Payment), nameof(Payment.TotalValue), 10, 2)]
    [InlineData(typeof(Payment), nameof(Payment.AsaasFee), 10, 2)]
    [InlineData(typeof(Payment), nameof(Payment.PlatformFee), 10, 2)]
    [InlineData(typeof(Ticket), nameof(Ticket.Value), 10, 2)]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.Latitude), 10, 7)]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.Longitude), 11, 7)]
    [InlineData(typeof(PublicParkingLot), nameof(PublicParkingLot.Latitude), 10, 7)]
    [InlineData(typeof(PublicParkingLot), nameof(PublicParkingLot.Longitude), 11, 7)]
    [InlineData(typeof(Sensor), nameof(Sensor.Latitude), 10, 7)]
    [InlineData(typeof(Sensor), nameof(Sensor.Longitude), 11, 7)]
    [InlineData(typeof(Journey), nameof(Journey.StartLatitude), 10, 7)]
    [InlineData(typeof(Journey), nameof(Journey.StartLongitude), 11, 7)]
    [InlineData(typeof(Journey), nameof(Journey.CurrentLatitude), 10, 7)]
    [InlineData(typeof(Journey), nameof(Journey.CurrentLongitude), 11, 7)]
    [InlineData(typeof(Journey), nameof(Journey.DestinationLatitude), 10, 7)]
    [InlineData(typeof(Journey), nameof(Journey.DestinationLongitude), 11, 7)]
    public void Model_ShouldEnforceExactDecimalPrecisionsForMoneyAndCoordinates(
        Type clrEntityType,
        string propertyName,
        int expectedPrecision,
        int expectedScale)
    {
        using var context = CreateDesignTimeContext();
        var entityType = context.Model.FindEntityType(clrEntityType);
        Assert.NotNull(entityType);

        var property = entityType!.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.Equal(expectedPrecision, property!.GetPrecision());
        Assert.Equal(expectedScale, property.GetScale());
    }

    [Theory]
    [InlineData(typeof(ParkingLot), nameof(ParkingLot.OperatingSchedule))]
    [InlineData(typeof(WaitListEntry), nameof(WaitListEntry.OperatingSchedule))]
    [InlineData(typeof(TransportDepartment), nameof(TransportDepartment.OperationalSchedule))]
    [InlineData(typeof(TransportDepartment), nameof(TransportDepartment.BankAccount))]
    [InlineData(typeof(PublicParkingLot), nameof(PublicParkingLot.OperationalSchedule))]
    public void Model_ShouldMapSchedulesAndStructuredValueObjectsAsJsonColumns(
        Type clrEntityType,
        string propertyName)
    {
        using var context = CreateDesignTimeContext();
        var entityType = context.Model.FindEntityType(clrEntityType)!;
        var property = entityType.FindProperty(propertyName)!;

        Assert.Equal("json", property.GetColumnType());
    }

    [Fact]
    public void Model_ShouldConfigureGlobalSoftDeleteQueryFiltersOnAppUserAndParkingLot()
    {
        using var context = CreateDesignTimeContext();

        var appUserEntity = context.Model.FindEntityType(typeof(AppUser))!;
        var parkingLotEntity = context.Model.FindEntityType(typeof(ParkingLot))!;

        Assert.NotNull(appUserEntity.GetQueryFilter());
        Assert.NotNull(parkingLotEntity.GetQueryFilter());
    }

    [Fact]
    public void Model_ShouldDefineAllRequiredUniqueAndCompositeIndexes()
    {
        using var context = CreateDesignTimeContext();

        AssertHasIndex(context.Model, typeof(User), [nameof(User.Email)], expectUnique: true);
        AssertHasIndex(context.Model, typeof(User), [nameof(User.Cpf)], expectUnique: true);
        AssertHasIndex(context.Model, typeof(AppUser), [nameof(AppUser.Email)], expectUnique: true);
        AssertHasIndex(context.Model, typeof(Image), [nameof(Image.Uuid)], expectUnique: true);
        AssertHasIndex(context.Model, typeof(Vehicle), [nameof(Vehicle.AppUserId), nameof(Vehicle.VehiclePlate)], expectUnique: true);

        AssertHasIndex(
            context.Model,
            typeof(RecordParking),
            [nameof(RecordParking.ParkingLotId), nameof(RecordParking.IsActive), nameof(RecordParking.Carplate)],
            expectUnique: false);
        AssertHasIndex(
            context.Model,
            typeof(RecordParking),
            [nameof(RecordParking.EntryTime), nameof(RecordParking.ExitTime)],
            expectUnique: false);
        AssertHasIndex(
            context.Model,
            typeof(Payment),
            [nameof(Payment.AsaasId)],
            expectUnique: false);
    }

    private static void AssertHasIndex(
        IModel model,
        Type clrEntityType,
        string[] propertyNames,
        bool expectUnique)
    {
        var entityType = model.FindEntityType(clrEntityType);
        Assert.NotNull(entityType);

        var matchingIndex = entityType!
            .GetIndexes()
            .FirstOrDefault(idx =>
                idx.Properties.Select(p => p.Name).SequenceEqual(propertyNames, StringComparer.Ordinal));

        Assert.True(
            matchingIndex is not null,
            $"Expected index ({string.Join(", ", propertyNames)}) on {clrEntityType.Name}.");

        if (expectUnique)
        {
            Assert.True(matchingIndex!.IsUnique, $"Expected index ({string.Join(", ", propertyNames)}) on {clrEntityType.Name} to be unique.");
        }
    }
}

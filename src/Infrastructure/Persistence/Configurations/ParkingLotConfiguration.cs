using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using CarStop.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class ParkingLotConfiguration : IEntityTypeConfiguration<ParkingLot>
{
    public void Configure(EntityTypeBuilder<ParkingLot> builder)
    {
        builder.ToTable("parking_lots");

        builder.HasKey(p => p.Id);

        builder.HasQueryFilter(p => p.Status != ParkingLotStatus.Deleted);

        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Cnpj).HasMaxLength(18);
        builder.Property(p => p.Image).HasMaxLength(512);
        builder.Property(p => p.Email).HasMaxLength(255);
        builder.Property(p => p.Telephone).HasMaxLength(30);

        builder.Property(p => p.FirstHourPrice).HasPrecision(10, 2);
        builder.Property(p => p.AdditionalHourPrice).HasPrecision(10, 2);
        builder.Property(p => p.PriceWeek).HasPrecision(10, 2);
        builder.Property(p => p.PriceMonth).HasPrecision(10, 2);

        builder.Property(p => p.Cep).HasMaxLength(10).IsRequired();
        builder.Property(p => p.Address).HasMaxLength(255).IsRequired();
        builder.Property(p => p.Number).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Neighborhood).HasMaxLength(120).IsRequired();
        builder.Property(p => p.State).HasMaxLength(2).IsRequired();
        builder.Property(p => p.City).HasMaxLength(120).IsRequired();

        builder.Property(p => p.Latitude).HasPrecision(10, 7).IsRequired();
        builder.Property(p => p.Longitude).HasPrecision(11, 7).IsRequired();

        builder.Property(p => p.OperatingSchedule)
            .HasConversion(
                JsonValueConversion.CreateNonNullConverter<List<OperatingScheduleSlot>>(() => []),
                JsonValueConversion.CreateValueComparer<List<OperatingScheduleSlot>>())
            .HasColumnType("json")
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion(
                v => v.ToWireValue(),
                v => ParkingLotStatusExtensions.ParseWireValue(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.Tier)
            .HasConversion(
                v => v.ToWireValue(),
                v => ParkingLotTierExtensions.ParseWireValue(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(p => p.Owner)
            .WithMany(u => u.OwnedParkingLots)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(p => p.State);
        builder.HasIndex(p => p.Status);
    }
}

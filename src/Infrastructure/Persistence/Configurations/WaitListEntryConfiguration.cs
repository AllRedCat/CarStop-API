using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using CarStop.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class WaitListEntryConfiguration : IEntityTypeConfiguration<WaitListEntry>
{
    public void Configure(EntityTypeBuilder<WaitListEntry> builder)
    {
        builder.ToTable("wait_list_entries");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Email).HasMaxLength(255).IsRequired();
        builder.Property(w => w.Name).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Cpf).HasMaxLength(14).IsRequired();
        builder.Property(w => w.Phone).HasMaxLength(30).IsRequired();
        builder.Property(w => w.Cep).HasMaxLength(10).IsRequired();
        builder.Property(w => w.Address).HasMaxLength(255).IsRequired();
        builder.Property(w => w.Number).HasMaxLength(30).IsRequired();
        builder.Property(w => w.Neighborhood).HasMaxLength(120).IsRequired();
        builder.Property(w => w.State).HasMaxLength(2).IsRequired();
        builder.Property(w => w.City).HasMaxLength(120).IsRequired();

        builder.Property(w => w.ParkingLotName).HasMaxLength(200).IsRequired();
        builder.Property(w => w.ParkingLotCep).HasMaxLength(10).IsRequired();
        builder.Property(w => w.ParkingLotAddress).HasMaxLength(255).IsRequired();
        builder.Property(w => w.ParkingLotNumber).HasMaxLength(30).IsRequired();
        builder.Property(w => w.ParkingLotNeighborhood).HasMaxLength(120).IsRequired();
        builder.Property(w => w.ParkingLotState).HasMaxLength(2).IsRequired();
        builder.Property(w => w.ParkingLotCity).HasMaxLength(120).IsRequired();

        builder.Property(w => w.Cnpj).HasMaxLength(18).IsRequired();
        builder.Property(w => w.PixKey).HasMaxLength(255).IsRequired();

        builder.Property(w => w.Profile)
            .HasConversion(
                v => v.ToWireValue(),
                v => UserRoleExtensions.ParseWireValue(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(w => w.PriceFirstHour).HasPrecision(10, 2);
        builder.Property(w => w.PriceOtherHours).HasPrecision(10, 2);
        builder.Property(w => w.PriceWeek).HasPrecision(10, 2);
        builder.Property(w => w.PriceMonth).HasPrecision(10, 2);

        builder.Property(w => w.OperatingSchedule)
            .HasConversion(
                JsonValueConversion.CreateNonNullConverter<List<OperatingScheduleSlot>>(() => []),
                JsonValueConversion.CreateValueComparer<List<OperatingScheduleSlot>>())
            .HasColumnType("json")
            .IsRequired();

        builder.HasIndex(w => w.Email);
        builder.HasIndex(w => w.Cpf);
    }
}

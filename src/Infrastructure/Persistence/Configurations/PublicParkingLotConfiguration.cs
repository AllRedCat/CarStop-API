using CarStop.Domain.Entities;
using CarStop.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class PublicParkingLotConfiguration : IEntityTypeConfiguration<PublicParkingLot>
{
    public void Configure(EntityTypeBuilder<PublicParkingLot> builder)
    {
        builder.ToTable("public_parking_lots");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Address).HasMaxLength(255).IsRequired();
        builder.Property(p => p.Number).HasMaxLength(30).IsRequired();
        builder.Property(p => p.Cep).HasMaxLength(10).IsRequired();
        builder.Property(p => p.Latitude).HasPrecision(10, 7).IsRequired();
        builder.Property(p => p.Longitude).HasPrecision(11, 7).IsRequired();

        builder.Property(p => p.OperationalSchedule)
            .HasConversion(
                JsonValueConversion.CreateNullableConverter<OperationalSchedule>(),
                JsonValueConversion.CreateValueComparer<OperationalSchedule?>())
            .HasColumnType("json");

        builder.HasOne(p => p.TransportDepartment)
            .WithMany(t => t.PublicParkingLots)
            .HasForeignKey(p => p.TransportDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

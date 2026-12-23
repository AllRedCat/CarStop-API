using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class RecordParkingConfiguration : IEntityTypeConfiguration<RecordParking>
{
    public void Configure(EntityTypeBuilder<RecordParking> builder)
    {
        builder.ToTable("records_parking");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Carplate).HasMaxLength(15);

        builder.Property(r => r.Type)
            .HasConversion(
                v => v.ToWireValue(),
                v => RecordParkingTypeExtensions.ParseWireValue(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(r => r.Origin)
            .HasConversion(
                v => v.ToWireValue(),
                v => RecordParkingOriginExtensions.ParseWireValue(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(r => r.ParkingLot)
            .WithMany(p => p.Records)
            .HasForeignKey(r => r.ParkingLotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.AppUser)
            .WithMany(u => u.Records)
            .HasForeignKey(r => r.AppUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(r => r.Payment)
            .WithMany()
            .HasForeignKey(r => r.PaymentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(r => new { r.ParkingLotId, r.IsActive, r.Carplate });
        builder.HasIndex(r => new { r.EntryTime, r.ExitTime });
    }
}

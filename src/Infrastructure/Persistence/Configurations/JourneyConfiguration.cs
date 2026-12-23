using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class JourneyConfiguration : IEntityTypeConfiguration<Journey>
{
    public void Configure(EntityTypeBuilder<Journey> builder)
    {
        builder.ToTable("journeys");

        builder.HasKey(j => j.Id);

        builder.Property(j => j.Carplate).HasMaxLength(15);

        builder.Property(j => j.Status)
            .HasConversion(
                v => v.ToWireValue(),
                v => JourneyStatusExtensions.ParseWireValue(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(j => j.StartLatitude).HasPrecision(10, 7);
        builder.Property(j => j.StartLongitude).HasPrecision(11, 7);
        builder.Property(j => j.CurrentLatitude).HasPrecision(10, 7);
        builder.Property(j => j.CurrentLongitude).HasPrecision(11, 7);
        builder.Property(j => j.DestinationLatitude).HasPrecision(10, 7);
        builder.Property(j => j.DestinationLongitude).HasPrecision(11, 7);
        builder.Property(j => j.CurrentSpeed).HasPrecision(10, 2);

        builder.HasOne(j => j.AppUser)
            .WithMany(u => u.Journeys)
            .HasForeignKey(j => j.AppUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(j => j.ParkingLot)
            .WithMany(p => p.Journeys)
            .HasForeignKey(j => j.ParkingLotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(j => j.RecordParking)
            .WithMany()
            .HasForeignKey(j => j.RecordParkingId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(j => j.Payment)
            .WithMany()
            .HasForeignKey(j => j.PaymentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(j => new { j.ParkingLotId, j.Status });
        builder.HasIndex(j => new { j.AppUserId, j.Status });
    }
}

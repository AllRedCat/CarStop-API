using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("tickets");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.LicensePlate).HasMaxLength(15);
        builder.Property(t => t.VehicleType).HasMaxLength(60);
        builder.Property(t => t.Value).HasPrecision(10, 2);
        builder.Property(t => t.DurationLabel).HasMaxLength(120);
        builder.Property(t => t.Source).HasMaxLength(60).IsRequired();
        builder.Property(t => t.Url).HasMaxLength(1024).IsRequired();
        builder.Property(t => t.OriginalCode).HasMaxLength(255).IsRequired();
        builder.Property(t => t.RawPayloadJson).HasColumnType("json");

        builder.HasOne(t => t.ParkingLot)
            .WithMany(p => p.Tickets)
            .HasForeignKey(t => t.ParkingLotId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(t => t.ParkingLotId);
        builder.HasIndex(t => t.LicensePlate);
    }
}

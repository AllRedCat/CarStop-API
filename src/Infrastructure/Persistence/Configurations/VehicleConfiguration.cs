using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("vehicles");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.VehiclePlate).HasMaxLength(15).IsRequired();
        builder.Property(v => v.Branding).HasMaxLength(100).IsRequired();
        builder.Property(v => v.Model).HasMaxLength(120).IsRequired();
        builder.Property(v => v.Color).HasMaxLength(60).IsRequired();
        builder.Property(v => v.Image).HasMaxLength(512);

        builder.HasOne(v => v.AppUser)
            .WithMany(u => u.Vehicles)
            .HasForeignKey(v => v.AppUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => new { v.AppUserId, v.VehiclePlate }).IsUnique();
    }
}

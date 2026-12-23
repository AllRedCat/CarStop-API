using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.AsaasId).HasMaxLength(120);

        builder.Property(p => p.BillingType)
            .HasConversion(
                v => v.ToWireValue(),
                v => PaymentBillingTypeExtensions.ParseWireValue(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(p => p.Status)
            .HasConversion(
                v => v.ToWireValue(),
                v => PaymentStatusExtensions.ParseWireValue(v))
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(p => p.Value).HasPrecision(10, 2).IsRequired();
        builder.Property(p => p.TotalValue).HasPrecision(10, 2).IsRequired();
        builder.Property(p => p.AsaasFee).HasPrecision(10, 2);
        builder.Property(p => p.PlatformFee).HasPrecision(10, 2);

        builder.Property(p => p.Plate).HasMaxLength(15);
        builder.Property(p => p.Model).HasMaxLength(120);
        builder.Property(p => p.Color).HasMaxLength(60);
        builder.Property(p => p.Notes).HasMaxLength(500);

        builder.HasOne(p => p.AppUser)
            .WithMany(u => u.Payments)
            .HasForeignKey(p => p.AppUserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(p => p.ParkingLot)
            .WithMany(l => l.Payments)
            .HasForeignKey(p => p.ParkingLotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.UserVoucher)
            .WithMany()
            .HasForeignKey(p => p.UserVoucherId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(p => p.CreditCard)
            .WithMany()
            .HasForeignKey(p => p.CreditCardId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(p => p.AsaasId);
        builder.HasIndex(p => new { p.ParkingLotId, p.Status, p.CreatedAt });
    }
}

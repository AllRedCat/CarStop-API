using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class UserVoucherConfiguration : IEntityTypeConfiguration<UserVoucher>
{
    public void Configure(EntityTypeBuilder<UserVoucher> builder)
    {
        builder.ToTable("user_vouchers");

        builder.HasKey(uv => uv.Id);

        builder.Ignore(uv => uv.RemainingMinutes);

        builder.Property(uv => uv.Status).HasMaxLength(30).IsRequired();

        builder.HasOne(uv => uv.User)
            .WithMany(u => u.UserVouchers)
            .HasForeignKey(uv => uv.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(uv => uv.Campaign)
            .WithMany(c => c.UserVouchers)
            .HasForeignKey(uv => uv.CampaignId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(uv => uv.Voucher)
            .WithMany(v => v.UserVouchers)
            .HasForeignKey(uv => uv.VoucherId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(uv => new { uv.UserId, uv.VoucherId });
    }
}

using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
{
    public void Configure(EntityTypeBuilder<Voucher> builder)
    {
        builder.ToTable("vouchers");

        builder.HasKey(v => v.Id);

        builder.Ignore(v => v.Code);

        builder.Property(v => v.Name).HasMaxLength(120).IsRequired();
        builder.Property(v => v.Description).HasMaxLength(1000);

        builder.HasOne(v => v.Campaign)
            .WithMany(c => c.Vouchers)
            .HasForeignKey(v => v.CampaignId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => new { v.CampaignId, v.Name }).IsUnique();
    }
}

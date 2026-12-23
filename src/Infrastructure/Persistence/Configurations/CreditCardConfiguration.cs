using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class CreditCardConfiguration : IEntityTypeConfiguration<CreditCard>
{
    public void Configure(EntityTypeBuilder<CreditCard> builder)
    {
        builder.ToTable("credit_cards");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.CreditCardBrand).HasMaxLength(60).IsRequired();
        builder.Property(c => c.CardNickname).HasMaxLength(100).IsRequired();
        builder.Property(c => c.AsaasCreditCardToken).HasMaxLength(255).IsRequired();

        builder.HasOne(c => c.AppUser)
            .WithMany(u => u.CreditCards)
            .HasForeignKey(c => c.AppUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

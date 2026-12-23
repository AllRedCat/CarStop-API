using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class ImageConfiguration : IEntityTypeConfiguration<Image>
{
    public void Configure(EntityTypeBuilder<Image> builder)
    {
        builder.ToTable("images");

        builder.HasKey(i => i.Uuid);
        builder.Ignore(i => i.Id);

        builder.Property(i => i.Uuid).HasMaxLength(36).IsRequired();
        builder.Property(i => i.Hash).HasMaxLength(128).IsRequired();
        builder.Property(i => i.Mimetype).HasMaxLength(100).IsRequired();
        builder.Property(i => i.StoragePath).HasMaxLength(512);

        builder.HasIndex(i => i.Uuid).IsUnique();
        builder.HasIndex(i => i.Hash);
    }
}

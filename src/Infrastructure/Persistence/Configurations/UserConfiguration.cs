using CarStop.Domain.Entities;
using CarStop.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Role)
            .HasConversion(
                v => v.ToWireValue(),
                v => UserRoleExtensions.ParseWireValue(v))
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(u => u.Name).HasMaxLength(200).IsRequired();
        builder.Property(u => u.Cpf).HasMaxLength(14).IsRequired();
        builder.Property(u => u.Telephone).HasMaxLength(30).IsRequired();
        builder.Property(u => u.Cep).HasMaxLength(10).IsRequired();
        builder.Property(u => u.Address).HasMaxLength(255).IsRequired();
        builder.Property(u => u.Number).HasMaxLength(30).IsRequired();
        builder.Property(u => u.Neighborhood).HasMaxLength(120).IsRequired();
        builder.Property(u => u.State).HasMaxLength(2).IsRequired();
        builder.Property(u => u.City).HasMaxLength(120).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(255).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(u => u.PixKey).HasMaxLength(255);
        builder.Property(u => u.CreatedAt).IsRequired();

        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.Cpf).IsUnique();
    }
}

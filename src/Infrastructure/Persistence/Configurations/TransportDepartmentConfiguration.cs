using CarStop.Domain.Entities;
using CarStop.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class TransportDepartmentConfiguration : IEntityTypeConfiguration<TransportDepartment>
{
    public void Configure(EntityTypeBuilder<TransportDepartment> builder)
    {
        builder.ToTable("transport_departments");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Cnpj).HasMaxLength(18).IsRequired();
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.PixKey).HasMaxLength(255);
        builder.Property(t => t.ContactName).HasMaxLength(200);
        builder.Property(t => t.Telephone).HasMaxLength(30).IsRequired();
        builder.Property(t => t.Email).HasMaxLength(255).IsRequired();
        builder.Property(t => t.City).HasMaxLength(120).IsRequired();
        builder.Property(t => t.State).HasMaxLength(2).IsRequired();
        builder.Property(t => t.Price).HasPrecision(10, 2).IsRequired();

        builder.Property(t => t.BankAccount)
            .HasConversion(
                JsonValueConversion.CreateNullableConverter<BankAccountInfo>(),
                JsonValueConversion.CreateValueComparer<BankAccountInfo?>())
            .HasColumnType("json");

        builder.Property(t => t.OperationalSchedule)
            .HasConversion(
                JsonValueConversion.CreateNullableConverter<OperationalSchedule>(),
                JsonValueConversion.CreateValueComparer<OperationalSchedule?>())
            .HasColumnType("json");

        builder.HasIndex(t => t.Cnpj).IsUnique();
    }
}

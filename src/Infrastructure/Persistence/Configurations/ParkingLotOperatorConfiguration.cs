using CarStop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarStop.Infrastructure.Persistence.Configurations;

public sealed class ParkingLotOperatorConfiguration : IEntityTypeConfiguration<ParkingLotOperator>
{
    public void Configure(EntityTypeBuilder<ParkingLotOperator> builder)
    {
        builder.ToTable("parking_lot_operators");

        builder.HasKey(x => new { x.ParkingLotId, x.UserId });

        builder.HasOne(x => x.ParkingLot)
            .WithMany(p => p.Operators)
            .HasForeignKey(x => x.ParkingLotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany(u => u.OperatedParkingLots)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

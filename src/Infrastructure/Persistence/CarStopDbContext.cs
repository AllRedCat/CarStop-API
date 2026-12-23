using Microsoft.EntityFrameworkCore;
using CarStop.Domain.Entities;

namespace CarStop.Infrastructure.Persistence;

public class CarStopDbContext : DbContext
{
    public static readonly MySqlServerVersion ServerVersion = new(new Version(8, 0, 36));

    public CarStopDbContext(DbContextOptions<CarStopDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<ParkingLotOperator> ParkingLotOperators => Set<ParkingLotOperator>();
    public DbSet<ParkingLot> ParkingLots => Set<ParkingLot>();
    public DbSet<WaitListEntry> WaitListEntries => Set<WaitListEntry>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<CreditCard> CreditCards => Set<CreditCard>();
    public DbSet<TransportDepartment> TransportDepartments => Set<TransportDepartment>();
    public DbSet<PublicParkingLot> PublicParkingLots => Set<PublicParkingLot>();
    public DbSet<Sensor> Sensors => Set<Sensor>();
    public DbSet<RecordParking> RecordsParking => Set<RecordParking>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<UserVoucher> UserVouchers => Set<UserVoucher>();
    public DbSet<Journey> Journeys => Set<Journey>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Image> Images => Set<Image>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CarStopDbContext).Assembly);
    }
}

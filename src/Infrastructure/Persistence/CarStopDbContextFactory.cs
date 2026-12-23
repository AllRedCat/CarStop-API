using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarStop.Infrastructure.Persistence;

public sealed class CarStopDbContextFactory : IDesignTimeDbContextFactory<CarStopDbContext>
{
    public CarStopDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("CARSTOP_DESIGNTIME_MYSQL")
            ?? "Server=localhost;Port=3306;Database=carstop_db;User=carstop;Password=carstop_pwd;";

        var optionsBuilder = new DbContextOptionsBuilder<CarStopDbContext>();
        optionsBuilder.UseMySql(connectionString, CarStopDbContext.ServerVersion);

        return new CarStopDbContext(optionsBuilder.Options);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SAMS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory enabling `dotnet ef migrations` without requiring a live MySQL instance.
/// </summary>
public sealed class SAMSDbContextFactory : IDesignTimeDbContextFactory<SAMSDbContext>
{
    public SAMSDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("SAMS_CONNECTION_STRING")
            ?? "Server=localhost;Port=3306;Database=sams_db;User=sams_user;Password=placeholder;";

        var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
        var optionsBuilder = new DbContextOptionsBuilder<SAMSDbContext>();
        optionsBuilder.UseMySql(connectionString, serverVersion);

        return new SAMSDbContext(optionsBuilder.Options);
    }
}


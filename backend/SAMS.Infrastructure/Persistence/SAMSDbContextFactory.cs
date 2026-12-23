using System.Text.Json;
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
        var connectionString = ResolveConnectionString()
            ?? "Server=127.0.0.1;Port=3306;Database=sams;";

        var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));
        var optionsBuilder = new DbContextOptionsBuilder<SAMSDbContext>();
        optionsBuilder.UseMySql(connectionString, serverVersion);

        return new SAMSDbContext(optionsBuilder.Options);
    }

    private static string? ResolveConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("SAMS_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            return fromEnv;
        }

        var currentDir = Directory.GetCurrentDirectory();
        var candidateDirs = new[]
        {
            currentDir,
            Path.Combine(currentDir, "SAMS.API"),
            Path.GetFullPath(Path.Combine(currentDir, "..", "SAMS.API")),
            AppContext.BaseDirectory
        };

        foreach (var dir in candidateDirs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var fileName in new[] { "appsettings.Development.json", "appsettings.json" })
            {
                var path = Path.Combine(dir, fileName);
                var value = TryReadDefaultConnection(path);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        return null;
    }

    private static string? TryReadDefaultConnection(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            using var doc = JsonDocument.Parse(stream);
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var connStrings) &&
                connStrings.TryGetProperty("DefaultConnection", out var defaultConn) &&
                defaultConn.ValueKind == JsonValueKind.String)
            {
                return defaultConn.GetString();
            }
        }
        catch (JsonException)
        {
            // Ignore malformed optional config files during design-time discovery.
        }

        return null;
    }
}


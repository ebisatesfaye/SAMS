using SAMS.API.Extensions;
using SAMS.Application.Interfaces;
using SAMS.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    var seedEmail = app.Configuration["SeedAdmin:Email"];
    var seedPassword = app.Configuration["SeedAdmin:Password"];

    if (!string.IsNullOrWhiteSpace(seedEmail) && !string.IsNullOrWhiteSpace(seedPassword))
    {
        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevAdminSeeder");
        var dbContext = scope.ServiceProvider.GetRequiredService<SAMSDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        try
        {
            if (await dbContext.Database.CanConnectAsync())
            {
                var seeded = await DbSeeder.SeedDevelopmentAdminIfConfiguredAsync(
                    dbContext,
                    passwordHasher,
                    seedEmail,
                    seedPassword,
                    app.Configuration["SeedAdmin:FirstName"],
                    app.Configuration["SeedAdmin:LastName"]);

                if (seeded)
                {
                    logger.LogInformation("Development System Administrator created for {Email}.", seedEmail.Trim().ToLowerInvariant());
                }
            }
            else
            {
                logger.LogWarning("Skipped development admin seeding because MySQL database is not reachable.");
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Skipped development admin seeding due to database error.");
        }
    }
}

app.UseApiPipeline();

app.Run();

public partial class Program { }

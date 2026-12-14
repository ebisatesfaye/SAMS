using SAMS.API.Extensions;
using SAMS.Application.Interfaces;
using SAMS.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiServices(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment() && app.Configuration.GetValue("SeedData:Enabled", true))
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevelopmentSeeder");
    var dbContext = scope.ServiceProvider.GetRequiredService<SAMSDbContext>();

    try
    {
        if (await dbContext.Database.CanConnectAsync())
        {
            await DbSeeder.SeedReferenceDataAsync(dbContext, app.Lifetime.ApplicationStopping);
            logger.LogInformation("Development reference data seeded.");

            var seedEmail = app.Configuration["SeedAdmin:Email"];
            var seedPassword = app.Configuration["SeedAdmin:Password"];
            if (!string.IsNullOrWhiteSpace(seedEmail) && !string.IsNullOrWhiteSpace(seedPassword))
            {
                var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
                var seeded = await DbSeeder.SeedDevelopmentAdminIfConfiguredAsync(
                    dbContext,
                    passwordHasher,
                    seedEmail,
                    seedPassword,
                    app.Configuration["SeedAdmin:FirstName"],
                    app.Configuration["SeedAdmin:LastName"]);

                if (seeded)
                {
                    logger.LogInformation("Development System Administrator created.");
                }
            }
        }
        else
        {
            logger.LogWarning("Skipped development seeding because MySQL database is not reachable.");
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Development database seeding failed.");
    }
}

app.UseApiPipeline();

app.Run();

public partial class Program { }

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

            var passwordHasherForUsers = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var deptHeadSeeded = await DbSeeder.SeedDevelopmentUserIfConfiguredAsync(
                dbContext,
                passwordHasherForUsers,
                SAMS.Core.Enums.SystemRole.DepartmentHead,
                app.Configuration["SeedUsers:DepartmentHead:Email"],
                app.Configuration["SeedUsers:DepartmentHead:Password"],
                "Department",
                "Head",
                app.Configuration["SeedUsers:DepartmentHead:FirstName"],
                app.Configuration["SeedUsers:DepartmentHead:LastName"],
                app.Configuration["SeedUsers:DepartmentHead:DepartmentCode"],
                cancellationToken: app.Lifetime.ApplicationStopping);

            if (deptHeadSeeded)
            {
                logger.LogInformation("Development Department Head created.");
            }

            var instructorSeeded = await DbSeeder.SeedDevelopmentUserIfConfiguredAsync(
                dbContext,
                passwordHasherForUsers,
                SAMS.Core.Enums.SystemRole.Instructor,
                app.Configuration["SeedUsers:Instructor:Email"],
                app.Configuration["SeedUsers:Instructor:Password"],
                "Development",
                "Instructor",
                app.Configuration["SeedUsers:Instructor:FirstName"],
                app.Configuration["SeedUsers:Instructor:LastName"],
                app.Configuration["SeedUsers:Instructor:DepartmentCode"],
                app.Configuration["SeedUsers:Instructor:EmployeeNumber"],
                cancellationToken: app.Lifetime.ApplicationStopping);

            if (instructorSeeded)
            {
                logger.LogInformation("Development Instructor created.");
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

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SAMS.Application.Interfaces;
using SAMS.Application.Services;
using SAMS.Core.Interfaces;
using SAMS.Infrastructure.Authentication;
using SAMS.Infrastructure.ExternalServices;
using SAMS.Infrastructure.Persistence;
using SAMS.Infrastructure.Persistence.Repositories;

namespace SAMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(
            configuration.GetSection(JwtSettings.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? Environment.GetEnvironmentVariable("SAMS_CONNECTION_STRING")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection (or SAMS_CONNECTION_STRING) must be configured.");

        var mySqlVersionText = configuration["Database:MySqlVersion"] ?? "8.0.36";
        var serverVersion = new MySqlServerVersion(Version.Parse(mySqlVersionText));

        services.AddDbContext<SAMSDbContext>(options =>
            options.UseMySql(connectionString, serverVersion, mySqlOptions =>
            {
                mySqlOptions.MigrationsAssembly(typeof(SAMSDbContext).Assembly.FullName);
                mySqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
            }));

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordHasher, AspNetCorePasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ICollegeRepository, CollegeRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
        services.AddScoped<IDepartmentHeadRepository, DepartmentHeadRepository>();
        services.AddScoped<IInstructorRepository, InstructorRepository>();
        services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();

        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICollegeService, CollegeService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IDepartmentHeadService, DepartmentHeadService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IAcademicYearService, AcademicYearService>();
        services.AddScoped<IDepartmentHeadModuleService, DepartmentHeadModuleService>();
        services.AddScoped<IInstructorModuleService, InstructorModuleService>();

        return services;
    }
}

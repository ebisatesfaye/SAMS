using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SAMS.API.Configuration;
using SAMS.API.Services;
using SAMS.Core.DTOs;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;
using SAMS.Infrastructure;
using SAMS.Infrastructure.Authentication;

namespace SAMS.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddInfrastructureServices(configuration);

        services.AddControllers()
            .ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .Where(m => !string.IsNullOrWhiteSpace(m))
                        .ToArray();

                    var response = ApiResponse<object>.Fail("Validation failed.", errors);
                    return new BadRequestObjectResult(response);
                };
            });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(SwaggerConfig.ConfigureSwagger);

        var corsOptions = configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
        services.AddCors(options =>
        {
            options.AddPolicy("FrontendCors", policy =>
            {
                policy.WithOrigins(corsOptions.AllowedOrigins)
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });

        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        var signingKey = Encoding.UTF8.GetBytes(
            string.IsNullOrWhiteSpace(jwtSettings.SecretKey)
                ? "uNDJsoE4ckqDJepko2G85xLrFquhQ45cn/Y6Q9CvgP/4skjPz8jjEq+O9MezBKZ2"
                : jwtSettings.SecretKey);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(signingKey),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";
                        var payload = ApiResponse<object>.Fail(
                            "Authentication is required.",
                            new[] { "Missing or invalid bearer token." });
                        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                        }));
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/json";
                        var payload = ApiResponse<object>.Fail(
                            "Access denied.",
                            new[] { "You do not have permission to perform this action." });
                        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
                        {
                            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                        }));
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminOnly", policy =>
                policy.RequireRole(SystemRole.SystemAdministrator));
            options.AddPolicy("DepartmentHeadOnly", policy =>
                policy.RequireRole(SystemRole.DepartmentHead));
            options.AddPolicy("InstructorOnly", policy =>
                policy.RequireRole(SystemRole.Instructor));
            options.AddPolicy("DepartmentLeadership", policy =>
                policy.RequireRole(SystemRole.SystemAdministrator, SystemRole.DepartmentHead));
            options.AddPolicy("AcademicStaff", policy =>
                policy.RequireRole(SystemRole.SystemAdministrator, SystemRole.DepartmentHead, SystemRole.Instructor));
        });

        return services;
    }
}


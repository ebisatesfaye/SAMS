using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SAMS.API.Configuration;

public static class SwaggerConfig
{
    public static void ConfigureSwagger(SwaggerGenOptions options)
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "SAMS Web API — Haramaya University",
            Version = "v1",
            Description = "Public REST API for the Student Attendance Management System (SAMS)."
        });

        var jwtSecurityScheme = new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Description = "Enter JWT Bearer token as: Bearer {your_token}",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };

        options.AddSecurityDefinition("Bearer", jwtSecurityScheme);
        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            { new OpenApiSecuritySchemeReference("Bearer", document), new List<string>() }
        });
    }
}


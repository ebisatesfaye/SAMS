using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SAMS.API.Configuration;
using SAMS.Application.DTOs;
using SAMS.Application.Interfaces;
using SAMS.Core.DTOs;
using SAMS.Infrastructure.Authentication;

namespace SAMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminDashboardService _dashboardService;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly JwtSettings _jwtSettings;

    public AdminController(
        IAdminDashboardService dashboardService,
        IWebHostEnvironment environment,
        IConfiguration configuration,
        IOptions<JwtSettings> jwtOptions)
    {
        _dashboardService = dashboardService;
        _environment = environment;
        _configuration = configuration;
        _jwtSettings = jwtOptions.Value;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<AdminDashboardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<AdminDashboardDto>>> GetDashboard(
        CancellationToken cancellationToken)
    {
        var dashboard = await _dashboardService.GetDashboardAsync(cancellationToken);
        return Ok(ApiResponse<AdminDashboardDto>.Ok(dashboard, "Admin dashboard data retrieved successfully."));
    }

    [HttpGet("settings")]
    [ProducesResponseType(typeof(ApiResponse<SystemSettingsDto>), StatusCodes.Status200OK)]
    public ActionResult<ApiResponse<SystemSettingsDto>> GetSystemSettings()
    {
        var corsOptions = _configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();

        var dto = new SystemSettingsDto
        {
            Environment = _environment.EnvironmentName,
            JwtIssuer = _jwtSettings.Issuer,
            JwtAudience = _jwtSettings.Audience,
            JwtExpirationMinutes = _jwtSettings.ExpirationMinutes,
            MySqlVersion = _configuration["Database:MySqlVersion"] ?? "8.0.36",
            AllowedCorsOrigins = corsOptions.AllowedOrigins
        };

        return Ok(ApiResponse<SystemSettingsDto>.Ok(dto, "System configuration metadata retrieved."));
    }
}


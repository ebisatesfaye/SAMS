using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using SAMS.Core.DTOs;
using Xunit;

namespace SAMS.Tests;

public sealed class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SeedData:Enabled", "false");
            builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Server=localhost;Port=3306;Database=sams_test;User=test_user;Password=test_placeholder;");
            builder.UseSetting(
                "JwtSettings:SecretKey",
                "TEST_ONLY_INTEGRATION_SIGNING_KEY_AT_LEAST_32_CHARS");
            builder.UseSetting("SeedAdmin:Email", string.Empty);
            builder.UseSetting("SeedAdmin:Password", string.Empty);
        });
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsStandardApiEnvelope()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<HealthStatusDto>>();
        Assert.NotNull(payload);
        Assert.True(payload!.Success);
        Assert.NotNull(payload.Data);
        Assert.Equal("SAMS.API", payload.Data!.ApiService);
    }

    [Fact]
    public async Task ProtectedMeEndpoint_WithoutToken_Returns401Envelope()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
        Assert.NotNull(payload);
        Assert.False(payload!.Success);
    }

    [Fact]
    public async Task SwaggerJson_IsAvailableInDevelopment()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("SAMS Web API", content);
    }
}


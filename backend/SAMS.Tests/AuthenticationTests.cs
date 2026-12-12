using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Services;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Interfaces;
using SAMS.Infrastructure.Authentication;
using SAMS.Infrastructure.Persistence;
using SAMS.Infrastructure.Persistence.Repositories;
using Xunit;

namespace SAMS.Tests;

public sealed class AuthenticationTests
{
    private sealed class FixedDateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc);
    }

    private static SAMSDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<SAMSDbContext>()
            .UseInMemoryDatabase($"SAMS_AuthTests_{Guid.NewGuid()}")
            .Options;

        var dbContext = new SAMSDbContext(options);
        dbContext.Database.EnsureCreated();
        return dbContext;
    }

    [Fact]
    public void PasswordHasher_HashesAndVerifiesCorrectly()
    {
        var hasher = new AspNetCorePasswordHasher();
        var hash = hasher.HashPassword("HaramayaSAMS#2026");

        Assert.NotEqual("HaramayaSAMS#2026", hash);
        Assert.True(hasher.VerifyPassword("HaramayaSAMS#2026", hash));
        Assert.False(hasher.VerifyPassword("WrongPassword", hash));
    }

    [Fact]
    public void LoginRequestValidator_FlagsInvalidInputs()
    {
        var errors = LoginRequestValidator.Validate(new LoginRequestDto
        {
            Email = "not-an-email",
            Password = ""
        });

        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public async Task AuthService_ReturnsJwtForValidActiveUser()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var hasher = new AspNetCorePasswordHasher();

        var user = new User
        {
            FirstName = "Abebe",
            LastName = "Kebede",
            Email = "abebe@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("ValidPass123!"),
            IsActive = true
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        dbContext.UserRoles.Add(new UserRole
        {
            UserId = user.UserId,
            RoleId = 1
        });
        await dbContext.SaveChangesAsync();

        var jwtOptions = Options.Create(new JwtSettings
        {
            SecretKey = "TEST_ONLY_SIGNING_KEY_AT_LEAST_32_CHARS_LONG",
            Issuer = "SAMS.API",
            Audience = "SAMS.Frontend",
            ExpirationMinutes = 60
        });

        var dateTimeProvider = new FixedDateTimeProvider();
        var authService = new AuthService(
            new UserRepository(dbContext),
            hasher,
            new JwtTokenService(jwtOptions, dateTimeProvider),
            dateTimeProvider);

        var response = await authService.LoginAsync(new LoginRequestDto
        {
            Email = "abebe@haramaya.edu.et",
            Password = "ValidPass123!"
        });

        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
        Assert.Equal("abebe@haramaya.edu.et", response.User.Email);
        Assert.Contains("System Administrator", response.User.Roles);
    }

    [Fact]
    public async Task AuthService_ReturnsGenericErrorForInvalidCredentialsAndInactiveAccount()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var hasher = new AspNetCorePasswordHasher();

        dbContext.Users.Add(new User
        {
            FirstName = "Inactive",
            LastName = "User",
            Email = "inactive@haramaya.edu.et",
            PasswordHash = hasher.HashPassword("ValidPass123!"),
            IsActive = false
        });
        await dbContext.SaveChangesAsync();

        var dateTimeProvider = new FixedDateTimeProvider();
        var authService = new AuthService(
            new UserRepository(dbContext),
            hasher,
            new JwtTokenService(
                Options.Create(new JwtSettings
                {
                    SecretKey = "TEST_ONLY_SIGNING_KEY_AT_LEAST_32_CHARS_LONG",
                    Issuer = "SAMS.API",
                    Audience = "SAMS.Frontend",
                    ExpirationMinutes = 60
                }),
                dateTimeProvider),
            dateTimeProvider);

        var inactiveEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginAsync(new LoginRequestDto
            {
                Email = "inactive@haramaya.edu.et",
                Password = "ValidPass123!"
            }));

        var unknownEx = await Assert.ThrowsAsync<AppException>(() =>
            authService.LoginAsync(new LoginRequestDto
            {
                Email = "nobody@haramaya.edu.et",
                Password = "ValidPass123!"
            }));

        Assert.Equal(401, inactiveEx.StatusCode);
        Assert.Equal(401, unknownEx.StatusCode);
        Assert.Equal(unknownEx.Message, inactiveEx.Message);
    }
}

using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Mappings;
using SAMS.Application.Validators;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        IDateTimeProvider dateTimeProvider)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = LoginRequestValidator.Validate(request);
        if (validationErrors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, validationErrors);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailWithRolesAsync(normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new AppException("Invalid email or password.", 401);
        }

        var summary = user.ToSummary();
        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(summary);

        return new LoginResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = summary
        };
    }

    public async Task<UserDto> GetCurrentProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: false, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AppException("Authenticated user account is unavailable.", 401);
        }

        return user.ToDto();
    }

    public async Task<UserDto> UpdateCurrentProfileAsync(
        int userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validationErrors = UserRequestValidator.ValidateUpdateSelfProfile(request);
        if (validationErrors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, validationErrors);
        }

        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: true, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AppException("Authenticated user account is unavailable.", 401);
        }

        user.FirstName = request.FirstName.Trim();
        user.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        user.UpdatedAt = _dateTimeProvider.UtcNow;

        await _userRepository.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }

    public async Task ChangePasswordAsync(
        int userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validationErrors = UserRequestValidator.ValidateChangePassword(request);
        if (validationErrors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, validationErrors);
        }

        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: true, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AppException("Authenticated user account is unavailable.", 401);
        }

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            throw new AppException("Current password is incorrect.", 400);
        }

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.UpdatedAt = _dateTimeProvider.UtcNow;

        await _userRepository.SaveChangesAsync(cancellationToken);
    }
}

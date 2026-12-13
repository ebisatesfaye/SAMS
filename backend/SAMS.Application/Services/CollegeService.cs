using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class CollegeService : ICollegeService
{
    private readonly ICollegeRepository _collegeRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CollegeService(ICollegeRepository collegeRepository, IDateTimeProvider dateTimeProvider)
    {
        _collegeRepository = collegeRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyCollection<CollegeDto>> GetCollegesAsync(
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        return await _collegeRepository.GetAllAsync(search, isActive, cancellationToken);
    }

    public async Task<CollegeDto> GetCollegeByIdAsync(int collegeId, CancellationToken cancellationToken = default)
    {
        var college = await _collegeRepository.GetDtoByIdAsync(collegeId, cancellationToken);
        if (college is null)
        {
            throw new AppException("College not found.", 404);
        }

        return college;
    }

    public async Task<CollegeDto> CreateCollegeAsync(
        CreateCollegeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var errors = AdminRequestValidator.ValidateCollege(request?.CollegeCode, request?.CollegeName);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var normalizedCode = request!.CollegeCode.Trim().ToUpperInvariant();
        if (await _collegeRepository.ExistsByCodeAsync(normalizedCode, cancellationToken: cancellationToken))
        {
            throw new AppException("A college with this code already exists.", 409);
        }

        var college = new College
        {
            CollegeCode = normalizedCode,
            CollegeName = request.CollegeName.Trim(),
            IsActive = true,
            CreatedAt = _dateTimeProvider.UtcNow
        };

        await _collegeRepository.AddAsync(college, cancellationToken);
        await _collegeRepository.SaveChangesAsync(cancellationToken);

        return (await _collegeRepository.GetDtoByIdAsync(college.CollegeId, cancellationToken))!;
    }

    public async Task<CollegeDto> UpdateCollegeAsync(
        int collegeId,
        UpdateCollegeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var errors = AdminRequestValidator.ValidateCollege(request?.CollegeCode, request?.CollegeName);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var college = await _collegeRepository.GetByIdAsync(collegeId, asTracking: true, cancellationToken);
        if (college is null)
        {
            throw new AppException("College not found.", 404);
        }

        var normalizedCode = request!.CollegeCode.Trim().ToUpperInvariant();
        if (await _collegeRepository.ExistsByCodeAsync(normalizedCode, excludeCollegeId: collegeId, cancellationToken))
        {
            throw new AppException("A college with this code already exists.", 409);
        }

        college.CollegeCode = normalizedCode;
        college.CollegeName = request.CollegeName.Trim();

        await _collegeRepository.SaveChangesAsync(cancellationToken);

        return (await _collegeRepository.GetDtoByIdAsync(collegeId, cancellationToken))!;
    }

    public async Task<CollegeDto> SetCollegeActiveAsync(
        int collegeId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var college = await _collegeRepository.GetByIdAsync(collegeId, asTracking: true, cancellationToken);
        if (college is null)
        {
            throw new AppException("College not found.", 404);
        }

        if (college.IsActive != isActive)
        {
            college.IsActive = isActive;
            await _collegeRepository.SaveChangesAsync(cancellationToken);
        }

        return (await _collegeRepository.GetDtoByIdAsync(collegeId, cancellationToken))!;
    }
}


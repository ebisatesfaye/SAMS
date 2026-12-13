using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class AcademicYearService : IAcademicYearService
{
    private readonly IDepartmentHeadRepository _repository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AcademicYearService(IDepartmentHeadRepository repository, IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyCollection<AcademicYearDto>> GetAcademicYearsAsync(
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        return await _repository.GetAcademicYearsAsync(activeOnly, cancellationToken);
    }

    public async Task<AcademicYearDto> CreateAcademicYearAsync(
        CreateAcademicYearRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var errors = DepartmentHeadRequestValidator.ValidateAcademicYear(request);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var normalizedName = request.YearName.Trim();
        if (await _repository.AcademicYearExistsByNameAsync(normalizedName, cancellationToken))
        {
            throw new AppException("An academic year with this name already exists.", 409);
        }

        if (request.IsCurrent)
        {
            await _repository.ClearCurrentAcademicYearsAsync(cancellationToken);
        }

        var entity = new AcademicYear
        {
            YearName = normalizedName,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsCurrent = request.IsCurrent,
            IsActive = true,
            CreatedAt = _dateTimeProvider.UtcNow
        };

        await _repository.AddAcademicYearAsync(entity, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return new AcademicYearDto
        {
            AcademicYearId = entity.AcademicYearId,
            YearName = entity.YearName,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            IsCurrent = entity.IsCurrent,
            IsActive = entity.IsActive
        };
    }
}


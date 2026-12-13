using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departmentRepository;
    private readonly ICollegeRepository _collegeRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DepartmentService(
        IDepartmentRepository departmentRepository,
        ICollegeRepository collegeRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _departmentRepository = departmentRepository;
        _collegeRepository = collegeRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyCollection<DepartmentDto>> GetDepartmentsAsync(
        int? collegeId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        return await _departmentRepository.GetAllAsync(collegeId, search, isActive, cancellationToken);
    }

    public async Task<DepartmentDto> GetDepartmentByIdAsync(
        int departmentId,
        CancellationToken cancellationToken = default)
    {
        var department = await _departmentRepository.GetDtoByIdAsync(departmentId, cancellationToken);
        if (department is null)
        {
            throw new AppException("Department not found.", 404);
        }

        return department;
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(
        CreateDepartmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var errors = AdminRequestValidator.ValidateDepartment(
            request?.CollegeId ?? 0,
            request?.DepartmentCode,
            request?.DepartmentName);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var college = await _collegeRepository.GetByIdAsync(request!.CollegeId, asTracking: false, cancellationToken);
        if (college is null)
        {
            throw new AppException("The selected college does not exist.", 404);
        }

        if (!college.IsActive)
        {
            throw new AppException("Cannot add a department to an inactive college.", 400);
        }

        var normalizedCode = request.DepartmentCode.Trim().ToUpperInvariant();
        if (await _departmentRepository.ExistsByCodeInCollegeAsync(
                request.CollegeId,
                normalizedCode,
                cancellationToken: cancellationToken))
        {
            throw new AppException("A department with this code already exists in the selected college.", 409);
        }

        var department = new Department
        {
            CollegeId = request.CollegeId,
            DepartmentCode = normalizedCode,
            DepartmentName = request.DepartmentName.Trim(),
            IsActive = true,
            CreatedAt = _dateTimeProvider.UtcNow
        };

        await _departmentRepository.AddAsync(department, cancellationToken);
        await _departmentRepository.SaveChangesAsync(cancellationToken);

        return (await _departmentRepository.GetDtoByIdAsync(department.DepartmentId, cancellationToken))!;
    }

    public async Task<DepartmentDto> UpdateDepartmentAsync(
        int departmentId,
        UpdateDepartmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var errors = AdminRequestValidator.ValidateDepartment(
            request?.CollegeId ?? 0,
            request?.DepartmentCode,
            request?.DepartmentName);
        if (errors.Count > 0)
        {
            throw new AppException("Validation failed.", 400, errors);
        }

        var department = await _departmentRepository.GetByIdAsync(departmentId, asTracking: true, cancellationToken);
        if (department is null)
        {
            throw new AppException("Department not found.", 404);
        }

        var college = await _collegeRepository.GetByIdAsync(request!.CollegeId, asTracking: false, cancellationToken);
        if (college is null)
        {
            throw new AppException("The selected college does not exist.", 404);
        }

        var normalizedCode = request.DepartmentCode.Trim().ToUpperInvariant();
        if (await _departmentRepository.ExistsByCodeInCollegeAsync(
                request.CollegeId,
                normalizedCode,
                excludeDepartmentId: departmentId,
                cancellationToken))
        {
            throw new AppException("A department with this code already exists in the selected college.", 409);
        }

        department.CollegeId = request.CollegeId;
        department.DepartmentCode = normalizedCode;
        department.DepartmentName = request.DepartmentName.Trim();

        await _departmentRepository.SaveChangesAsync(cancellationToken);

        return (await _departmentRepository.GetDtoByIdAsync(departmentId, cancellationToken))!;
    }

    public async Task<DepartmentDto> SetDepartmentActiveAsync(
        int departmentId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var department = await _departmentRepository.GetByIdAsync(departmentId, asTracking: true, cancellationToken);
        if (department is null)
        {
            throw new AppException("Department not found.", 404);
        }

        if (department.IsActive != isActive)
        {
            department.IsActive = isActive;
            await _departmentRepository.SaveChangesAsync(cancellationToken);
        }

        return (await _departmentRepository.GetDtoByIdAsync(departmentId, cancellationToken))!;
    }
}


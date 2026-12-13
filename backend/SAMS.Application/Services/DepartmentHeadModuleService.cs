using System.Security.Cryptography;
using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Interfaces;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Enums;
using SAMS.Core.Interfaces;

namespace SAMS.Application.Services;

public sealed partial class DepartmentHeadModuleService : IDepartmentHeadModuleService
{
    private readonly IDepartmentHeadRepository _repository;
    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DepartmentHeadModuleService(
        IDepartmentHeadRepository repository,
        IUserRepository userRepository,
        IRoleRepository roleRepository,
        IDepartmentRepository departmentRepository,
        IPasswordHasher passwordHasher,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _userRepository = userRepository;
        _roleRepository = roleRepository;
        _departmentRepository = departmentRepository;
        _passwordHasher = passwordHasher;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<int> ResolveAssignedDepartmentIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(userId, asTracking: false, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AppException("Authenticated user account is unavailable.", 401);
        }

        var isDeptHead = user.UserRoles.Any(ur =>
            string.Equals(ur.Role.RoleName, SystemRole.DepartmentHead, StringComparison.OrdinalIgnoreCase));

        if (!isDeptHead || !user.DepartmentId.HasValue)
        {
            throw new AppException("You must be assigned to an active department to perform this operation.", 403);
        }

        var department = await _departmentRepository.GetByIdAsync(user.DepartmentId.Value, asTracking: false, cancellationToken);
        if (department is null || !department.IsActive)
        {
            throw new AppException("Your assigned department is inactive or unavailable.", 403);
        }

        return department.DepartmentId;
    }

    private async Task<(int DepartmentId, string FullName)> ResolveHeadContextAsync(
        int actingUserId,
        CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdWithRolesAsync(actingUserId, asTracking: false, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new AppException("Authenticated user account is unavailable.", 401);
        }

        var isDeptHead = user.UserRoles.Any(ur =>
            string.Equals(ur.Role.RoleName, SystemRole.DepartmentHead, StringComparison.OrdinalIgnoreCase));

        if (!isDeptHead || !user.DepartmentId.HasValue)
        {
            throw new AppException("You must be assigned to an active department to perform this operation.", 403);
        }

        var department = await _departmentRepository.GetByIdAsync(user.DepartmentId.Value, asTracking: false, cancellationToken);
        if (department is null || !department.IsActive)
        {
            throw new AppException("Your assigned department is inactive or unavailable.", 403);
        }

        var fullName = string.Join(" ", new[] { user.FirstName, user.MiddleName, user.LastName }
            .Where(s => !string.IsNullOrWhiteSpace(s)));

        return (department.DepartmentId, fullName);
    }

    public async Task<DepartmentHeadDashboardDto> GetDashboardAsync(
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var (departmentId, fullName) = await ResolveHeadContextAsync(actingUserId, cancellationToken);
        return await _repository.GetDashboardAsync(departmentId, fullName, cancellationToken);
    }

    // ========================================================================
    // Batches
    // ========================================================================
    public async Task<IReadOnlyCollection<BatchDto>> GetBatchesAsync(
        int actingUserId,
        int? academicYearId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetBatchesAsync(deptId, academicYearId, search, isActive, cancellationToken);
    }

    public async Task<BatchDto> CreateBatchAsync(
        int actingUserId,
        SaveBatchRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateBatch(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var year = await _repository.GetAcademicYearByIdAsync(request.AcademicYearId, cancellationToken);
        if (year is null || !year.IsActive)
        {
            throw new AppException("The selected academic year does not exist or is inactive.", 400);
        }

        var name = request.BatchName.Trim();
        if (await _repository.BatchExistsAsync(deptId, request.AcademicYearId, name, cancellationToken: cancellationToken))
        {
            throw new AppException("A batch with this name already exists for the selected academic year.", 409);
        }

        var batch = new Batch
        {
            DepartmentId = deptId,
            AcademicYearId = request.AcademicYearId,
            BatchName = name,
            IsActive = true,
            CreatedAt = _dateTimeProvider.UtcNow
        };

        await _repository.AddBatchAsync(batch, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetBatchesAsync(deptId, null, null, null, cancellationToken))
            .First(b => b.BatchId == batch.BatchId);
    }

    public async Task<BatchDto> UpdateBatchAsync(
        int actingUserId,
        int batchId,
        SaveBatchRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateBatch(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var batch = await _repository.GetBatchByIdAsync(batchId, asTracking: true, cancellationToken);
        if (batch is null) throw new AppException("Batch not found.", 404);
        if (batch.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify batches outside your department.", 403);
        }

        var year = await _repository.GetAcademicYearByIdAsync(request.AcademicYearId, cancellationToken);
        if (year is null || !year.IsActive)
        {
            throw new AppException("The selected academic year does not exist or is inactive.", 400);
        }

        var name = request.BatchName.Trim();
        if (await _repository.BatchExistsAsync(deptId, request.AcademicYearId, name, batchId, cancellationToken))
        {
            throw new AppException("A batch with this name already exists for the selected academic year.", 409);
        }

        batch.AcademicYearId = request.AcademicYearId;
        batch.BatchName = name;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetBatchesAsync(deptId, null, null, null, cancellationToken))
            .First(b => b.BatchId == batchId);
    }

    public async Task<BatchDto> SetBatchActiveAsync(
        int actingUserId,
        int batchId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var batch = await _repository.GetBatchByIdAsync(batchId, asTracking: true, cancellationToken);
        if (batch is null) throw new AppException("Batch not found.", 404);
        if (batch.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify batches outside your department.", 403);
        }

        if (batch.IsActive != isActive)
        {
            batch.IsActive = isActive;
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return (await _repository.GetBatchesAsync(deptId, null, null, null, cancellationToken))
            .First(b => b.BatchId == batchId);
    }

    // ========================================================================
    // Sections
    // ========================================================================
    public async Task<IReadOnlyCollection<SectionDto>> GetSectionsAsync(
        int actingUserId,
        int? batchId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetSectionsAsync(deptId, batchId, search, isActive, cancellationToken);
    }

    public async Task<SectionDto> CreateSectionAsync(
        int actingUserId,
        SaveSectionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateSection(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var batch = await _repository.GetBatchByIdAsync(request.BatchId, asTracking: false, cancellationToken);
        if (batch is null) throw new AppException("Batch not found.", 404);
        if (batch.DepartmentId != deptId)
        {
            throw new AppException("You cannot create sections under another department's batch.", 403);
        }
        if (!batch.IsActive) throw new AppException("Cannot add a section to an inactive batch.", 400);

        var name = request.SectionName.Trim();
        if (await _repository.SectionExistsAsync(request.BatchId, name, cancellationToken: cancellationToken))
        {
            throw new AppException("A section with this name already exists in the selected batch.", 409);
        }

        var section = new Section
        {
            BatchId = request.BatchId,
            SectionName = name,
            IsActive = true
        };

        await _repository.AddSectionAsync(section, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetSectionsAsync(deptId, null, null, null, cancellationToken))
            .First(s => s.SectionId == section.SectionId);
    }

    public async Task<SectionDto> UpdateSectionAsync(
        int actingUserId,
        int sectionId,
        SaveSectionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateSection(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var section = await _repository.GetSectionWithBatchAsync(sectionId, asTracking: true, cancellationToken);
        if (section is null) throw new AppException("Section not found.", 404);
        if (section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify sections outside your department.", 403);
        }

        var targetBatch = await _repository.GetBatchByIdAsync(request.BatchId, asTracking: false, cancellationToken);
        if (targetBatch is null) throw new AppException("Target batch not found.", 404);
        if (targetBatch.DepartmentId != deptId)
        {
            throw new AppException("You cannot move a section to another department's batch.", 403);
        }

        var name = request.SectionName.Trim();
        if (await _repository.SectionExistsAsync(request.BatchId, name, sectionId, cancellationToken))
        {
            throw new AppException("A section with this name already exists in the selected batch.", 409);
        }

        section.BatchId = request.BatchId;
        section.SectionName = name;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetSectionsAsync(deptId, null, null, null, cancellationToken))
            .First(s => s.SectionId == sectionId);
    }

    public async Task<SectionDto> SetSectionActiveAsync(
        int actingUserId,
        int sectionId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var section = await _repository.GetSectionWithBatchAsync(sectionId, asTracking: true, cancellationToken);
        if (section is null) throw new AppException("Section not found.", 404);
        if (section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify sections outside your department.", 403);
        }

        if (section.IsActive != isActive)
        {
            section.IsActive = isActive;
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return (await _repository.GetSectionsAsync(deptId, null, null, null, cancellationToken))
            .First(s => s.SectionId == sectionId);
    }

    // ========================================================================
    // Semesters
    // ========================================================================
    public async Task<IReadOnlyCollection<SemesterDto>> GetSemestersAsync(
        int actingUserId,
        int? academicYearId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetSemestersAsync(deptId, academicYearId, search, isActive, cancellationToken);
    }

    public async Task<SemesterDto> CreateSemesterAsync(
        int actingUserId,
        SaveSemesterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateSemester(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var year = await _repository.GetAcademicYearByIdAsync(request.AcademicYearId, cancellationToken);
        if (year is null || !year.IsActive)
        {
            throw new AppException("The selected academic year does not exist or is inactive.", 400);
        }

        var name = request.SemesterName.Trim();
        if (await _repository.SemesterExistsAsync(request.AcademicYearId, deptId, name, cancellationToken: cancellationToken))
        {
            throw new AppException("A semester with this name already exists for the selected academic year.", 409);
        }

        var semester = new Semester
        {
            AcademicYearId = request.AcademicYearId,
            DepartmentId = deptId,
            SemesterName = name,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsActive = true
        };

        await _repository.AddSemesterAsync(semester, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetSemestersAsync(deptId, null, null, null, cancellationToken))
            .First(s => s.SemesterId == semester.SemesterId);
    }

    public async Task<SemesterDto> UpdateSemesterAsync(
        int actingUserId,
        int semesterId,
        SaveSemesterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateSemester(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var semester = await _repository.GetSemesterByIdAsync(semesterId, asTracking: true, cancellationToken);
        if (semester is null) throw new AppException("Semester not found.", 404);
        if (semester.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify semesters outside your department.", 403);
        }

        var year = await _repository.GetAcademicYearByIdAsync(request.AcademicYearId, cancellationToken);
        if (year is null || !year.IsActive)
        {
            throw new AppException("The selected academic year does not exist or is inactive.", 400);
        }

        var name = request.SemesterName.Trim();
        if (await _repository.SemesterExistsAsync(request.AcademicYearId, deptId, name, semesterId, cancellationToken))
        {
            throw new AppException("A semester with this name already exists for the selected academic year.", 409);
        }

        semester.AcademicYearId = request.AcademicYearId;
        semester.SemesterName = name;
        semester.StartDate = request.StartDate;
        semester.EndDate = request.EndDate;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetSemestersAsync(deptId, null, null, null, cancellationToken))
            .First(s => s.SemesterId == semesterId);
    }

    public async Task<SemesterDto> SetSemesterActiveAsync(
        int actingUserId,
        int semesterId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var semester = await _repository.GetSemesterByIdAsync(semesterId, asTracking: true, cancellationToken);
        if (semester is null) throw new AppException("Semester not found.", 404);
        if (semester.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify semesters outside your department.", 403);
        }

        if (semester.IsActive != isActive)
        {
            semester.IsActive = isActive;
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return (await _repository.GetSemestersAsync(deptId, null, null, null, cancellationToken))
            .First(s => s.SemesterId == semesterId);
    }

    private static string GenerateSecureTemporaryPassword()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789!@#$%";
        var bytes = RandomNumberGenerator.GetBytes(14);
        var result = new char[14];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = chars[bytes[i] % chars.Length];
        }
        return new string(result);
    }
}


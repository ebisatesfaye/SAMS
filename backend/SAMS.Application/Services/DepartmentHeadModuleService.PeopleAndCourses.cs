using SAMS.Application.DTOs;
using SAMS.Application.Exceptions;
using SAMS.Application.Validators;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Application.Services;

public sealed partial class DepartmentHeadModuleService
{
    // ========================================================================
    // Students
    // ========================================================================
    public async Task<IReadOnlyCollection<StudentDto>> GetStudentsAsync(
        int actingUserId,
        int? batchId = null,
        int? sectionId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetStudentsAsync(deptId, batchId, sectionId, search, isActive, cancellationToken);
    }

    public async Task<StudentDto> CreateStudentAsync(
        int actingUserId,
        SaveStudentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateStudent(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var section = await _repository.GetSectionWithBatchAsync(request.SectionId, asTracking: false, cancellationToken);
        if (section is null) throw new AppException("Section not found.", 404);
        if (section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You cannot register students into another department's section.", 403);
        }
        if (!section.IsActive) throw new AppException("Cannot assign a student to an inactive section.", 400);

        var studentNumber = request.StudentNumber.Trim().ToUpperInvariant();
        if (await _repository.StudentNumberExistsAsync(studentNumber, cancellationToken: cancellationToken))
        {
            throw new AppException("A student with this StudentNumber already exists.", 409);
        }

        var student = new Student
        {
            StudentNumber = studentNumber,
            FirstName = request.FirstName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim(),
            LastName = request.LastName.Trim(),
            SectionId = request.SectionId,
            EnrollmentDate = request.EnrollmentDate,
            IsActive = true
        };

        await _repository.AddStudentAsync(student, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetStudentsAsync(deptId, null, null, null, null, cancellationToken))
            .First(s => s.StudentId == student.StudentId);
    }

    public async Task<BulkImportResultDto> BulkImportStudentsAsync(
        int actingUserId,
        BulkImportStudentsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        if (request is null || request.SectionId <= 0 || request.Students is null || request.Students.Count == 0)
        {
            throw new AppException("SectionId and at least one student row are required.", 400);
        }

        var section = await _repository.GetSectionWithBatchAsync(request.SectionId, asTracking: false, cancellationToken);
        if (section is null) throw new AppException("Section not found.", 404);
        if (section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You cannot import students into another department's section.", 403);
        }
        if (!section.IsActive) throw new AppException("Cannot import students into an inactive section.", 400);

        var errors = new List<string>();
        var seenNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var normalizedNumbers = new List<string>();

        var index = 0;
        foreach (var row in request.Students)
        {
            index++;
            var rowDto = new SaveStudentRequestDto
            {
                StudentNumber = row.StudentNumber,
                FirstName = row.FirstName,
                MiddleName = row.MiddleName,
                LastName = row.LastName,
                SectionId = request.SectionId,
                EnrollmentDate = row.EnrollmentDate == default ? DateOnly.FromDateTime(_dateTimeProvider.UtcNow) : row.EnrollmentDate
            };
            var rowErrors = DepartmentHeadRequestValidator.ValidateStudent(rowDto);
            foreach (var err in rowErrors)
            {
                errors.Add($"Row {index}: {err}");
            }

            if (!string.IsNullOrWhiteSpace(row.StudentNumber))
            {
                var num = row.StudentNumber.Trim().ToUpperInvariant();
                if (!seenNumbers.Add(num))
                {
                    errors.Add($"Row {index}: Duplicate StudentNumber '{num}' within upload.");
                }
                else
                {
                    normalizedNumbers.Add(num);
                }
            }
        }

        if (normalizedNumbers.Count > 0)
        {
            var existing = await _repository.GetExistingStudentNumbersAsync(normalizedNumbers, cancellationToken);
            foreach (var dup in existing)
            {
                errors.Add($"StudentNumber '{dup}' already exists in the system.");
            }
        }

        if (errors.Count > 0)
        {
            throw new AppException("Bulk student validation failed.", 400, errors);
        }

        var entities = request.Students.Select(row => new Student
        {
            StudentNumber = row.StudentNumber.Trim().ToUpperInvariant(),
            FirstName = row.FirstName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(row.MiddleName) ? null : row.MiddleName.Trim(),
            LastName = row.LastName.Trim(),
            SectionId = request.SectionId,
            EnrollmentDate = row.EnrollmentDate == default ? DateOnly.FromDateTime(_dateTimeProvider.UtcNow) : row.EnrollmentDate,
            IsActive = true
        }).ToArray();

        await _repository.AddStudentsRangeAsync(entities, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        var importedIds = entities.Select(e => e.StudentId).ToHashSet();
        var imported = (await _repository.GetStudentsAsync(deptId, null, request.SectionId, null, null, cancellationToken))
            .Where(s => importedIds.Contains(s.StudentId))
            .ToArray();

        return new BulkImportResultDto
        {
            ImportedCount = imported.Length,
            ImportedStudents = imported
        };
    }

    public async Task<StudentDto> UpdateStudentAsync(
        int actingUserId,
        int studentId,
        SaveStudentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateStudent(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var student = await _repository.GetStudentWithSectionAsync(studentId, asTracking: true, cancellationToken);
        if (student is null) throw new AppException("Student not found.", 404);
        if (student.Section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify students outside your department.", 403);
        }

        var targetSection = await _repository.GetSectionWithBatchAsync(request.SectionId, asTracking: false, cancellationToken);
        if (targetSection is null) throw new AppException("Target section not found.", 404);
        if (targetSection.Batch.DepartmentId != deptId)
        {
            throw new AppException("You cannot transfer a student to another department's section.", 403);
        }

        var studentNumber = request.StudentNumber.Trim().ToUpperInvariant();
        if (await _repository.StudentNumberExistsAsync(studentNumber, studentId, cancellationToken))
        {
            throw new AppException("A student with this StudentNumber already exists.", 409);
        }

        student.StudentNumber = studentNumber;
        student.FirstName = request.FirstName.Trim();
        student.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        student.LastName = request.LastName.Trim();
        student.SectionId = request.SectionId;
        student.EnrollmentDate = request.EnrollmentDate;

        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetStudentsAsync(deptId, null, null, null, null, cancellationToken))
            .First(s => s.StudentId == studentId);
    }

    public async Task<StudentDto> SetStudentActiveAsync(
        int actingUserId,
        int studentId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var student = await _repository.GetStudentWithSectionAsync(studentId, asTracking: true, cancellationToken);
        if (student is null) throw new AppException("Student not found.", 404);
        if (student.Section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify students outside your department.", 403);
        }

        if (student.IsActive != isActive)
        {
            student.IsActive = isActive;
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return (await _repository.GetStudentsAsync(deptId, null, null, null, null, cancellationToken))
            .First(s => s.StudentId == studentId);
    }

    // ========================================================================
    // Instructors (Automatically provisions User + Instructor role)
    // ========================================================================
    public async Task<IReadOnlyCollection<InstructorDto>> GetInstructorsAsync(
        int actingUserId,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetInstructorsAsync(deptId, search, isActive, cancellationToken);
    }

    public async Task<InstructorDto> CreateInstructorAsync(
        int actingUserId,
        CreateInstructorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateCreateInstructor(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(email, cancellationToken: cancellationToken))
        {
            throw new AppException("A user with this email already exists.", 409);
        }

        var empNumber = request.EmployeeNumber.Trim().ToUpperInvariant();
        if (await _repository.EmployeeNumberExistsAsync(empNumber, cancellationToken: cancellationToken))
        {
            throw new AppException("An instructor with this EmployeeNumber already exists.", 409);
        }

        var roles = await _roleRepository.GetAllAsync(cancellationToken);
        var instructorRole = roles.FirstOrDefault(r =>
            string.Equals(r.RoleName, SystemRole.Instructor, StringComparison.OrdinalIgnoreCase))
            ?? throw new AppException("Instructor role is not configured in the database.", 500);

        var rawPassword = string.IsNullOrWhiteSpace(request.InitialPassword)
            ? GenerateSecureTemporaryPassword()
            : request.InitialPassword;

        var now = _dateTimeProvider.UtcNow;
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.HashPassword(rawPassword),
            DepartmentId = deptId,
            IsActive = true,
            CreatedAt = now,
            UserRoles =
            [
                new UserRole
                {
                    RoleId = instructorRole.RoleId,
                    AssignedAt = now
                }
            ]
        };

        var instructor = new Instructor
        {
            User = user,
            EmployeeNumber = empNumber,
            DepartmentId = deptId,
            HireDate = request.HireDate,
            IsActive = true
        };

        await _repository.AddInstructorAsync(instructor, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetInstructorsAsync(deptId, null, null, cancellationToken))
            .First(i => i.InstructorId == instructor.InstructorId);
    }

    public async Task<InstructorDto> UpdateInstructorAsync(
        int actingUserId,
        int instructorId,
        UpdateInstructorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateUpdateInstructor(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var instructor = await _repository.GetInstructorWithUserAsync(instructorId, asTracking: true, cancellationToken);
        if (instructor is null) throw new AppException("Instructor not found.", 404);
        if (instructor.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify instructors outside your department.", 403);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _userRepository.ExistsByEmailAsync(email, instructor.UserId, cancellationToken))
        {
            throw new AppException("A user with this email already exists.", 409);
        }

        var empNumber = request.EmployeeNumber.Trim().ToUpperInvariant();
        if (await _repository.EmployeeNumberExistsAsync(empNumber, instructorId, cancellationToken))
        {
            throw new AppException("An instructor with this EmployeeNumber already exists.", 409);
        }

        instructor.EmployeeNumber = empNumber;
        instructor.HireDate = request.HireDate;
        instructor.User.FirstName = request.FirstName.Trim();
        instructor.User.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        instructor.User.LastName = request.LastName.Trim();
        instructor.User.Email = email;
        instructor.User.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        instructor.User.UpdatedAt = _dateTimeProvider.UtcNow;

        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetInstructorsAsync(deptId, null, null, cancellationToken))
            .First(i => i.InstructorId == instructorId);
    }

    public async Task<InstructorDto> SetInstructorActiveAsync(
        int actingUserId,
        int instructorId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var instructor = await _repository.GetInstructorWithUserAsync(instructorId, asTracking: true, cancellationToken);
        if (instructor is null) throw new AppException("Instructor not found.", 404);
        if (instructor.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify instructors outside your department.", 403);
        }

        instructor.IsActive = isActive;
        instructor.User.IsActive = isActive;
        instructor.User.UpdatedAt = _dateTimeProvider.UtcNow;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetInstructorsAsync(deptId, null, null, cancellationToken))
            .First(i => i.InstructorId == instructorId);
    }

    // ========================================================================
    // Courses
    // ========================================================================
    public async Task<IReadOnlyCollection<CourseDto>> GetCoursesAsync(
        int actingUserId,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetCoursesAsync(deptId, search, isActive, cancellationToken);
    }

    public async Task<CourseDto> CreateCourseAsync(
        int actingUserId,
        SaveCourseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateCourse(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var code = request.CourseCode.Trim().ToUpperInvariant();
        if (await _repository.CourseCodeExistsAsync(deptId, code, cancellationToken: cancellationToken))
        {
            throw new AppException("A course with this CourseCode already exists in your department.", 409);
        }

        var course = new Course
        {
            DepartmentId = deptId,
            CourseCode = code,
            CourseTitle = request.CourseTitle.Trim(),
            CreditHours = request.CreditHours,
            IsActive = true
        };

        await _repository.AddCourseAsync(course, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetCoursesAsync(deptId, null, null, cancellationToken))
            .First(c => c.CourseId == course.CourseId);
    }

    public async Task<CourseDto> UpdateCourseAsync(
        int actingUserId,
        int courseId,
        SaveCourseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateCourse(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var course = await _repository.GetCourseByIdAsync(courseId, asTracking: true, cancellationToken);
        if (course is null) throw new AppException("Course not found.", 404);
        if (course.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify courses outside your department.", 403);
        }

        var code = request.CourseCode.Trim().ToUpperInvariant();
        if (await _repository.CourseCodeExistsAsync(deptId, code, courseId, cancellationToken))
        {
            throw new AppException("A course with this CourseCode already exists in your department.", 409);
        }

        course.CourseCode = code;
        course.CourseTitle = request.CourseTitle.Trim();
        course.CreditHours = request.CreditHours;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetCoursesAsync(deptId, null, null, cancellationToken))
            .First(c => c.CourseId == courseId);
    }

    public async Task<CourseDto> SetCourseActiveAsync(
        int actingUserId,
        int courseId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var course = await _repository.GetCourseByIdAsync(courseId, asTracking: true, cancellationToken);
        if (course is null) throw new AppException("Course not found.", 404);
        if (course.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify courses outside your department.", 403);
        }

        if (course.IsActive != isActive)
        {
            course.IsActive = isActive;
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return (await _repository.GetCoursesAsync(deptId, null, null, cancellationToken))
            .First(c => c.CourseId == courseId);
    }

    // ========================================================================
    // Course Offerings, Instructor Assignment & Enrollments
    // ========================================================================
    public async Task<IReadOnlyCollection<CourseOfferingDto>> GetCourseOfferingsAsync(
        int actingUserId,
        int? semesterId = null,
        int? sectionId = null,
        string? search = null,
        bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetCourseOfferingsAsync(deptId, semesterId, sectionId, search, isActive, cancellationToken);
    }

    public async Task<CourseOfferingDto> CreateCourseOfferingAsync(
        int actingUserId,
        SaveCourseOfferingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateCourseOffering(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        await ValidateOfferingParentsInDepartmentAsync(deptId, request, cancellationToken);

        var code = request.OfferingCode.Trim().ToUpperInvariant();
        if (await _repository.OfferingCodeExistsAsync(request.SemesterId, code, cancellationToken: cancellationToken))
        {
            throw new AppException("An offering with this OfferingCode already exists in the selected semester.", 409);
        }

        var offering = new CourseOffering
        {
            CourseId = request.CourseId,
            SemesterId = request.SemesterId,
            SectionId = request.SectionId,
            OfferingCode = code,
            IsActive = true,
            CreatedAt = _dateTimeProvider.UtcNow
        };

        await _repository.AddCourseOfferingAsync(offering, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetCourseOfferingsAsync(deptId, null, null, null, null, cancellationToken))
            .First(co => co.CourseOfferingId == offering.CourseOfferingId);
    }

    public async Task<CourseOfferingDto> UpdateCourseOfferingAsync(
        int actingUserId,
        int offeringId,
        SaveCourseOfferingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var errors = DepartmentHeadRequestValidator.ValidateCourseOffering(request);
        if (errors.Count > 0) throw new AppException("Validation failed.", 400, errors);

        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: true, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify course offerings outside your department.", 403);
        }

        await ValidateOfferingParentsInDepartmentAsync(deptId, request, cancellationToken);

        var code = request.OfferingCode.Trim().ToUpperInvariant();
        if (await _repository.OfferingCodeExistsAsync(request.SemesterId, code, offeringId, cancellationToken))
        {
            throw new AppException("An offering with this OfferingCode already exists in the selected semester.", 409);
        }

        offering.CourseId = request.CourseId;
        offering.SemesterId = request.SemesterId;
        offering.SectionId = request.SectionId;
        offering.OfferingCode = code;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetCourseOfferingsAsync(deptId, null, null, null, null, cancellationToken))
            .First(co => co.CourseOfferingId == offeringId);
    }

    public async Task<CourseOfferingDto> SetCourseOfferingActiveAsync(
        int actingUserId,
        int offeringId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: true, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You do not have permission to modify course offerings outside your department.", 403);
        }

        if (offering.IsActive != isActive)
        {
            offering.IsActive = isActive;
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return (await _repository.GetCourseOfferingsAsync(deptId, null, null, null, null, cancellationToken))
            .First(co => co.CourseOfferingId == offeringId);
    }

    public async Task<CourseOfferingDto> AssignOfferingInstructorAsync(
        int actingUserId,
        int offeringId,
        AssignOfferingInstructorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        if (request is null || request.InstructorId <= 0)
        {
            throw new AppException("InstructorId must be a positive integer.", 400);
        }

        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: false, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You cannot assign instructors to offerings outside your department.", 403);
        }

        var instructor = await _repository.GetInstructorWithUserAsync(request.InstructorId, asTracking: false, cancellationToken);
        if (instructor is null) throw new AppException("Instructor not found.", 404);
        if (instructor.DepartmentId != deptId)
        {
            throw new AppException("You cannot assign an instructor from another department.", 403);
        }
        if (!instructor.IsActive) throw new AppException("Cannot assign an inactive instructor.", 400);

        var existing = await _repository.GetOfferingInstructorAsync(offeringId, request.InstructorId, cancellationToken);
        if (existing is not null)
        {
            throw new AppException("This instructor is already assigned to the course offering.", 409);
        }

        if (request.IsPrimary)
        {
            await _repository.ClearPrimaryInstructorsAsync(offeringId, cancellationToken);
        }

        await _repository.AddOfferingInstructorAsync(
            new CourseOfferingInstructor
            {
                CourseOfferingId = offeringId,
                InstructorId = request.InstructorId,
                IsPrimary = request.IsPrimary,
                AssignedAt = _dateTimeProvider.UtcNow
            },
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetCourseOfferingsAsync(deptId, null, null, null, null, cancellationToken))
            .First(co => co.CourseOfferingId == offeringId);
    }

    public async Task<CourseOfferingDto> RemoveOfferingInstructorAsync(
        int actingUserId,
        int offeringId,
        int instructorId,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: false, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You cannot modify offerings outside your department.", 403);
        }

        var assignment = await _repository.GetOfferingInstructorAsync(offeringId, instructorId, cancellationToken);
        if (assignment is null) throw new AppException("Instructor assignment not found.", 404);

        _repository.RemoveOfferingInstructor(assignment);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetCourseOfferingsAsync(deptId, null, null, null, null, cancellationToken))
            .First(co => co.CourseOfferingId == offeringId);
    }

    public async Task<IReadOnlyCollection<EnrollmentDto>> GetOfferingEnrollmentsAsync(
        int actingUserId,
        int offeringId,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: false, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You cannot view enrollments outside your department.", 403);
        }

        return await _repository.GetOfferingEnrollmentsAsync(offeringId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<EnrollmentDto>> EnrollStudentAsync(
        int actingUserId,
        int offeringId,
        EnrollStudentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        if (request is null || request.StudentId <= 0)
        {
            throw new AppException("StudentId must be a positive integer.", 400);
        }

        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: false, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You cannot enroll students into offerings outside your department.", 403);
        }

        var student = await _repository.GetStudentWithSectionAsync(request.StudentId, asTracking: false, cancellationToken);
        if (student is null) throw new AppException("Student not found.", 404);
        if (student.Section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You cannot enroll students belonging to another department.", 403);
        }
        if (!student.IsActive) throw new AppException("Cannot enroll an inactive student.", 400);

        if (await _repository.EnrollmentExistsAsync(offeringId, request.StudentId, cancellationToken))
        {
            throw new AppException("Student is already enrolled in this course offering.", 409);
        }

        await _repository.AddEnrollmentAsync(
            new Enrollment
            {
                CourseOfferingId = offeringId,
                StudentId = request.StudentId,
                EnrollmentDate = _dateTimeProvider.UtcNow,
                EnrollmentStatus = EnrollmentStatus.Enrolled
            },
            cancellationToken);

        await _repository.SaveChangesAsync(cancellationToken);
        return await _repository.GetOfferingEnrollmentsAsync(offeringId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<EnrollmentDto>> EnrollSectionStudentsAsync(
        int actingUserId,
        int offeringId,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: false, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You cannot enroll students into offerings outside your department.", 403);
        }

        var sectionStudentIds = await _repository.GetActiveSectionStudentIdsAsync(offering.SectionId, cancellationToken);
        var alreadyEnrolledIds = (await _repository.GetEnrolledStudentIdsAsync(offeringId, cancellationToken)).ToHashSet();

        var now = _dateTimeProvider.UtcNow;
        var newEnrollments = sectionStudentIds
            .Where(id => !alreadyEnrolledIds.Contains(id))
            .Select(studentId => new Enrollment
            {
                CourseOfferingId = offeringId,
                StudentId = studentId,
                EnrollmentDate = now,
                EnrollmentStatus = EnrollmentStatus.Enrolled
            })
            .ToArray();

        if (newEnrollments.Length > 0)
        {
            await _repository.AddEnrollmentsRangeAsync(newEnrollments, cancellationToken);
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return await _repository.GetOfferingEnrollmentsAsync(offeringId, cancellationToken);
    }

    public async Task<EnrollmentDto> UpdateEnrollmentStatusAsync(
        int actingUserId,
        int offeringId,
        int enrollmentId,
        UpdateEnrollmentStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        if (request is null || !Enum.IsDefined(request.EnrollmentStatus))
        {
            throw new AppException("Invalid EnrollmentStatus.", 400);
        }

        var offering = await _repository.GetCourseOfferingWithDetailsAsync(offeringId, asTracking: false, cancellationToken);
        if (offering is null) throw new AppException("Course offering not found.", 404);
        if (offering.Course.DepartmentId != deptId)
        {
            throw new AppException("You cannot modify enrollments outside your department.", 403);
        }

        var enrollment = await _repository.GetEnrollmentByIdAsync(enrollmentId, asTracking: true, cancellationToken);
        if (enrollment is null || enrollment.CourseOfferingId != offeringId)
        {
            throw new AppException("Enrollment not found for this course offering.", 404);
        }

        enrollment.EnrollmentStatus = request.EnrollmentStatus;
        await _repository.SaveChangesAsync(cancellationToken);

        return (await _repository.GetOfferingEnrollmentsAsync(offeringId, cancellationToken))
            .First(e => e.EnrollmentId == enrollmentId);
    }

    // ========================================================================
    // Attendance Monitoring (Read-only for Department Head)
    // ========================================================================
    public async Task<DepartmentAttendanceSummaryDto> GetAttendanceSummaryAsync(
        int actingUserId,
        int? semesterId = null,
        int? courseOfferingId = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetAttendanceSummaryAsync(deptId, semesterId, courseOfferingId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AttendanceSessionSummaryDto>> GetAttendanceSessionsAsync(
        int actingUserId,
        int? courseOfferingId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        return await _repository.GetAttendanceSessionsAsync(deptId, courseOfferingId, fromDate, toDate, cancellationToken);
    }

    public async Task<DepartmentAttendanceSessionDetailDto> GetAttendanceSessionDetailAsync(
        int actingUserId,
        int sessionId,
        CancellationToken cancellationToken = default)
    {
        var deptId = await ResolveAssignedDepartmentIdAsync(actingUserId, cancellationToken);
        var detail = await _repository.GetAttendanceSessionDetailAsync(deptId, sessionId, cancellationToken);
        if (detail is null)
        {
            throw new AppException("Attendance session not found in your department.", 404);
        }

        return detail;
    }

    private async Task ValidateOfferingParentsInDepartmentAsync(
        int deptId,
        SaveCourseOfferingRequestDto request,
        CancellationToken cancellationToken)
    {
        var course = await _repository.GetCourseByIdAsync(request.CourseId, asTracking: false, cancellationToken);
        if (course is null) throw new AppException("Course not found.", 404);
        if (course.DepartmentId != deptId)
        {
            throw new AppException("You cannot use a course from another department.", 403);
        }
        if (!course.IsActive) throw new AppException("Selected course is inactive.", 400);

        var semester = await _repository.GetSemesterByIdAsync(request.SemesterId, asTracking: false, cancellationToken);
        if (semester is null) throw new AppException("Semester not found.", 404);
        if (semester.DepartmentId != deptId)
        {
            throw new AppException("You cannot use a semester from another department.", 403);
        }
        if (!semester.IsActive) throw new AppException("Selected semester is inactive.", 400);

        var section = await _repository.GetSectionWithBatchAsync(request.SectionId, asTracking: false, cancellationToken);
        if (section is null) throw new AppException("Section not found.", 404);
        if (section.Batch.DepartmentId != deptId)
        {
            throw new AppException("You cannot use a section from another department.", 403);
        }
        if (!section.IsActive) throw new AppException("Selected section is inactive.", 400);
    }
}


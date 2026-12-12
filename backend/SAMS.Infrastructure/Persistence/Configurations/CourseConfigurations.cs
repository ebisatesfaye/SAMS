using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SAMS.Core.Entities;

namespace SAMS.Infrastructure.Persistence.Configurations;

public sealed class InstructorConfiguration : IEntityTypeConfiguration<Instructor>
{
    public void Configure(EntityTypeBuilder<Instructor> builder)
    {
        builder.ToTable("Instructors");
        builder.HasKey(i => i.InstructorId);

        builder.Property(i => i.InstructorId).ValueGeneratedOnAdd();
        builder.Property(i => i.EmployeeNumber).HasMaxLength(30).IsRequired();
        builder.Property(i => i.HireDate).HasColumnType("date");
        builder.Property(i => i.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(i => i.UserId).IsUnique().HasDatabaseName("UQ_Instructors_UserId");
        builder.HasIndex(i => i.EmployeeNumber).IsUnique().HasDatabaseName("UQ_Instructors_EmployeeNumber");
        builder.HasIndex(i => i.DepartmentId).HasDatabaseName("IX_Instructors_DepartmentId");

        builder.HasOne(i => i.User)
            .WithOne(u => u.Instructor)
            .HasForeignKey<Instructor>(i => i.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Department)
            .WithMany(d => d.Instructors)
            .HasForeignKey(i => i.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses", t =>
        {
            t.HasCheckConstraint("CHK_Courses_CreditHours", "`CreditHours` > 0");
        });
        builder.HasKey(c => c.CourseId);

        builder.Property(c => c.CourseId).ValueGeneratedOnAdd();
        builder.Property(c => c.CourseCode).HasMaxLength(20).IsRequired();
        builder.Property(c => c.CourseTitle).HasMaxLength(150).IsRequired();
        builder.Property(c => c.CreditHours).IsRequired();
        builder.Property(c => c.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(c => c.DepartmentId).HasDatabaseName("IX_Courses_DepartmentId");
        builder.HasIndex(c => new { c.DepartmentId, c.CourseCode })
            .IsUnique()
            .HasDatabaseName("UQ_Courses_Dept_Code");

        builder.HasOne(c => c.Department)
            .WithMany(d => d.Courses)
            .HasForeignKey(c => c.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
{
    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.ToTable("CourseOfferings");
        builder.HasKey(co => co.CourseOfferingId);

        builder.Property(co => co.CourseOfferingId).ValueGeneratedOnAdd();
        builder.Property(co => co.OfferingCode).HasMaxLength(30).IsRequired();
        builder.Property(co => co.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(co => co.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(co => co.CourseId).HasDatabaseName("IX_CourseOfferings_CourseId");
        builder.HasIndex(co => co.SemesterId).HasDatabaseName("IX_CourseOfferings_SemesterId");
        builder.HasIndex(co => co.SectionId).HasDatabaseName("IX_CourseOfferings_SectionId");
        builder.HasIndex(co => new { co.SemesterId, co.OfferingCode })
            .IsUnique()
            .HasDatabaseName("UQ_CourseOfferings_Semester_Code");

        builder.HasOne(co => co.Course)
            .WithMany(c => c.CourseOfferings)
            .HasForeignKey(co => co.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(co => co.Semester)
            .WithMany(s => s.CourseOfferings)
            .HasForeignKey(co => co.SemesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(co => co.Section)
            .WithMany(sec => sec.CourseOfferings)
            .HasForeignKey(co => co.SectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CourseOfferingInstructorConfiguration : IEntityTypeConfiguration<CourseOfferingInstructor>
{
    public void Configure(EntityTypeBuilder<CourseOfferingInstructor> builder)
    {
        builder.ToTable("CourseOfferingInstructors");
        builder.HasKey(coi => new { coi.CourseOfferingId, coi.InstructorId });

        builder.Property(coi => coi.IsPrimary).HasDefaultValue(false).IsRequired();
        builder.Property(coi => coi.AssignedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(coi => coi.InstructorId).HasDatabaseName("IX_CourseOfferingInstructors_InstructorId");

        builder.HasOne(coi => coi.CourseOffering)
            .WithMany(co => co.CourseOfferingInstructors)
            .HasForeignKey(coi => coi.CourseOfferingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(coi => coi.Instructor)
            .WithMany(i => i.CourseOfferingInstructors)
            .HasForeignKey(coi => coi.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ClassScheduleConfiguration : IEntityTypeConfiguration<ClassSchedule>
{
    public void Configure(EntityTypeBuilder<ClassSchedule> builder)
    {
        builder.ToTable("ClassSchedules", t =>
        {
            t.HasCheckConstraint("CHK_ClassSchedules_DayOfWeek", "`DayOfWeek` BETWEEN 1 AND 7");
            t.HasCheckConstraint("CHK_ClassSchedules_Times", "`EndTime` > `StartTime`");
            t.HasCheckConstraint(
                "CHK_ClassSchedules_EffectiveDates",
                "`EffectiveTo` IS NULL OR `EffectiveTo` >= `EffectiveFrom`");
        });
        builder.HasKey(cs => cs.ScheduleId);

        builder.Property(cs => cs.ScheduleId).ValueGeneratedOnAdd();
        builder.Property(cs => cs.DayOfWeek).HasColumnType("tinyint").IsRequired();
        builder.Property(cs => cs.StartTime).HasColumnType("time(0)").IsRequired();
        builder.Property(cs => cs.EndTime).HasColumnType("time(0)").IsRequired();
        builder.Property(cs => cs.Room).HasMaxLength(50);
        builder.Property(cs => cs.EffectiveFrom).HasColumnType("date").IsRequired();
        builder.Property(cs => cs.EffectiveTo).HasColumnType("date");
        builder.Property(cs => cs.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(cs => cs.CourseOfferingId).HasDatabaseName("IX_ClassSchedules_CourseOfferingId");

        builder.HasOne(cs => cs.CourseOffering)
            .WithMany(co => co.ClassSchedules)
            .HasForeignKey(cs => cs.CourseOfferingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}


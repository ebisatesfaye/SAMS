using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.StudentId);

        builder.Property(s => s.StudentId).ValueGeneratedOnAdd();
        builder.Property(s => s.StudentNumber).HasMaxLength(30).IsRequired();
        builder.Property(s => s.FirstName).HasMaxLength(50).IsRequired();
        builder.Property(s => s.MiddleName).HasMaxLength(50);
        builder.Property(s => s.LastName).HasMaxLength(50).IsRequired();
        builder.Property(s => s.EnrollmentDate).HasColumnType("date").IsRequired();
        builder.Property(s => s.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(s => s.StudentNumber).IsUnique().HasDatabaseName("UQ_Students_StudentNumber");
        builder.HasIndex(s => s.SectionId).HasDatabaseName("IX_Students_SectionId");

        builder.HasOne(s => s.Section)
            .WithMany(sec => sec.Students)
            .HasForeignKey(s => s.SectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("Enrollments", t =>
        {
            t.HasCheckConstraint(
                "CHK_Enrollments_Status",
                "`EnrollmentStatus` IN ('Enrolled', 'Dropped', 'Completed')");
        });
        builder.HasKey(e => e.EnrollmentId);

        builder.Property(e => e.EnrollmentId).ValueGeneratedOnAdd();
        builder.Property(e => e.EnrollmentDate)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();
        builder.Property(e => e.EnrollmentStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(EnrollmentStatus.Enrolled)
            .IsRequired();

        builder.HasIndex(e => e.CourseOfferingId).HasDatabaseName("IX_Enrollments_CourseOfferingId");
        builder.HasIndex(e => e.StudentId).HasDatabaseName("IX_Enrollments_StudentId");
        builder.HasIndex(e => new { e.CourseOfferingId, e.StudentId })
            .IsUnique()
            .HasDatabaseName("UQ_Enrollments_Offering_Student");

        builder.HasOne(e => e.CourseOffering)
            .WithMany(co => co.Enrollments)
            .HasForeignKey(e => e.CourseOfferingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}


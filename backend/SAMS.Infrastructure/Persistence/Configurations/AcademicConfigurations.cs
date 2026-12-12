using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SAMS.Core.Entities;

namespace SAMS.Infrastructure.Persistence.Configurations;

public sealed class CollegeConfiguration : IEntityTypeConfiguration<College>
{
    public void Configure(EntityTypeBuilder<College> builder)
    {
        builder.ToTable("Colleges");
        builder.HasKey(c => c.CollegeId);

        builder.Property(c => c.CollegeId).ValueGeneratedOnAdd();
        builder.Property(c => c.CollegeCode).HasMaxLength(20).IsRequired();
        builder.Property(c => c.CollegeName).HasMaxLength(150).IsRequired();
        builder.Property(c => c.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(c => c.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(c => c.CollegeCode).IsUnique().HasDatabaseName("UQ_Colleges_CollegeCode");
    }
}

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");
        builder.HasKey(d => d.DepartmentId);

        builder.Property(d => d.DepartmentId).ValueGeneratedOnAdd();
        builder.Property(d => d.DepartmentCode).HasMaxLength(20).IsRequired();
        builder.Property(d => d.DepartmentName).HasMaxLength(150).IsRequired();
        builder.Property(d => d.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(d => d.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(d => d.CollegeId).HasDatabaseName("IX_Departments_CollegeId");
        builder.HasIndex(d => new { d.CollegeId, d.DepartmentCode })
            .IsUnique()
            .HasDatabaseName("UQ_Departments_College_Code");

        builder.HasOne(d => d.College)
            .WithMany(c => c.Departments)
            .HasForeignKey(d => d.CollegeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AcademicYearConfiguration : IEntityTypeConfiguration<AcademicYear>
{
    public void Configure(EntityTypeBuilder<AcademicYear> builder)
    {
        builder.ToTable("AcademicYears", t =>
        {
            t.HasCheckConstraint("CHK_AcademicYears_Dates", "`EndDate` > `StartDate`");
        });
        builder.HasKey(a => a.AcademicYearId);

        builder.Property(a => a.AcademicYearId).ValueGeneratedOnAdd();
        builder.Property(a => a.YearName).HasMaxLength(20).IsRequired();
        builder.Property(a => a.StartDate).HasColumnType("date").IsRequired();
        builder.Property(a => a.EndDate).HasColumnType("date").IsRequired();
        builder.Property(a => a.IsCurrent).HasDefaultValue(false).IsRequired();
        builder.Property(a => a.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(a => a.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(a => a.YearName).IsUnique().HasDatabaseName("UQ_AcademicYears_YearName");
    }
}

public sealed class SemesterConfiguration : IEntityTypeConfiguration<Semester>
{
    public void Configure(EntityTypeBuilder<Semester> builder)
    {
        builder.ToTable("Semesters", t =>
        {
            t.HasCheckConstraint("CHK_Semesters_Dates", "`EndDate` > `StartDate`");
        });
        builder.HasKey(s => s.SemesterId);

        builder.Property(s => s.SemesterId).ValueGeneratedOnAdd();
        builder.Property(s => s.SemesterName).HasMaxLength(30).IsRequired();
        builder.Property(s => s.StartDate).HasColumnType("date").IsRequired();
        builder.Property(s => s.EndDate).HasColumnType("date").IsRequired();
        builder.Property(s => s.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(s => s.AcademicYearId).HasDatabaseName("IX_Semesters_AcademicYearId");
        builder.HasIndex(s => s.DepartmentId).HasDatabaseName("IX_Semesters_DepartmentId");
        builder.HasIndex(s => new { s.AcademicYearId, s.DepartmentId, s.SemesterName })
            .IsUnique()
            .HasDatabaseName("UQ_Semesters_Year_Dept_Name");

        builder.HasOne(s => s.AcademicYear)
            .WithMany(a => a.Semesters)
            .HasForeignKey(s => s.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Department)
            .WithMany(d => d.Semesters)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BatchConfiguration : IEntityTypeConfiguration<Batch>
{
    public void Configure(EntityTypeBuilder<Batch> builder)
    {
        builder.ToTable("Batches");
        builder.HasKey(b => b.BatchId);

        builder.Property(b => b.BatchId).ValueGeneratedOnAdd();
        builder.Property(b => b.BatchName).HasMaxLength(50).IsRequired();
        builder.Property(b => b.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(b => b.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(b => b.DepartmentId).HasDatabaseName("IX_Batches_DepartmentId");
        builder.HasIndex(b => b.AcademicYearId).HasDatabaseName("IX_Batches_AcademicYearId");
        builder.HasIndex(b => new { b.DepartmentId, b.AcademicYearId, b.BatchName })
            .IsUnique()
            .HasDatabaseName("UQ_Batches_Dept_Year_Name");

        builder.HasOne(b => b.Department)
            .WithMany(d => d.Batches)
            .HasForeignKey(b => b.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.AcademicYear)
            .WithMany(a => a.Batches)
            .HasForeignKey(b => b.AcademicYearId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("Sections");
        builder.HasKey(s => s.SectionId);

        builder.Property(s => s.SectionId).ValueGeneratedOnAdd();
        builder.Property(s => s.SectionName).HasMaxLength(30).IsRequired();
        builder.Property(s => s.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(s => s.BatchId).HasDatabaseName("IX_Sections_BatchId");
        builder.HasIndex(s => new { s.BatchId, s.SectionName })
            .IsUnique()
            .HasDatabaseName("UQ_Sections_Batch_Name");

        builder.HasOne(s => s.Batch)
            .WithMany(b => b.Sections)
            .HasForeignKey(s => s.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}


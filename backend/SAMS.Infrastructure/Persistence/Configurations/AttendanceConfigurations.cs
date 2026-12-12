using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Configurations;

public sealed class AttendanceSessionConfiguration : IEntityTypeConfiguration<AttendanceSession>
{
    public void Configure(EntityTypeBuilder<AttendanceSession> builder)
    {
        builder.ToTable("AttendanceSessions", t =>
        {
            t.HasCheckConstraint(
                "CHK_AttendanceSessions_Status",
                "`SessionStatus` IN ('Open', 'Completed')");
        });
        builder.HasKey(a => a.AttendanceSessionId);

        builder.Property(a => a.AttendanceSessionId).ValueGeneratedOnAdd();
        builder.Property(a => a.SessionDate).HasColumnType("date").IsRequired();
        builder.Property(a => a.StartTime).HasColumnType("time(0)").IsRequired();
        builder.Property(a => a.EndTime).HasColumnType("time(0)");
        builder.Property(a => a.SessionStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(SessionStatus.Open)
            .IsRequired();
        builder.Property(a => a.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();
        builder.Property(a => a.CompletedAt).HasColumnType("datetime(0)");

        builder.HasIndex(a => a.ScheduleId).HasDatabaseName("IX_AttendanceSessions_ScheduleId");
        builder.HasIndex(a => a.InstructorId).HasDatabaseName("IX_AttendanceSessions_InstructorId");
        builder.HasIndex(a => a.SessionDate).HasDatabaseName("IX_AttendanceSessions_SessionDate");
        builder.HasIndex(a => new { a.ScheduleId, a.SessionDate })
            .IsUnique()
            .HasDatabaseName("UQ_AttendanceSessions_Schedule_Date");

        builder.HasOne(a => a.ClassSchedule)
            .WithMany(cs => cs.AttendanceSessions)
            .HasForeignKey(a => a.ScheduleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Instructor)
            .WithMany(i => i.AttendanceSessions)
            .HasForeignKey(a => a.InstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", t =>
        {
            t.HasCheckConstraint(
                "CHK_AttendanceRecords_Status",
                "`AttendanceStatus` IN ('Present', 'Absent', 'Late')");
        });
        builder.HasKey(ar => ar.AttendanceRecordId);

        builder.Property(ar => ar.AttendanceRecordId).ValueGeneratedOnAdd();
        builder.Property(ar => ar.AttendanceStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(AttendanceStatus.Present)
            .IsRequired();
        builder.Property(ar => ar.Remarks).HasMaxLength(250);
        builder.Property(ar => ar.MarkedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(ar => ar.AttendanceSessionId).HasDatabaseName("IX_AttendanceRecords_SessionId");
        builder.HasIndex(ar => ar.EnrollmentId).HasDatabaseName("IX_AttendanceRecords_EnrollmentId");
        builder.HasIndex(ar => new { ar.AttendanceSessionId, ar.EnrollmentId })
            .IsUnique()
            .HasDatabaseName("UQ_AttendanceRecords_Session_Enrollment");

        builder.HasOne(ar => ar.AttendanceSession)
            .WithMany(s => s.AttendanceRecords)
            .HasForeignKey(ar => ar.AttendanceSessionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ar => ar.Enrollment)
            .WithMany(e => e.AttendanceRecords)
            .HasForeignKey(ar => ar.EnrollmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AttendanceChangeConfiguration : IEntityTypeConfiguration<AttendanceChange>
{
    public void Configure(EntityTypeBuilder<AttendanceChange> builder)
    {
        builder.ToTable("AttendanceChanges", t =>
        {
            t.HasCheckConstraint(
                "CHK_AttendanceChanges_PreviousStatus",
                "`PreviousStatus` IN ('Present', 'Absent', 'Late')");
            t.HasCheckConstraint(
                "CHK_AttendanceChanges_NewStatus",
                "`NewStatus` IN ('Present', 'Absent', 'Late')");
        });
        builder.HasKey(ac => ac.AttendanceChangeId);

        builder.Property(ac => ac.AttendanceChangeId).ValueGeneratedOnAdd();
        builder.Property(ac => ac.PreviousStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(ac => ac.NewStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(ac => ac.ChangeReason).HasMaxLength(250).IsRequired();
        builder.Property(ac => ac.ChangedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(ac => ac.AttendanceRecordId).HasDatabaseName("IX_AttendanceChanges_RecordId");
        builder.HasIndex(ac => ac.ChangedByUserId).HasDatabaseName("IX_AttendanceChanges_ChangedByUserId");

        builder.HasOne(ac => ac.AttendanceRecord)
            .WithMany(ar => ar.AttendanceChanges)
            .HasForeignKey(ac => ac.AttendanceRecordId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ac => ac.ChangedByUser)
            .WithMany(u => u.AttendanceChanges)
            .HasForeignKey(ac => ac.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}


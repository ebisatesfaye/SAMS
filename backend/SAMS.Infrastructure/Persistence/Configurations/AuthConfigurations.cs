using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SAMS.Core.Entities;
using SAMS.Core.Enums;

namespace SAMS.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.UserId);

        builder.Property(u => u.UserId).ValueGeneratedOnAdd();
        builder.Property(u => u.FirstName).HasMaxLength(50).IsRequired();
        builder.Property(u => u.MiddleName).HasMaxLength(50);
        builder.Property(u => u.LastName).HasMaxLength(50).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150).IsRequired();
        builder.Property(u => u.PhoneNumber).HasMaxLength(20);
        builder.Property(u => u.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(u => u.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(u => u.CreatedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();
        builder.Property(u => u.UpdatedAt).HasColumnType("datetime(0)");

        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
        builder.HasIndex(u => u.DepartmentId).HasDatabaseName("IX_Users_DepartmentId");

        builder.HasOne(u => u.Department)
            .WithMany(d => d.Users)
            .HasForeignKey(u => u.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(r => r.RoleId);

        builder.Property(r => r.RoleId).ValueGeneratedOnAdd();
        builder.Property(r => r.RoleName).HasMaxLength(50).IsRequired();

        builder.HasIndex(r => r.RoleName).IsUnique().HasDatabaseName("UQ_Roles_RoleName");

        builder.HasData(
            new Role { RoleId = 1, RoleName = SystemRole.SystemAdministrator },
            new Role { RoleId = 2, RoleName = SystemRole.DepartmentHead },
            new Role { RoleId = 3, RoleName = SystemRole.Instructor }
        );
    }
}

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("UserRoles");
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });

        builder.Property(ur => ur.AssignedAt)
            .HasColumnType("datetime(0)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(0)")
            .IsRequired();

        builder.HasIndex(ur => ur.RoleId).HasDatabaseName("IX_UserRoles_RoleId");

        builder.HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}


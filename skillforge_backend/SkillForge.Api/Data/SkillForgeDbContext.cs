using Microsoft.EntityFrameworkCore;
using SkillForge.Api.Models.Entities;

namespace SkillForge.Api.Data;

/// <summary>
/// Code First database model for SkillForge. Entity classes and this Fluent API
/// configuration are the source of truth for the SQL Server schema.
/// </summary>
public sealed class SkillForgeDbContext(DbContextOptions<SkillForgeDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<TeacherProfile> TeacherProfiles => Set<TeacherProfile>();
    public DbSet<TeacherApprovalHistory> TeacherApprovalHistories => Set<TeacherApprovalHistory>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Course> Courses => Set<Course>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(x => x.RoleId);
            entity.Property(x => x.RoleName).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(200);
            entity.HasIndex(x => x.RoleName).IsUnique().HasDatabaseName("UQ_Roles_RoleName");
            entity.HasData(
                new Role { RoleId = 1, RoleName = "Admin", Description = "Manages teacher applications and platform access." },
                new Role { RoleId = 2, RoleName = "Student", Description = "Browses published courses." },
                new Role { RoleId = 3, RoleName = "Teacher", Description = "Creates and manages courses after approval." });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users", table => table.HasCheckConstraint(
                "CK_Users_AccountStatus", "[AccountStatus] IN ('PendingApproval','Active','Suspended','Disabled')"));
            entity.HasKey(x => x.UserId);
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(254).UseCollation("Latin1_General_100_CI_AS").IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(25);
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.AccountStatus).HasMaxLength(20).HasDefaultValue("Active").IsRequired();
            entity.Property(x => x.CreatedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(x => x.UpdatedAt).HasPrecision(0);
            entity.Property(x => x.LastLoginAt).HasPrecision(0);
            entity.Property(x => x.EmailVerifiedAt).HasPrecision(0);
            entity.Property(x => x.DeactivatedAt).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Users_Email");
            entity.HasIndex(x => x.RoleId).HasDatabaseName("IX_Users_RoleId");
            entity.HasIndex(x => x.AccountStatus).HasDatabaseName("IX_Users_AccountStatus");
            entity.HasOne(x => x.Role).WithMany(x => x.Users)
                .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Users_Roles");
        });

        modelBuilder.Entity<StudentProfile>(entity =>
        {
            entity.ToTable("StudentProfiles", table => table.HasCheckConstraint(
                "CK_StudentProfiles_CurrentYear", "[CurrentYear] BETWEEN 1 AND 10"));
            entity.HasKey(x => x.StudentProfileId);
            entity.Property(x => x.StudentRegistrationNo).HasMaxLength(40).IsRequired();
            entity.Property(x => x.InstitutionName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Department).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ProgramName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CreatedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(x => x.UpdatedAt).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("UQ_StudentProfiles_UserId");
            entity.HasIndex(x => x.StudentRegistrationNo).IsUnique().HasDatabaseName("UQ_StudentProfiles_RegistrationNo");
            entity.HasOne(x => x.User).WithOne(x => x.StudentProfile)
                .HasForeignKey<StudentProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StudentProfiles_Users");
        });

        modelBuilder.Entity<TeacherProfile>(entity =>
        {
            entity.ToTable("TeacherProfiles", table => table.HasCheckConstraint(
                "CK_TeacherProfiles_ApprovalStatus", "[ApprovalStatus] IN ('Pending','Approved','Rejected')"));
            entity.HasKey(x => x.TeacherProfileId);
            entity.Property(x => x.EmployeeNumber).HasMaxLength(40);
            entity.Property(x => x.Department).HasMaxLength(120).IsRequired();
            entity.Property(x => x.AcademicTitle).HasMaxLength(100);
            entity.Property(x => x.HighestQualification).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Specialization).HasMaxLength(150).IsRequired();
            entity.Property(x => x.CurrentInstitution).HasMaxLength(180);
            entity.Property(x => x.ProfessionalSummary).HasMaxLength(1000);
            entity.Property(x => x.ApprovalStatus).HasMaxLength(20).HasDefaultValue("Pending").IsRequired();
            entity.Property(x => x.SubmittedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(x => x.CreatedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(x => x.UpdatedAt).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("UQ_TeacherProfiles_UserId");
            entity.HasIndex(x => x.ApprovalStatus).HasDatabaseName("IX_TeacherProfiles_ApprovalStatus");
            entity.HasIndex(x => x.EmployeeNumber).IsUnique().HasFilter("[EmployeeNumber] IS NOT NULL")
                .HasDatabaseName("UX_TeacherProfiles_EmployeeNumber");
            entity.HasOne(x => x.User).WithOne(x => x.TeacherProfile)
                .HasForeignKey<TeacherProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_TeacherProfiles_Users");
        });

        modelBuilder.Entity<TeacherApprovalHistory>(entity =>
        {
            entity.ToTable("TeacherApprovalHistory", table => table.HasCheckConstraint(
                "CK_TeacherApprovalHistory_Status", "[PreviousStatus] IN ('Pending','Approved','Rejected') AND [NewStatus] IN ('Approved','Rejected')"));
            entity.HasKey(x => x.ApprovalHistoryId);
            entity.Property(x => x.PreviousStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.NewStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReviewNotes).HasMaxLength(1000);
            entity.Property(x => x.ReviewedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.TeacherUserId, x.ReviewedAt })
                .IsDescending(false, true).HasDatabaseName("IX_TeacherApprovalHistory_TeacherUserId");
            entity.HasOne(x => x.TeacherUser).WithMany(x => x.TeacherApprovalHistoryTeacherUsers)
                .HasForeignKey(x => x.TeacherUserId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_TeacherApprovalHistory_Teacher");
            entity.HasOne(x => x.ReviewedByAdminUser).WithMany(x => x.TeacherApprovalHistoryReviewedByAdminUsers)
                .HasForeignKey(x => x.ReviewedByAdminUserId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_TeacherApprovalHistory_Admin");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(x => x.CategoryId);
            entity.Property(x => x.CategoryName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.CategoryName).IsUnique().HasDatabaseName("UQ_Categories_CategoryName");
            var seededAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            entity.HasData(
                new Category { CategoryId = 1, CategoryName = "Programming", Description = "Programming languages, software development and application engineering.", IsActive = true, CreatedAt = seededAt },
                new Category { CategoryId = 2, CategoryName = "Database Systems", Description = "Database design, SQL, data modelling and data management.", IsActive = true, CreatedAt = seededAt },
                new Category { CategoryId = 3, CategoryName = "Web Development", Description = "Frontend, backend and full-stack web application development.", IsActive = true, CreatedAt = seededAt },
                new Category { CategoryId = 4, CategoryName = "Data Science", Description = "Data analysis, statistics, machine learning and visualization.", IsActive = true, CreatedAt = seededAt },
                new Category { CategoryId = 5, CategoryName = "Computer Networks", Description = "Networking fundamentals, protocols, infrastructure and security.", IsActive = true, CreatedAt = seededAt },
                new Category { CategoryId = 6, CategoryName = "Cloud Computing", Description = "Cloud platforms, deployment, containers and distributed systems.", IsActive = true, CreatedAt = seededAt });
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses", table =>
            {
                table.HasCheckConstraint("CK_Courses_Credits", "[Credits] > 0");
                table.HasCheckConstraint("CK_Courses_DurationHours", "[DurationHours] > 0");
                table.HasCheckConstraint("CK_Courses_CourseStatus", "[CourseStatus] IN ('Draft','Published')");
            });
            entity.HasKey(x => x.CourseId);
            entity.Property(x => x.CourseCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000);
            entity.Property(x => x.DifficultyLevel).HasMaxLength(20).IsRequired();
            entity.Property(x => x.CourseStatus).HasMaxLength(20).HasDefaultValue("Draft").IsRequired();
            entity.Property(x => x.CreatedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(x => x.UpdatedAt).HasPrecision(0);
            entity.Property(x => x.PublishedAt).HasPrecision(0);
            entity.Property(x => x.RowVersion).IsRowVersion().IsConcurrencyToken();
            entity.HasIndex(x => x.CourseCode).IsUnique().HasDatabaseName("UQ_Courses_CourseCode");
            entity.HasIndex(x => x.CategoryId).HasDatabaseName("IX_Courses_CategoryId");
            entity.HasIndex(x => x.CourseStatus).HasDatabaseName("IX_Courses_CourseStatus");
            entity.HasIndex(x => x.CreatedByUserId).HasDatabaseName("IX_Courses_CreatedByUserId");
            entity.HasOne(x => x.Category).WithMany(x => x.Courses)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Courses_Categories");
            entity.HasOne(x => x.CreatedByUser).WithMany(x => x.CourseCreatedByUsers)
                .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Courses_CreatedBy");
            entity.HasOne(x => x.UpdatedByUser).WithMany(x => x.CourseUpdatedByUsers)
                .HasForeignKey(x => x.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Courses_UpdatedBy");
        });
    }
}

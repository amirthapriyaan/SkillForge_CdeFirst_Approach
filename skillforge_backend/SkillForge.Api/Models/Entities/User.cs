using System;
using System.Collections.Generic;

namespace SkillForge.Api.Models.Entities;

public partial class User
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }

    public string Email { get; set; } = null!;

    public string? PhoneNumber { get; set; }

    public string PasswordHash { get; set; } = null!;

    public int RoleId { get; set; }

    public string AccountStatus { get; set; } = null!;

    public DateTime? EmailVerifiedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime? DeactivatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<Course> CourseCreatedByUsers { get; set; } = new List<Course>();

    public virtual ICollection<Course> CourseUpdatedByUsers { get; set; } = new List<Course>();

    public virtual Role Role { get; set; } = null!;

    public virtual StudentProfile? StudentProfile { get; set; }

    public virtual ICollection<TeacherApprovalHistory> TeacherApprovalHistoryReviewedByAdminUsers { get; set; } = new List<TeacherApprovalHistory>();

    public virtual ICollection<TeacherApprovalHistory> TeacherApprovalHistoryTeacherUsers { get; set; } = new List<TeacherApprovalHistory>();

    public virtual TeacherProfile? TeacherProfile { get; set; }
}

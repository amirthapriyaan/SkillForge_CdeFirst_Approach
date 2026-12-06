using System;
using System.Collections.Generic;

namespace SkillForge.Api.Models.Entities;

public partial class TeacherProfile
{
    public int TeacherProfileId { get; set; }

    public int UserId { get; set; }

    public string? EmployeeNumber { get; set; }

    public string Department { get; set; } = null!;

    public string? AcademicTitle { get; set; }

    public string HighestQualification { get; set; } = null!;

    public string Specialization { get; set; } = null!;

    public byte YearsOfExperience { get; set; }

    public string? CurrentInstitution { get; set; }

    public string? ProfessionalSummary { get; set; }

    public string ApprovalStatus { get; set; } = null!;

    public DateTime SubmittedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

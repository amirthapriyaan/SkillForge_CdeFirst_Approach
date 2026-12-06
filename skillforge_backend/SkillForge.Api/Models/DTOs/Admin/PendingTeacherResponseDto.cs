namespace SkillForge.Api.Models.DTOs.Admin;

public sealed class PendingTeacherResponseDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Department { get; set; } = string.Empty;
    public string? AcademicTitle { get; set; }
    public string HighestQualification { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public byte YearsOfExperience { get; set; }
    public string? CurrentInstitution { get; set; }
    public string? ProfessionalSummary { get; set; }
    public DateTime SubmittedAt { get; set; }
}

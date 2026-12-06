using System.ComponentModel.DataAnnotations;

namespace SkillForge.Api.Models.DTOs.Auth;

public sealed class RegisterRequestDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateOnly? DateOfBirth { get; set; }

    [Required, StringLength(254), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(25)]
    public string? PhoneNumber { get; set; }

    [Required]
    [RegularExpression("^(Student|Teacher)$",
        ErrorMessage = "Designation must be Student or Teacher.")]
    public string Designation { get; set; } = string.Empty;

    [Required, MinLength(8), StringLength(100)]
    public string Password { get; set; } = string.Empty;

    // Student profile fields. They are optional during common registration.
    [StringLength(40)]
    public string? StudentRegistrationNo { get; set; }
    [StringLength(180)]
    public string? InstitutionName { get; set; }
    [StringLength(120)]
    public string? Department { get; set; }
    [StringLength(120)]
    public string? ProgramName { get; set; }
    public byte? CurrentYear { get; set; }
    public DateOnly? AdmissionDate { get; set; }
    public DateOnly? ExpectedGraduationDate { get; set; }

    // Teacher application fields. These are required for Teacher applications.
    [StringLength(40)]
    public string? EmployeeNumber { get; set; }
    [StringLength(100)]
    public string? AcademicTitle { get; set; }
    [StringLength(150)]
    public string? HighestQualification { get; set; }
    [StringLength(150)]
    public string? Specialization { get; set; }
    public byte? YearsOfExperience { get; set; }
    [StringLength(180)]
    public string? CurrentInstitution { get; set; }
    [StringLength(1000)]
    public string? ProfessionalSummary { get; set; }
}

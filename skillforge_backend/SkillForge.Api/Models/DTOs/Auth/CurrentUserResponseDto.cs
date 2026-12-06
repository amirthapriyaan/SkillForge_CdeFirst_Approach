namespace SkillForge.Api.Models.DTOs.Auth;

public sealed class CurrentUserResponseDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public string? TeacherApprovalStatus { get; set; }
}

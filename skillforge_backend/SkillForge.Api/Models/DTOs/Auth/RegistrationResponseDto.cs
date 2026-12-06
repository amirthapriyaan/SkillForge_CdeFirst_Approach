namespace SkillForge.Api.Models.DTOs.Auth;

public sealed class RegistrationResponseDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

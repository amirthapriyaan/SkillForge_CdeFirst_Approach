using System.ComponentModel.DataAnnotations;

namespace SkillForge.Api.Models.DTOs.Auth;

public sealed class LoginRequestDto
{
    [Required, StringLength(254), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Password { get; set; } = string.Empty;
}

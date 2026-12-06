using SkillForge.Api.Models.DTOs.Auth;

namespace SkillForge.Api.Services.Interfaces;

public interface IAuthService
{
    Task<RegistrationResponseDto> RegisterAsync(RegisterRequestDto request);
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
    Task<CurrentUserResponseDto> GetCurrentUserAsync(int userId);
}

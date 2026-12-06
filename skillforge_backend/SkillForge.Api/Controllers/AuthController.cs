using System.Security.Claims;
using SkillForge.Api.Models.DTOs.Auth;
using SkillForge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace SkillForge.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("AuthEndpoints")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<RegistrationResponseDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request)
    {
        RegistrationResponseDto result =
            await _authService.RegisterAsync(request);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto request)
    {
        LoginResponseDto result = await _authService.LoginAsync(request);
        return Ok(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
        {
            return Unauthorized();
        }

        CurrentUserResponseDto result =
            await _authService.GetCurrentUserAsync(userId);

        return Ok(result);
    }
}

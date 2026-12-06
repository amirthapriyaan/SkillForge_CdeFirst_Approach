using System.Security.Claims;
using SkillForge.Api.Models.DTOs.Admin;
using SkillForge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkillForge.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("teachers/pending")]
    public async Task<IActionResult> GetPendingTeachers()
    {
        IReadOnlyList<PendingTeacherResponseDto> result =
            await _adminService.GetPendingTeachersAsync();

        return Ok(result);
    }

    [HttpPut("teachers/{id:int}/approve")]
    public async Task<IActionResult> ApproveTeacher(
        int id,
        [FromBody] TeacherReviewRequestDto? request)
    {
        if (!TryGetAdminUserId(out int adminUserId))
            return Unauthorized();

        await _adminService.ReviewTeacherAsync(
            id,
            adminUserId,
            approve: true,
            request?.ReviewNotes);

        return NoContent();
    }

    [HttpPut("teachers/{id:int}/reject")]
    public async Task<IActionResult> RejectTeacher(
        int id,
        [FromBody] TeacherReviewRequestDto? request)
    {
        if (!TryGetAdminUserId(out int adminUserId))
            return Unauthorized();

        await _adminService.ReviewTeacherAsync(
            id,
            adminUserId,
            approve: false,
            request?.ReviewNotes);

        return NoContent();
    }

    private bool TryGetAdminUserId(out int adminUserId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out adminUserId);
    }
}

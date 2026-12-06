using System.Security.Claims;
using SkillForge.Api.Models.DTOs.Common;
using SkillForge.Api.Models.DTOs.Courses;
using SkillForge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkillForge.Api.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public sealed class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    [HttpGet]
    [Authorize(Roles = "Student,Teacher")]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaginationQueryDto pagination,
        [FromQuery] string? search,
        [FromQuery] int? categoryId)
    {
        var result = await _courseService.GetPagedAsync(
            pagination,
            search,
            categoryId,
            publishedOnly: User.IsInRole("Student"));

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Student,Teacher")]
    public async Task<IActionResult> GetById(int id)
    {
        var course = await _courseService.GetByIdAsync(id, publishedOnly: User.IsInRole("Student"));

        if (course is null)
            return NotFound(new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Course not found", Detail = "The requested course does not exist or is not available to your account." });

        return Ok(course);
    }

    [HttpPost]
    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Create(
        [FromBody] CourseCreateRequestDto request)
    {
        if (!TryGetAuthenticatedUserId(out int actorUserId))
            return Unauthorized();

        var createdCourse = await _courseService.CreateAsync(
            request,
            actorUserId);

        return CreatedAtAction(
            nameof(GetById),
            new { id = createdCourse.CourseId },
            createdCourse);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] CourseUpdateRequestDto request)
    {
        if (!TryGetAuthenticatedUserId(out int actorUserId))
            return Unauthorized();

        var updatedCourse = await _courseService.UpdateAsync(
            id,
            request,
            actorUserId);

        if (updatedCourse is null)
            return NotFound(new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Course not found", Detail = "The requested course does not exist or is not available to your account." });

        return Ok(updatedCourse);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetAuthenticatedUserId(out int actorUserId))
            return Unauthorized();

        bool deleted = await _courseService.DeleteAsync(id, actorUserId);

        if (!deleted)
            return NotFound(new Microsoft.AspNetCore.Mvc.ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Course not found", Detail = "The requested course does not exist or is not available to your account." });

        return NoContent();
    }

    private bool TryGetAuthenticatedUserId(out int userId)
    {
        return int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out userId);
    }
}

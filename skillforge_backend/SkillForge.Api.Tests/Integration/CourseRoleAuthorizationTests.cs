using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SkillForge.Api.Models.DTOs.Courses;
using Xunit;

namespace SkillForge.Api.Tests.Integration;

/// <summary>
/// HTTP-level authorization tests. These requests traverse the real ASP.NET Core
/// routing, JWT bearer authentication, authorization middleware and MVC endpoints.
/// </summary>
public sealed class CourseRoleAuthorizationTests : IClassFixture<SkillForgeApiFactory>
{
    private readonly SkillForgeApiFactory _factory;

    public CourseRoleAuthorizationTests(SkillForgeApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("POST", "/api/courses")]
    [InlineData("PUT", "/api/courses/123")]
    [InlineData("DELETE", "/api/courses/123")]
    public async Task Student_WriteCourseEndpoints_Return403Forbidden(string method, string url)
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", SkillForgeApiFactory.CreateStudentToken());

        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new CourseCreateRequestDto
            {
                CourseCode = "AUTH-TEST-101",
                Title = "Authorization integration test",
                Description = "This request must be rejected before course business logic runs.",
                CategoryId = 1,
                Credits = 3,
                DurationHours = 20,
                DifficultyLevel = "Beginner"
            });
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/courses")]
    [InlineData("PUT", "/api/courses/123")]
    [InlineData("DELETE", "/api/courses/123")]
    public async Task Anonymous_WriteCourseEndpoints_Return401Unauthorized(string method, string url)
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new CourseCreateRequestDto
            {
                CourseCode = "AUTH-TEST-102",
                Title = "Unauthenticated authorization test",
                CategoryId = 1,
                Credits = 3,
                DurationHours = 20,
                DifficultyLevel = "Beginner"
            });
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Theory]
    [InlineData("POST", "/api/courses")]
    [InlineData("PUT", "/api/courses/123")]
    [InlineData("DELETE", "/api/courses/123")]
    public async Task ApprovedTeacher_WriteCourseEndpoints_PassAuthorization(string method, string url)
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", SkillForgeApiFactory.CreateTeacherToken());

        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = JsonContent.Create(new CourseCreateRequestDto
            {
                CourseCode = "AUTH-TEST-TEACHER",
                Title = "Teacher authorization integration test",
                Description = "A Teacher must pass the role gate for write endpoints.",
                CategoryId = 1,
                Credits = 3,
                DurationHours = 20,
                DifficultyLevel = "Beginner"
            });
        }

        using var response = await client.SendAsync(request);

        // The role gate must not reject an approved Teacher.
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ApprovedTeacher_DeleteMissingCourse_Returns404()
    {
        await _factory.EnsureSeededAsync();
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", SkillForgeApiFactory.CreateTeacherToken());

        using var response = await client.DeleteAsync("/api/courses/987654");

        // Reaching the business logic (course not found) proves the Teacher was authorized.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

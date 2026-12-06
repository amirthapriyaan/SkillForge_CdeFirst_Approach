using SkillForge.Api.Models.Entities;
using SkillForge.Api.Models.DTOs.Common;
using SkillForge.Api.Models.DTOs.Courses;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Implementations;
using Moq;
using Xunit;
using static SkillForge.Api.Tests.Helpers.TestData;

namespace SkillForge.Api.Tests.Services;

public sealed class CourseServiceTests
{
    private readonly Mock<ICourseRepository> _repository = new();
    private CourseService CreateService() => new(_repository.Object);

    [Fact]
    public async Task GetByIdAsync_ReturnsCourse_WhenCourseExists()
    {
        var course = Course();
        _repository.Setup(r => r.GetByIdAsync(10, true)).ReturnsAsync(course);

        var result = await CreateService().GetByIdAsync(10, true);

        Assert.NotNull(result);
        Assert.Equal("CS101", result.CourseCode);
        Assert.Equal("Programming", result.CategoryName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task GetByIdAsync_ThrowsForInvalidId(int id)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().GetByIdAsync(id, false));
    }

    [Fact]
    public async Task CreateAsync_CreatesDraftCourse_WithTrimmedValues()
    {
        var course = Course();
        _repository.Setup(r => r.GetByCourseCodeAsync("CS101")).ReturnsAsync((Course?)null);
        _repository.Setup(r => r.CategoryExistsAsync(1)).ReturnsAsync(true);
        _repository.Setup(r => r.AddAsync(It.IsAny<Course>()))
            .Callback<Course>(created => { created.CourseId = 10; course.CourseCode = created.CourseCode; })
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);

        var result = await CreateService().CreateAsync(new CourseCreateRequestDto
        {
            CourseCode = " CS101 ", Title = " Introduction to C# ", CategoryId = 1,
            Credits = 3, DurationHours = 40, DifficultyLevel = " Beginner "
        }, 7);

        Assert.Equal("CS101", result.CourseCode);
        Assert.Equal("Draft", result.CourseStatus);
        _repository.Verify(r => r.AddAsync(It.IsAny<Course>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ThrowsForBlankTitle_AndDoesNotCallRepository()
    {
        var request = new CourseCreateRequestDto
        { CourseCode = "CS101", Title = " ", CategoryId = 1, Credits = 3, DurationHours = 40, DifficultyLevel = "Beginner" };

        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().CreateAsync(request, 7));
        _repository.Verify(r => r.AddAsync(It.IsAny<Course>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ThrowsWhenCourseCodeAlreadyExists()
    {
        _repository.Setup(r => r.GetByCourseCodeAsync("CS101")).ReturnsAsync(Course());
        var request = new CourseCreateRequestDto
        { CourseCode = "CS101", Title = "C#", CategoryId = 1, Credits = 3, DurationHours = 40, DifficultyLevel = "Beginner" };

        await Assert.ThrowsAsync<SkillForge.Api.Exceptions.ConflictException>(() => CreateService().CreateAsync(request, 7));
    }

    [Fact]
    public async Task GetPagedAsync_NormalizesInvalidPagination()
    {
        _repository.Setup(r => r.GetPagedAsync(1, 10, null, null, false))
            .ReturnsAsync(((IReadOnlyList<Course>)new[] { Course() }, 1));
        var query = new PaginationQueryDto { PageNumber = 0, PageSize = -5 };

        var result = await CreateService().GetPagedAsync(query, null, null, false);

        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenCourseDoesNotExist()
    {
        _repository.Setup(r => r.GetByIdAsync(99, false)).ReturnsAsync((Course?)null);

        var result = await CreateService().DeleteAsync(99, 7);

        Assert.False(result);
        _repository.Verify(r => r.Delete(It.IsAny<Course>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingCourse()
    {
        var course = Course();
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);
        _repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);

        var result = await CreateService().DeleteAsync(10, 7);

        Assert.True(result);
        _repository.Verify(r => r.Delete(course), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsForbidden_WhenCourseBelongsToAnotherTeacher()
    {
        var course = Course(); // CreatedByUserId = 7
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);
        var request = new CourseUpdateRequestDto
        { CourseCode = "CS101", Title = "Attempted update", CategoryId = 1, Credits = 3, DurationHours = 40, DifficultyLevel = "Beginner" };

        var exception = await Assert.ThrowsAsync<SkillForge.Api.Exceptions.ApiException>(
            () => CreateService().UpdateAsync(10, request, 99));

        Assert.Equal(403, exception.StatusCode);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ThrowsForbidden_WhenCourseBelongsToAnotherTeacher()
    {
        var course = Course(); // CreatedByUserId = 7
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);

        var exception = await Assert.ThrowsAsync<SkillForge.Api.Exceptions.ApiException>(
            () => CreateService().DeleteAsync(10, 99));

        Assert.Equal(403, exception.StatusCode);
        _repository.Verify(r => r.Delete(It.IsAny<Course>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingCourseAndReturnsUpdatedValues()
    {
        var course = Course();
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);
        _repository.Setup(r => r.GetByCourseCodeAsync("CS102")).ReturnsAsync((Course?)null);
        _repository.Setup(r => r.CategoryExistsAsync(1)).ReturnsAsync(true);
        _repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);
        var request = new CourseUpdateRequestDto
        { CourseCode = " CS102 ", Title = " Updated C# ", CategoryId = 1, Credits = 4, DurationHours = 45, DifficultyLevel = "Intermediate" };

        var result = await CreateService().UpdateAsync(10, request, 7);

        Assert.NotNull(result);
        Assert.Equal("CS102", result.CourseCode);
        Assert.Equal("Updated C#", result.Title);
        Assert.Equal(7, course.UpdatedByUserId);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_PublishesCourse_AndSetsPublishedAtUtc()
    {
        var course = Course();
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);
        _repository.Setup(r => r.GetByCourseCodeAsync("CS101")).ReturnsAsync(course);
        _repository.Setup(r => r.CategoryExistsAsync(1)).ReturnsAsync(true);
        _repository.Setup(r => r.SaveChangesAsync()).ReturnsAsync(true);
        var request = new CourseUpdateRequestDto
        {
            CourseCode = "CS101", Title = "Introduction to C#", CategoryId = 1,
            Credits = 3, DurationHours = 40, DifficultyLevel = "Beginner",
            CourseStatus = "Published"
        };

        var result = await CreateService().UpdateAsync(10, request, 7);

        Assert.NotNull(result);
        Assert.Equal("Published", result.CourseStatus);
        Assert.NotNull(result.PublishedAt);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenCourseDoesNotExist()
    {
        _repository.Setup(r => r.GetByIdAsync(404, false)).ReturnsAsync((Course?)null);
        var request = new CourseUpdateRequestDto
        { CourseCode = "CS404", Title = "Missing", CategoryId = 1, Credits = 3, DurationHours = 30, DifficultyLevel = "Beginner" };

        var result = await CreateService().UpdateAsync(404, request, 7);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsConflict_WhenCourseCodeBelongsToAnotherCourse()
    {
        var course = Course();
        _repository.Setup(r => r.GetByIdAsync(10, false)).ReturnsAsync(course);
        _repository.Setup(r => r.GetByCourseCodeAsync("CS102"))
            .ReturnsAsync(new Course { CourseId = 11, CourseCode = "CS102" });
        var request = new CourseUpdateRequestDto
        { CourseCode = "CS102", Title = "Updated", CategoryId = 1, Credits = 3, DurationHours = 30, DifficultyLevel = "Beginner" };

        await Assert.ThrowsAsync<SkillForge.Api.Exceptions.ConflictException>(
            () => CreateService().UpdateAsync(10, request, 7));
    }
}

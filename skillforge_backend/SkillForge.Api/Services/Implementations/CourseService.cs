using SkillForge.Api.Exceptions;
using SkillForge.Api.Constants;

using SkillForge.Api.Models.DTOs.Common;
using SkillForge.Api.Models.DTOs.Courses;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Interfaces;

namespace SkillForge.Api.Services.Implementations;

public sealed class CourseService : ICourseService
{
    private readonly ICourseRepository _courseRepository;

    public CourseService(ICourseRepository courseRepository)
    {
        _courseRepository = courseRepository;
    }

    public async Task<CourseResponseDto?> GetByIdAsync(int courseId, bool publishedOnly)
    {
        if (courseId <= 0)
            throw new ArgumentException("Invalid course ID.");

        Course? course = await _courseRepository.GetByIdAsync(courseId, publishedOnly);

        return course is null ? null : MapToResponse(course);
    }

    public async Task<PagedResultDto<CourseResponseDto>> GetPagedAsync(
        PaginationQueryDto pagination,
        string? search,
        int? categoryId,
        bool publishedOnly)
    {
        pagination.Normalize();

        if (categoryId.HasValue && categoryId.Value <= 0)
            throw new ArgumentException("Invalid category ID.");

        var result = await _courseRepository.GetPagedAsync(
            pagination.PageNumber,
            pagination.PageSize,
            search,
            categoryId,
            publishedOnly);

        List<CourseResponseDto> items = result.Items
            .Select(MapToResponse)
            .ToList();

        return PagedResultDto<CourseResponseDto>.Create(
            items,
            pagination.PageNumber,
            pagination.PageSize,
            result.TotalCount);
    }

    public async Task<CourseResponseDto> CreateAsync(
        CourseCreateRequestDto request,
        int actorUserId)
    {
        ValidateCourseRequest(
            request.CourseCode,
            request.Title,
            request.CategoryId,
            request.Credits,
            request.DurationHours,
            request.DifficultyLevel);

        ValidateOptionalTextLengths(request.Description);
        if (actorUserId <= 0)
            throw new ArgumentException("Invalid creator user ID.");

        string courseCode = request.CourseCode.Trim();

        Course? existingCourse =
            await _courseRepository.GetByCourseCodeAsync(courseCode);

        if (existingCourse is not null)
            throw new ConflictException(
                "A course with this course code already exists.");

        bool categoryExists =
            await _courseRepository.CategoryExistsAsync(request.CategoryId);

        if (!categoryExists)
            throw new ConflictException(
                "The selected category does not exist or is inactive.");

        var course = new Course
        {
            CourseCode = courseCode,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            CategoryId = request.CategoryId,
            Credits = request.Credits,
            DurationHours = request.DurationHours,
            DifficultyLevel = request.DifficultyLevel.Trim(),
            CourseStatus = CourseStatuses.Draft,
            CreatedByUserId = actorUserId,
            CreatedAt = DateTime.UtcNow
        };

        await _courseRepository.AddAsync(course);
        await _courseRepository.SaveChangesAsync();

        Course? savedCourse =
            await _courseRepository.GetByIdAsync(course.CourseId, publishedOnly: false);

        if (savedCourse is null)
            throw new InvalidOperationException(
                "The course was created but could not be retrieved.");

        return MapToResponse(savedCourse);
    }

    public async Task<CourseResponseDto?> UpdateAsync(
        int courseId,
        CourseUpdateRequestDto request,
        int actorUserId)
    {
        if (courseId <= 0)
            throw new ArgumentException("Invalid course ID.");

        if (actorUserId <= 0)
            throw new ArgumentException("Invalid updater user ID.");

        ValidateCourseRequest(
            request.CourseCode,
            request.Title,
            request.CategoryId,
            request.Credits,
            request.DurationHours,
            request.DifficultyLevel);

        ValidateOptionalTextLengths(request.Description);
        Course? course = await _courseRepository.GetByIdAsync(courseId, publishedOnly: false);

        if (course is null)
            return null;

        // A Teacher may manage only courses they created. The role check in the
        // controller is not sufficient on its own because all Teachers share that role.
        if (course.CreatedByUserId != actorUserId)
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Course access denied",
                "You can only update courses that you created.");

        string courseCode = request.CourseCode.Trim();

        Course? existingCourse =
            await _courseRepository.GetByCourseCodeAsync(courseCode);

        if (existingCourse is not null &&
            existingCourse.CourseId != courseId)
        {
            throw new ConflictException(
                "Another course already uses this course code.");
        }

        bool categoryExists =
            await _courseRepository.CategoryExistsAsync(request.CategoryId);

        if (!categoryExists)
            throw new ConflictException(
                "The selected category does not exist or is inactive.");

        course.CourseCode = courseCode;
        course.Title = request.Title.Trim();
        course.Description = request.Description?.Trim();
        course.CategoryId = request.CategoryId;
        course.Credits = request.Credits;
        course.DurationHours = request.DurationHours;
        course.DifficultyLevel = request.DifficultyLevel.Trim();

        if (!string.IsNullOrWhiteSpace(request.CourseStatus))
        {
            string requestedStatus = request.CourseStatus.Trim();

            if (requestedStatus is not CourseStatuses.Draft and not CourseStatuses.Published)
                throw new ArgumentException("Course status must be Draft or Published.");

            if (requestedStatus == CourseStatuses.Published &&
                course.CourseStatus != CourseStatuses.Published)
            {
                course.PublishedAt = DateTime.UtcNow;
            }
            else if (requestedStatus == CourseStatuses.Draft)
            {
                course.PublishedAt = null;
            }

            course.CourseStatus = requestedStatus;
        }

        course.UpdatedByUserId = actorUserId;
        course.UpdatedAt = DateTime.UtcNow;

        await _courseRepository.SaveChangesAsync();

        Course? updatedCourse =
            await _courseRepository.GetByIdAsync(courseId, publishedOnly: false);

        return updatedCourse is null
            ? null
            : MapToResponse(updatedCourse);
    }

    private static void ValidateCourseRequest(
        string courseCode,
        string title,
        int categoryId,
        int credits,
        int durationHours,
        string difficultyLevel)
    {
        if (string.IsNullOrWhiteSpace(courseCode))
            throw new ArgumentException("Course code is required.");

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Course title is required.");

        if (categoryId <= 0)
            throw new ArgumentException("A valid category must be selected.");

        if (credits <= 0)
            throw new ArgumentException("Credits must be greater than zero.");

        if (durationHours <= 0)
            throw new ArgumentException(
                "Duration hours must be greater than zero.");

        if (string.IsNullOrWhiteSpace(difficultyLevel))
            throw new ArgumentException("Difficulty level is required.");

        if (courseCode.Trim().Length > 30)
            throw new ArgumentException("Course code cannot exceed 30 characters.");

        if (title.Trim().Length > 180)
            throw new ArgumentException("Course title cannot exceed 180 characters.");

        if (difficultyLevel.Trim().Length > 20)
            throw new ArgumentException("Difficulty level cannot exceed 20 characters.");
    }

    private static void ValidateOptionalTextLengths(string? description)
    {
        if (description?.Length > 2000)
            throw new ArgumentException("Course description cannot exceed 2000 characters.");
    }

    private static CourseResponseDto MapToResponse(Course course)
    {
        return new CourseResponseDto
        {
            CourseId = course.CourseId,
            CourseCode = course.CourseCode,
            CreatedByUserId = course.CreatedByUserId,
            Title = course.Title,
            Description = course.Description,
            CategoryId = course.CategoryId,
            CategoryName = course.Category.CategoryName,
            Credits = course.Credits,
            DurationHours = course.DurationHours,
            DifficultyLevel = course.DifficultyLevel,
            CourseStatus = course.CourseStatus,
            CreatedAt = course.CreatedAt,
            UpdatedAt = course.UpdatedAt,
            PublishedAt = course.PublishedAt
        };
    }
    public async Task<bool> DeleteAsync(int courseId, int actorUserId)
    {
        if (courseId <= 0)
            throw new ArgumentException("Invalid course ID.");

        if (actorUserId <= 0)
            throw new ArgumentException("Invalid actor user ID.");

        Course? course = await _courseRepository.GetByIdAsync(courseId, publishedOnly: false);

        if (course is null)
            return false;

        if (course.CreatedByUserId != actorUserId)
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "Course access denied",
                "You can only delete courses that you created.");

        _courseRepository.Delete(course);

        return await _courseRepository.SaveChangesAsync();
    }
}
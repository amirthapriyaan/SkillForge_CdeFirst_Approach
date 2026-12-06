
using SkillForge.Api.Models.DTOs.Common;
using SkillForge.Api.Models.DTOs.Courses;

namespace SkillForge.Api.Services.Interfaces;

public interface ICourseService
{
    Task<CourseResponseDto?> GetByIdAsync(int courseId, bool publishedOnly);

    Task<PagedResultDto<CourseResponseDto>> GetPagedAsync(
        PaginationQueryDto pagination,
        string? search,
        int? categoryId,
        bool publishedOnly);

    Task<CourseResponseDto> CreateAsync(
        CourseCreateRequestDto request,
        int actorUserId);

    Task<CourseResponseDto?> UpdateAsync(
        int courseId,
        CourseUpdateRequestDto request,
        int actorUserId);

    Task<bool> DeleteAsync(int courseId, int actorUserId);
}


using SkillForge.Api.Models.Entities;

namespace SkillForge.Api.Repositories.Interfaces;

public interface ICourseRepository
{
    Task<Course?> GetByIdAsync(int courseId, bool publishedOnly);

    Task<Course?> GetByCourseCodeAsync(string courseCode);

    Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search,
        int? categoryId,
        bool publishedOnly);

    Task AddAsync(Course course);

    void Delete(Course course);

    Task<bool> CategoryExistsAsync(int categoryId);

    Task<bool> SaveChangesAsync();
}

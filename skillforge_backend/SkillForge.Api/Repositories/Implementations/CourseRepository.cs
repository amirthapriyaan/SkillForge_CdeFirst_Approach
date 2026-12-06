
using SkillForge.Api.Data;
using SkillForge.Api.Constants;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Repositories.Implementations;

public sealed class CourseRepository : ICourseRepository
{
    private readonly SkillForgeDbContext _context;

    public CourseRepository(SkillForgeDbContext context)
    {
        _context = context;
    }

    public async Task<Course?> GetByIdAsync(int courseId, bool publishedOnly)
    {
        IQueryable<Course> query = _context.Courses
            .Include(c => c.Category);

        if (publishedOnly)
            query = query.Where(c => c.CourseStatus == CourseStatuses.Published);

        return await query.FirstOrDefaultAsync(c => c.CourseId == courseId);
    }

    public async Task<Course?> GetByCourseCodeAsync(string courseCode)
    {
        return await _context.Courses
            .FirstOrDefaultAsync(c => c.CourseCode == courseCode);
    }

    public async Task<(IReadOnlyList<Course> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? search,
        int? categoryId,
        bool publishedOnly)
    {
        IQueryable<Course> query = _context.Courses
            .AsNoTracking()
            .Include(c => c.Category);

        if (publishedOnly)
            query = query.Where(c => c.CourseStatus == CourseStatuses.Published);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string searchTerm = search.Trim();

            query = query.Where(c =>
                c.Title.Contains(searchTerm) ||
                c.CourseCode.Contains(searchTerm));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(c => c.CategoryId == categoryId.Value);
        }

        int totalCount = await query.CountAsync();

        List<Course> items = await query
            .OrderBy(c => c.CourseId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task AddAsync(Course course)
    {
        await _context.Courses.AddAsync(course);
    }

    public void Delete(Course course)
    {
        _context.Courses.Remove(course);
    }

    public async Task<bool> CategoryExistsAsync(int categoryId)
    {
        return await _context.Categories
            .AnyAsync(c => c.CategoryId == categoryId && c.IsActive);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }
}

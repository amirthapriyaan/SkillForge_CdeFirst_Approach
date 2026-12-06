
using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Repositories.Implementations;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly SkillForgeDbContext _context;

    public CategoryRepository(SkillForgeDbContext context)
    {
        _context = context;
    }

    public async Task<Category?> GetByIdAsync(int categoryId)
    {
        return await _context.Categories
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId);
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(bool activeOnly)
    {
        IQueryable<Category> query = _context.Categories.AsNoTracking();

        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        return await query
            .OrderBy(c => c.CategoryName)
            .ToListAsync();
    }

}

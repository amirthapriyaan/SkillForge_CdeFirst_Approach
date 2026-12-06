using SkillForge.Api.Models.Entities;

namespace SkillForge.Api.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int categoryId);

    Task<IReadOnlyList<Category>> GetAllAsync(bool activeOnly);
}

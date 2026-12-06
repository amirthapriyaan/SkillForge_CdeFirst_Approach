using SkillForge.Api.Models.DTOs.Categories;

namespace SkillForge.Api.Services.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponseDto>> GetAllAsync(bool activeOnly);

    Task<CategoryResponseDto?> GetByIdAsync(int categoryId);
}

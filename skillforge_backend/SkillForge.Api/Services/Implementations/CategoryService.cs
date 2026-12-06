
using SkillForge.Api.Models.DTOs.Categories;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Interfaces;

namespace SkillForge.Api.Services.Implementations;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IReadOnlyList<CategoryResponseDto>> GetAllAsync(
        bool activeOnly)
    {
        IReadOnlyList<Category> categories =
            await _categoryRepository.GetAllAsync(activeOnly);

        return categories.Select(MapToResponse).ToList();
    }

    public async Task<CategoryResponseDto?> GetByIdAsync(int categoryId)
    {
        if (categoryId <= 0)
            throw new ArgumentException("Invalid category ID.");

        Category? category =
            await _categoryRepository.GetByIdAsync(categoryId);

        return category is null ? null : MapToResponse(category);
    }

    private static CategoryResponseDto MapToResponse(Category category)
    {
        return new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt
        };
    }
}

using SkillForge.Api.Models.DTOs.Categories;
using SkillForge.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkillForge.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public sealed class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    // GET: api/categories
    [HttpGet]
    [Authorize(Roles = "Student,Teacher")]
    public async Task<IActionResult> GetAll()
    {
        IReadOnlyList<CategoryResponseDto> categories =
            await _categoryService.GetAllAsync(activeOnly: true);

        return Ok(categories);
    }

    // GET: api/categories/1
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Student,Teacher")]
    public async Task<IActionResult> GetById(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);

        if (category is null || !category.IsActive)
        {
            return NotFound(new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Category not found",
                Detail = "The requested category does not exist or is inactive."
            });
        }

        return Ok(category);
    }
}

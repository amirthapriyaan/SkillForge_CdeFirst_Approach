using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Implementations;
using Moq;
using Xunit;

namespace SkillForge.Api.Tests.Services;

public sealed class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _repository = new();
    private CategoryService CreateService() => new(_repository.Object);

    [Fact]
    public async Task GetByIdAsync_ThrowsForZeroId()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CreateService().GetByIdAsync(0));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCategory_WhenItExists()
    {
        _repository.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(new Category
        { CategoryId = 4, CategoryName = "Programming", Description = "Coding courses", IsActive = true });

        var result = await CreateService().GetByIdAsync(4);

        Assert.NotNull(result);
        Assert.Equal("Programming", result.CategoryName);
    }

    [Fact]
    public async Task GetAllAsync_MapsRepositoryResults()
    {
        _repository.Setup(r => r.GetAllAsync(true)).ReturnsAsync((IReadOnlyList<Category>)new[]
        { new Category { CategoryId = 1, CategoryName = "Programming", IsActive = true } });

        var result = await CreateService().GetAllAsync(true);

        Assert.Single(result);
        Assert.Equal("Programming", result[0].CategoryName);
    }
}

using Microsoft.EntityFrameworkCore;
using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;
using Xunit;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace SkillForge.Api.Tests.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

public sealed class SkillForgeDbContextModelTests
{
    private static SkillForgeDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SkillForgeDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=SkillForgeModelTests;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new SkillForgeDbContext(options);
    }

    [Fact]
    public void Model_SeedsExactlyThreeApplicationRoles()
    {
        using var context = CreateContext();

        var roles = context
            .GetService<IDesignTimeModel>()
            .Model
            .FindEntityType(typeof(Role))!
            .GetSeedData()
            .ToList();

        Assert.Equal(3, roles.Count);

        Assert.Contains(roles, role =>
            Equals(role[nameof(Role.RoleName)], "Admin"));

        Assert.Contains(roles, role =>
            Equals(role[nameof(Role.RoleName)], "Teacher"));

        Assert.Contains(roles, role =>
            Equals(role[nameof(Role.RoleName)], "Student"));
    }

    [Fact]
    public void User_EmailHasUniqueIndex()
    {
        using var context = CreateContext();
        var indexes = context.Model.FindEntityType(typeof(User))!.GetIndexes();

        Assert.Contains(indexes, index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(User.Email)));
    }

    [Fact]
    public void Course_CourseCodeHasUniqueIndexAndCategoryRelationship()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(Course))!;

        Assert.Contains(entity.GetIndexes(), index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(Course.CourseCode)));
        Assert.Contains(entity.GetForeignKeys(), foreignKey => foreignKey.Properties.Any(property => property.Name == nameof(Course.CategoryId)));
    }

    [Fact]
    public void TeacherProfile_UserRelationshipIsOneToOne()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(typeof(TeacherProfile))!;

        var relationship = Assert.Single(
            entity.GetForeignKeys(),
            foreignKey => foreignKey.Properties.Any(
                property => property.Name == nameof(TeacherProfile.UserId)));

        Assert.True(relationship.IsUnique);
    }
}

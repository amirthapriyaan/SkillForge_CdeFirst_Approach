using Microsoft.Extensions.Options;
using SkillForge.Api.Configuration;
using SkillForge.Api.Models.Entities;

namespace SkillForge.Api.Tests.Helpers;

internal static class TestData
{
    public static IOptions<JwtOptions> JwtOptions => Options.Create(new JwtOptions
    {
        Issuer = "SkillForge.Api.Tests",
        Audience = "SkillForge.Api.Tests.Client",
        SigningKey = "TestSigningKey-Must-Be-At-Least-32-Bytes-Long!",
        AccessTokenMinutes = 30
    });

    public static Role AdminRole() => new() { RoleId = 1, RoleName = "Admin" };
    public static Role StudentRole() => new() { RoleId = 2, RoleName = "Student" };
    public static Role TeacherRole() => new() { RoleId = 3, RoleName = "Teacher" };

    public static User ActiveStudent() => new()
    {
        UserId = 20, FullName = "Test Student", DateOfBirth = new DateOnly(2003, 5, 10),
        Email = "test.student@skillforge.edu.com", RoleId = 2, Role = StudentRole(),
        AccountStatus = "Active", CreatedAt = DateTime.UtcNow
    };

    public static Course Course(int id = 10) => new()
    {
        CourseId = id, CourseCode = "CS101", Title = "Introduction to C#",
        Description = "Fundamentals", CategoryId = 1, Credits = 3, DurationHours = 40,
        DifficultyLevel = "Beginner", CourseStatus = "Draft", CreatedByUserId = 7,
        CreatedAt = DateTime.UtcNow, Category = new Category
        { CategoryId = 1, CategoryName = "Programming", IsActive = true, CreatedAt = DateTime.UtcNow }
    };

}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;

namespace SkillForge.Api.Tests.Integration;

/// <summary>
/// Boots the real ASP.NET Core application pipeline with an isolated EF Core
/// InMemory database. Authentication and authorization middleware are not mocked.
/// </summary>
public sealed class SkillForgeApiFactory : WebApplicationFactory<Program>
{
    public const string TestIssuer = "SkillForge.IntegrationTests";
    public const string TestAudience = "SkillForge.IntegrationTests.Client";
    public const string TestSigningKey = "SkillForge-Integration-Test-Key-At-Least-32-Bytes!";
    private readonly string _databaseName = $"SkillForgeApiTests_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=(localdb)\\mssqllocaldb;Database=NotUsedByIntegrationTests;Trusted_Connection=True;",
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:AccessTokenMinutes"] = "30",
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<SkillForgeDbContext>();
            services.RemoveAll<DbContextOptions<SkillForgeDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SkillForgeDbContext>>();
            services.AddDbContext<SkillForgeDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }

    public async Task EnsureSeededAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SkillForgeDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (!await db.Users.AnyAsync(user => user.Email == "student.integration@skillforge.test"))
        {
            var studentRole = await db.Roles.SingleAsync(role => role.RoleName == "Student");
            db.Users.Add(new User
            {
                UserId = 90210,
                FullName = "Integration Test Student",
                DateOfBirth = new DateOnly(2004, 1, 15),
                Email = "student.integration@skillforge.test",
                PasswordHash = "NotUsedForBearerTokenTests",
                RoleId = studentRole.RoleId,
                Role = studentRole,
                AccountStatus = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = Array.Empty<byte>()
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync(user => user.Email == "teacher.integration@skillforge.test"))
        {
            var teacherRole = await db.Roles.SingleAsync(role => role.RoleName == "Teacher");
            var teacher = new User
            {
                UserId = 90211,
                FullName = "Integration Test Teacher",
                DateOfBirth = new DateOnly(1985, 5, 20),
                Email = "teacher.integration@skillforge.test",
                PasswordHash = "NotUsedForBearerTokenTests",
                RoleId = teacherRole.RoleId,
                Role = teacherRole,
                AccountStatus = "Active",
                CreatedAt = DateTime.UtcNow,
                RowVersion = Array.Empty<byte>()
            };
            teacher.TeacherProfile = new TeacherProfile
            {
                TeacherProfileId = 90211,
                UserId = 90211,
                Department = "Computer Science",
                HighestQualification = "MSc",
                Specialization = "Databases",
                YearsOfExperience = 8,
                ApprovalStatus = "Approved",
                SubmittedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                RowVersion = Array.Empty<byte>()
            };
            db.Users.Add(teacher);
            await db.SaveChangesAsync();
        }
    }

    public static string CreateStudentToken() =>
        CreateToken("90210", "Integration Test Student", "Student");

    public static string CreateTeacherToken() =>
        CreateToken("90211", "Integration Test Teacher", "Teacher");

    private static string CreateToken(string userId, string name, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Role, role)
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

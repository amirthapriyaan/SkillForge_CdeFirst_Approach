using SkillForge.Api.Constants;
using SkillForge.Api.Exceptions;
using SkillForge.Api.Models.DTOs.Auth;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Implementations;
using SkillForge.Api.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;

namespace SkillForge.Api.Tests.Services;

public sealed class AuthServiceTests
{
    private readonly Mock<IIdentityRepository> _repository = new();
    private readonly PasswordHasher<User> _hasher = new();
    private AuthService CreateService() => new(_repository.Object, _hasher, TestData.JwtOptions);

    [Fact]
    public async Task RegisterAsync_CreatesActiveStudent_AndHashesPassword()
    {
        var role = TestData.StudentRole();
        _repository.Setup(r => r.GetUserByEmailAsync("new.student@skillforge.edu.com")).ReturnsAsync((User?)null);
        _repository.Setup(r => r.GetRoleByNameAsync("Student")).ReturnsAsync(role);
        User? saved = null;
        _repository.Setup(r => r.AddUserAsync(It.IsAny<User>()))
            .Callback<User>(user => { user.UserId = 101; saved = user; })
            .Returns(Task.CompletedTask);
        var request = new RegisterRequestDto
        {
            FullName = "New Student", DateOfBirth = new DateOnly(2004, 4, 12),
            Email = "new.student@skillforge.edu.com", Password = "StudentPass123!", Designation = "Student"
        };

        var result = await CreateService().RegisterAsync(request);

        Assert.Equal(101, result.UserId);
        Assert.Equal("new.student@skillforge.edu.com", result.Email);
        Assert.Equal(AccountStatuses.Active, result.AccountStatus);
        Assert.NotNull(saved);
        Assert.NotEqual(request.Password, saved!.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(saved, saved.PasswordHash, request.Password));
    }

    [Fact]
    public async Task RegisterAsync_RejectsEmailOutsideSkillForgeStudentConvention()
    {
        var request = new RegisterRequestDto
        { FullName = "Student", DateOfBirth = new DateOnly(2004, 1, 1), Email = "student@gmail.com", Password = "StudentPass123!", Designation = "Student" };

        var exception = await Assert.ThrowsAsync<ApiException>(() => CreateService().RegisterAsync(request));

        Assert.Equal(400, exception.StatusCode);
        _repository.Verify(r => r.AddUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateEmail()
    {
        _repository.Setup(r => r.GetUserByEmailAsync("existing.student@skillforge.edu.com"))
            .ReturnsAsync(TestData.ActiveStudent());
        var request = new RegisterRequestDto
        { FullName = "Student", DateOfBirth = new DateOnly(2004, 1, 1), Email = "existing.student@skillforge.edu.com", Password = "StudentPass123!", Designation = "Student" };

        var exception = await Assert.ThrowsAsync<ApiException>(() => CreateService().RegisterAsync(request));

        Assert.Equal(409, exception.StatusCode);
    }


    [Fact]
    public async Task RegisterAsync_CreatesPendingTeacherWithEduComAddress()
    {
        var role = TestData.TeacherRole();
        _repository.Setup(r => r.GetUserByEmailAsync("suresh.iyer.teacher@skillforge.edu.com"))
            .ReturnsAsync((User?)null);
        _repository.Setup(r => r.GetRoleByNameAsync("Teacher")).ReturnsAsync(role);
        User? saved = null;
        _repository.Setup(r => r.AddUserAsync(It.IsAny<User>()))
            .Callback<User>(user => { user.UserId = 202; saved = user; })
            .Returns(Task.CompletedTask);

        var request = new RegisterRequestDto
        {
            FullName = "Dr. Suresh Iyer",
            DateOfBirth = new DateOnly(1979, 5, 18),
            Email = "suresh.iyer.teacher@skillforge.edu.com",
            Password = "Teacher@2026",
            Designation = "Teacher",
            Department = "Computer Science and Engineering",
            HighestQualification = "Ph.D. Computer Science",
            Specialization = "Distributed Systems",
            YearsOfExperience = 18
        };

        var result = await CreateService().RegisterAsync(request);

        Assert.Equal("suresh.iyer.teacher@skillforge.edu.com", result.Email);
        Assert.Equal(AccountStatuses.PendingApproval, result.AccountStatus);
        Assert.NotNull(saved);
        Assert.NotEqual(request.Password, saved!.PasswordHash);
        Assert.Equal(TeacherApprovalStatuses.Pending, saved.TeacherProfile!.ApprovalStatus);
        Assert.Equal(PasswordVerificationResult.Success,
            _hasher.VerifyHashedPassword(saved, saved.PasswordHash, request.Password));
    }

    [Fact]
    public async Task RegisterAsync_RejectsTeacherEmailOutsideSkillForgeConvention()
    {
        var request = new RegisterRequestDto
        {
            FullName = "Teacher",
            DateOfBirth = new DateOnly(1985, 1, 1),
            Email = "teacher@outlook.com",
            Password = "Teacher@2026",
            Designation = "Teacher",
            Department = "Computer Science",
            HighestQualification = "M.Tech",
            Specialization = "Software Engineering",
            YearsOfExperience = 10
        };

        var exception = await Assert.ThrowsAsync<ApiException>(
            () => CreateService().RegisterAsync(request));

        Assert.Equal(400, exception.StatusCode);
        _repository.Verify(r => r.AddUserAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_ReturnsJwtForValidActiveStudent()
    {
        var user = TestData.ActiveStudent();
        user.PasswordHash = _hasher.HashPassword(user, "StudentPass123!");
        _repository.Setup(r => r.GetUserByEmailAsync(user.Email)).ReturnsAsync(user);
        _repository.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var result = await CreateService().LoginAsync(new LoginRequestDto
        { Email = user.Email, Password = "StudentPass123!" });

        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.Equal("Bearer", result.TokenType);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Contains(token.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == RoleNames.Student);
        Assert.NotNull(user.LastLoginAt);
    }

    [Fact]
    public async Task LoginAsync_RejectsInvalidPasswordWith401()
    {
        var user = TestData.ActiveStudent();
        user.PasswordHash = _hasher.HashPassword(user, "CorrectPassword123!");
        _repository.Setup(r => r.GetUserByEmailAsync(user.Email)).ReturnsAsync(user);

        var exception = await Assert.ThrowsAsync<ApiException>(() => CreateService().LoginAsync(new LoginRequestDto
        { Email = user.Email, Password = "WrongPassword123!" }));

        Assert.Equal(401, exception.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_BlocksPendingTeacherWith403()
    {
        var role = TestData.TeacherRole();
        var user = new User
        { UserId = 30, FullName = "Pending Teacher", DateOfBirth = new DateOnly(1985, 1, 1),
          Email = "pending@faculty.demo.edu", RoleId = role.RoleId, Role = role,
          AccountStatus = AccountStatuses.PendingApproval, TeacherProfile = new TeacherProfile { ApprovalStatus = TeacherApprovalStatuses.Pending } };
        user.PasswordHash = _hasher.HashPassword(user, "TeacherPass123!");
        _repository.Setup(r => r.GetUserByEmailAsync(user.Email)).ReturnsAsync(user);

        var exception = await Assert.ThrowsAsync<ApiException>(() => CreateService().LoginAsync(new LoginRequestDto
        { Email = user.Email, Password = "TeacherPass123!" }));

        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUserAsync_RejectsInvalidUserId()
    {
        var exception = await Assert.ThrowsAsync<ApiException>(() => CreateService().GetCurrentUserAsync(0));
        Assert.Equal(401, exception.StatusCode);
    }
}

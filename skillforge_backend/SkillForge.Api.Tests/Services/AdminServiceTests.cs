using SkillForge.Api.Constants;
using SkillForge.Api.Exceptions;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Implementations;
using Moq;
using Xunit;

namespace SkillForge.Api.Tests.Services;

public sealed class AdminServiceTests
{
    private readonly Mock<IIdentityRepository> _repository = new();
    private AdminService CreateService() => new(_repository.Object);

    [Fact]
    public async Task ReviewTeacherAsync_RejectsSelfReview()
    {
        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            CreateService().ReviewTeacherAsync(5, 5, true, null));

        Assert.Equal(403, exception.StatusCode);
        _repository.Verify(r => r.GetUserByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ReviewTeacherAsync_RejectsNonAdminReviewer()
    {
        _repository.Setup(r => r.GetUserByIdAsync(1)).ReturnsAsync(new User
        { UserId = 1, AccountStatus = AccountStatuses.Active, Role = new Role { RoleName = RoleNames.Student } });

        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            CreateService().ReviewTeacherAsync(5, 1, true, null));

        Assert.Equal(403, exception.StatusCode);
    }

    [Fact]
    public async Task ReviewTeacherAsync_ApprovesPendingTeacherAndSavesHistory()
    {
        var admin = new User { UserId = 1, AccountStatus = AccountStatuses.Active, Role = new Role { RoleName = RoleNames.Admin } };
        var teacherUser = new User { UserId = 5, AccountStatus = AccountStatuses.PendingApproval, Role = new Role { RoleName = RoleNames.Teacher } };
        var profile = new TeacherProfile { UserId = 5, ApprovalStatus = TeacherApprovalStatuses.Pending, User = teacherUser };
        _repository.Setup(r => r.GetUserByIdAsync(1)).ReturnsAsync(admin);
        _repository.Setup(r => r.GetTeacherProfileForReviewAsync(5)).ReturnsAsync(profile);
        TeacherApprovalHistory? savedHistory = null;
        _repository.Setup(r => r.SaveTeacherReviewAsync(teacherUser, profile, It.IsAny<TeacherApprovalHistory>()))
            .Callback<User, TeacherProfile, TeacherApprovalHistory>((_, _, history) => savedHistory = history)
            .Returns(Task.CompletedTask);

        await CreateService().ReviewTeacherAsync(5, 1, true, "  Verified documents  ");

        Assert.Equal(TeacherApprovalStatuses.Approved, profile.ApprovalStatus);
        Assert.Equal(AccountStatuses.Active, teacherUser.AccountStatus);
        Assert.NotNull(savedHistory);
        Assert.Equal("Verified documents", savedHistory!.ReviewNotes);
        Assert.Equal(TeacherApprovalStatuses.Approved, savedHistory.NewStatus);
    }
    [Fact]
    public async Task ReviewTeacherAsync_RejectsPendingTeacherAndDisablesAccount()
    {
        var admin = new User { UserId = 1, AccountStatus = AccountStatuses.Active, Role = new Role { RoleName = RoleNames.Admin } };
        var teacherUser = new User { UserId = 6, AccountStatus = AccountStatuses.PendingApproval, Role = new Role { RoleName = RoleNames.Teacher } };
        var profile = new TeacherProfile { UserId = 6, ApprovalStatus = TeacherApprovalStatuses.Pending, User = teacherUser };
        _repository.Setup(r => r.GetUserByIdAsync(1)).ReturnsAsync(admin);
        _repository.Setup(r => r.GetTeacherProfileForReviewAsync(6)).ReturnsAsync(profile);

        await CreateService().ReviewTeacherAsync(6, 1, false, "Insufficient qualification details");

        Assert.Equal(TeacherApprovalStatuses.Rejected, profile.ApprovalStatus);
        Assert.Equal(AccountStatuses.Disabled, teacherUser.AccountStatus);
        _repository.Verify(r => r.SaveTeacherReviewAsync(teacherUser, profile, It.Is<TeacherApprovalHistory>(history => history.NewStatus == TeacherApprovalStatuses.Rejected)), Times.Once);
    }

    [Fact]
    public async Task ReviewTeacherAsync_RejectsReviewNotesLongerThanDatabaseLimit()
    {
        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            CreateService().ReviewTeacherAsync(6, 1, false, new string('x', 1001)));

        Assert.Equal(400, exception.StatusCode);
        _repository.Verify(r => r.GetUserByIdAsync(It.IsAny<int>()), Times.Never);
    }

}


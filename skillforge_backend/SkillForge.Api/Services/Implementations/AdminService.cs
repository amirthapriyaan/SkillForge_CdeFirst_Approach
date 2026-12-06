using SkillForge.Api.Constants;
using SkillForge.Api.Exceptions;
using SkillForge.Api.Models.DTOs.Admin;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using SkillForge.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Services.Implementations;

public sealed class AdminService : IAdminService
{
    private readonly IIdentityRepository _repository;

    public AdminService(IIdentityRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<PendingTeacherResponseDto>> GetPendingTeachersAsync()
    {
        IReadOnlyList<TeacherProfile> profiles =
            await _repository.GetPendingTeachersAsync();

        return profiles.Select(profile => new PendingTeacherResponseDto
        {
            UserId = profile.UserId,
            FullName = profile.User.FullName,
            DateOfBirth = profile.User.DateOfBirth,
            Email = profile.User.Email,
            PhoneNumber = profile.User.PhoneNumber,
            Department = profile.Department,
            AcademicTitle = profile.AcademicTitle,
            HighestQualification = profile.HighestQualification,
            Specialization = profile.Specialization,
            YearsOfExperience = profile.YearsOfExperience,
            CurrentInstitution = profile.CurrentInstitution,
            ProfessionalSummary = profile.ProfessionalSummary,
            SubmittedAt = profile.SubmittedAt
        }).ToList();
    }

    public async Task ReviewTeacherAsync(
        int teacherUserId,
        int adminUserId,
        bool approve,
        string? reviewNotes)
    {
        if (teacherUserId <= 0 || adminUserId <= 0)
            throw new ApiException(400, "Invalid request", "Teacher and Admin identifiers must be valid.");

        if (reviewNotes?.Length > 1000)
        {
            throw new ApiException(400, "Invalid review notes", "Review notes cannot exceed 1000 characters.");
        }

        if (teacherUserId == adminUserId)
        {
            throw new ApiException(
                403,
                "Self-approval is not allowed",
                "An Admin cannot approve or reject their own Teacher application.");
        }

        User? adminUser = await _repository.GetUserByIdAsync(adminUserId);

        if (adminUser is null ||
            adminUser.AccountStatus != AccountStatuses.Active ||
            adminUser.Role.RoleName != RoleNames.Admin)
        {
            throw new ApiException(
                403,
                "Admin authorization failed",
                "The reviewing account is not an active Admin.");
        }

        TeacherProfile? profile =
            await _repository.GetTeacherProfileForReviewAsync(teacherUserId);

        if (profile is null || profile.User.Role.RoleName != RoleNames.Teacher)
        {
            throw new ApiException(
                404,
                "Teacher application not found",
                "No Teacher application exists for the supplied user identifier.");
        }

        if (profile.ApprovalStatus != TeacherApprovalStatuses.Pending ||
            profile.User.AccountStatus != AccountStatuses.PendingApproval)
        {
            throw new ApiException(
                409,
                "Application already reviewed",
                "Only pending Teacher applications can be approved or rejected.");
        }

        string newApprovalStatus = approve
            ? TeacherApprovalStatuses.Approved
            : TeacherApprovalStatuses.Rejected;

        string newAccountStatus = approve
            ? AccountStatuses.Active
            : AccountStatuses.Disabled;

        profile.ApprovalStatus = newApprovalStatus;
        profile.User.AccountStatus = newAccountStatus;

        var history = new TeacherApprovalHistory
        {
            TeacherUserId = teacherUserId,
            ReviewedByAdminUserId = adminUserId,
            PreviousStatus = TeacherApprovalStatuses.Pending,
            NewStatus = newApprovalStatus,
            ReviewNotes = string.IsNullOrWhiteSpace(reviewNotes)
                ? null
                : reviewNotes.Trim(),
            ReviewedAt = DateTime.UtcNow
        };

        try
        {
            await _repository.SaveTeacherReviewAsync(
                profile.User,
                profile,
                history);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApiException(
                409,
                "Application update conflict",
                "This application was modified by another request. Reload the pending list and try again.");
        }
    }
}

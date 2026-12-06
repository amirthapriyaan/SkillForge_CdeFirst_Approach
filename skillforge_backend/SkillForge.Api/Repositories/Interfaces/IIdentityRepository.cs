using SkillForge.Api.Models.Entities;

namespace SkillForge.Api.Repositories.Interfaces;

public interface IIdentityRepository
{
    Task<User?> GetUserByEmailAsync(string email);
    Task<User?> GetUserByIdAsync(int userId);
    Task<Role?> GetRoleByNameAsync(string roleName);
    Task AddUserAsync(User user);
    Task SaveChangesAsync();

    Task<IReadOnlyList<TeacherProfile>> GetPendingTeachersAsync();
    Task<TeacherProfile?> GetTeacherProfileForReviewAsync(int teacherUserId);
    Task SaveTeacherReviewAsync(
        User teacherUser,
        TeacherProfile teacherProfile,
        TeacherApprovalHistory history);
}

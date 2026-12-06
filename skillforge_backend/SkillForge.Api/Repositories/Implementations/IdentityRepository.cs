using SkillForge.Api.Data;
using SkillForge.Api.Models.Entities;
using SkillForge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace SkillForge.Api.Repositories.Implementations;

public sealed class IdentityRepository : IIdentityRepository
{
    private readonly SkillForgeDbContext _context;

    public IdentityRepository(SkillForgeDbContext context)
    {
        _context = context;
    }

    public Task<User?> GetUserByEmailAsync(string email)
    {
        return _context.Users
            .Include(user => user.Role)
            .Include(user => user.StudentProfile)
            .Include(user => user.TeacherProfile)
            .FirstOrDefaultAsync(user => user.Email == email);
    }

    public Task<User?> GetUserByIdAsync(int userId)
    {
        return _context.Users
            .Include(user => user.Role)
            .Include(user => user.StudentProfile)
            .Include(user => user.TeacherProfile)
            .FirstOrDefaultAsync(user => user.UserId == userId);
    }

    public Task<Role?> GetRoleByNameAsync(string roleName)
    {
        return _context.Roles
            .FirstOrDefaultAsync(role => role.RoleName == roleName);
    }

    public async Task AddUserAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<TeacherProfile>> GetPendingTeachersAsync()
    {
        return await _context.TeacherProfiles
            .AsNoTracking()
            .Include(profile => profile.User)
            .Where(profile => profile.ApprovalStatus == "Pending" &&
                profile.User.AccountStatus == "PendingApproval")
            .OrderBy(profile => profile.SubmittedAt)
            .ToListAsync();
    }

    public Task<TeacherProfile?> GetTeacherProfileForReviewAsync(int teacherUserId)
    {
        return _context.TeacherProfiles
            .Include(profile => profile.User)
            .ThenInclude(user => user.Role)
            .FirstOrDefaultAsync(profile => profile.UserId == teacherUserId);
    }

    public async Task SaveTeacherReviewAsync(
        User teacherUser,
        TeacherProfile teacherProfile,
        TeacherApprovalHistory history)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        teacherUser.UpdatedAt = DateTime.UtcNow;
        teacherProfile.UpdatedAt = DateTime.UtcNow;

        await _context.TeacherApprovalHistories.AddAsync(history);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
    }
}

using SkillForge.Api.Models.DTOs.Admin;

namespace SkillForge.Api.Services.Interfaces;

public interface IAdminService
{
    Task<IReadOnlyList<PendingTeacherResponseDto>> GetPendingTeachersAsync();
    Task ReviewTeacherAsync(
        int teacherUserId,
        int adminUserId,
        bool approve,
        string? reviewNotes);
}

using System.ComponentModel.DataAnnotations;

namespace SkillForge.Api.Models.DTOs.Admin;

public sealed class TeacherReviewRequestDto
{
    [StringLength(1000)]
    public string? ReviewNotes { get; set; }
}

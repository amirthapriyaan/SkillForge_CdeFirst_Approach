using System.ComponentModel.DataAnnotations;

namespace SkillForge.Api.Models.DTOs.Courses;

public sealed class CourseUpdateRequestDto
{
    [Required, StringLength(30)]
    public string CourseCode { get; set; } = string.Empty;

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Range(1, byte.MaxValue)]
    public byte Credits { get; set; }

    [Range(1, short.MaxValue)]
    public short DurationHours { get; set; }

    [Required, StringLength(20)]
    public string DifficultyLevel { get; set; } = string.Empty;

    // Optional: omit to retain the current status; use Draft or Published to change it.
    [RegularExpression("^(Draft|Published)$", ErrorMessage = "Course status must be Draft or Published.")]
    public string? CourseStatus { get; set; }
}

namespace SkillForge.Api.Models.DTOs.Courses;

public sealed class CourseResponseDto
{
    public int CourseId { get; set; }

    public string CourseCode { get; set; } = string.Empty;

    public int CreatedByUserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public byte Credits { get; set; }

    public short DurationHours { get; set; }

    public string DifficultyLevel { get; set; } = string.Empty;

    public string CourseStatus { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? PublishedAt { get; set; }
}
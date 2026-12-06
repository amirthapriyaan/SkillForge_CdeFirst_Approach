using System;
using System.Collections.Generic;

namespace SkillForge.Api.Models.Entities;

public partial class TeacherApprovalHistory
{
    public long ApprovalHistoryId { get; set; }

    public int TeacherUserId { get; set; }

    public int ReviewedByAdminUserId { get; set; }

    public string PreviousStatus { get; set; } = null!;

    public string NewStatus { get; set; } = null!;

    public string? ReviewNotes { get; set; }

    public DateTime ReviewedAt { get; set; }

    public virtual User ReviewedByAdminUser { get; set; } = null!;

    public virtual User TeacherUser { get; set; } = null!;
}

using System;
using System.Collections.Generic;

namespace SkillForge.Api.Models.Entities;

public partial class StudentProfile
{
    public int StudentProfileId { get; set; }

    public int UserId { get; set; }

    public string StudentRegistrationNo { get; set; } = null!;

    public string InstitutionName { get; set; } = null!;

    public string Department { get; set; } = null!;

    public string ProgramName { get; set; } = null!;

    public byte CurrentYear { get; set; }

    public DateOnly AdmissionDate { get; set; }

    public DateOnly? ExpectedGraduationDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

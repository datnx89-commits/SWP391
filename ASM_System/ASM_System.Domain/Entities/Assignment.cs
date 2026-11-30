using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class Assignment
{
    public long AssignmentId { get; set; }

    public long ClassId { get; set; }

    public long TemplateId { get; set; }

    public long PublishedByTeacherId { get; set; }

    public DateTime OpenAt { get; set; }

    public DateTime DueAt { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AssignmentGroup> AssignmentGroups { get; set; } = new List<AssignmentGroup>();

    public virtual Class Class { get; set; } = null!;

    public virtual User PublishedByTeacher { get; set; } = null!;

    public virtual AssignmentTemplate Template { get; set; } = null!;
}

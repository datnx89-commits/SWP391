using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class Task
{
    public long TaskId { get; set; }

    public long AssignmentId { get; set; }

    public long GroupId { get; set; }

    public long AssignerId { get; set; }

    public long AssigneeId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string TaskStatus { get; set; } = null!;

    public DateTime? DueAt { get; set; }

    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User Assignee { get; set; } = null!;

    public virtual User Assigner { get; set; } = null!;

    public virtual AssignmentGroup AssignmentGroup { get; set; } = null!;

    public virtual ICollection<TimeLog> TimeLogs { get; set; } = new List<TimeLog>();
}

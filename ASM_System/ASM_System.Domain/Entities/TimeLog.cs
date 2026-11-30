using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class TimeLog
{
    public long TimeLogId { get; set; }

    public long TaskId { get; set; }

    public long UserId { get; set; }

    public DateOnly WorkDate { get; set; }

    public int DurationMinutes { get; set; }

    public string Note { get; set; } = null!;

    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Task Task { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

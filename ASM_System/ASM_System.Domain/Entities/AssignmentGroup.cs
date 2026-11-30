using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class AssignmentGroup
{
    public long AssignmentId { get; set; }

    public long GroupId { get; set; }

    public int SubmissionVersionNo { get; set; }

    public string? FileStorageKey { get; set; }

    public string? OriginalFileName { get; set; }

    public string TextNote { get; set; } = null!;

    public DateTime? SubmittedAt { get; set; }

    public decimal? FinalScore { get; set; }

    public string FinalFeedback { get; set; } = null!;

    public long? GradedByTeacherId { get; set; }

    public DateTime? GradedAt { get; set; }

    public virtual Assignment Assignment { get; set; } = null!;

    public virtual User? GradedByTeacher { get; set; }

    public virtual Group Group { get; set; } = null!;

    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();

    public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();
}

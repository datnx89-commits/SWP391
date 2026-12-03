using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class Vote
{
    public long VoteId { get; set; }

    public long StudentId { get; set; }

    public long AssignmentId { get; set; }

    public long GroupId { get; set; }

    public long TargetStudentId { get; set; }

    public byte Stars { get; set; }

    public string VoteComment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual AssignmentGroup AssignmentGroup { get; set; } = null!;

    public virtual GroupMember GroupMember { get; set; } = null!;

    public virtual GroupMember TargetGroupMember { get; set; } = null!;
}

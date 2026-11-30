using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class GroupMember
{
    public long GroupId { get; set; }

    public long StudentId { get; set; }

    public long AddedByTeacherId { get; set; }

    public DateTime AddedAt { get; set; }

    public virtual User AddedByTeacher { get; set; } = null!;

    public virtual Group Group { get; set; } = null!;

    public virtual User Student { get; set; } = null!;

    public virtual ICollection<Vote> Votes { get; set; } = new List<Vote>();
}

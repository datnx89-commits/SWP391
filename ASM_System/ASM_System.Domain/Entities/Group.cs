using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class Group
{
    public long GroupId { get; set; }

    public long ClassId { get; set; }

    public string GroupName { get; set; } = null!;

    public long CreatedByTeacherId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<AssignmentGroup> AssignmentGroups { get; set; } = new List<AssignmentGroup>();

    public virtual Class Class { get; set; } = null!;

    public virtual User CreatedByTeacher { get; set; } = null!;

    public virtual ICollection<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();
}

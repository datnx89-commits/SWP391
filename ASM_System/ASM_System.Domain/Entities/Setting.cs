using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class Setting
{
    public long SettingId { get; set; }

    public string SettingKey { get; set; } = null!;

    public string SettingValue { get; set; } = null!;

    public string ValueType { get; set; } = null!;

    public string Description { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AssignmentTemplate> AssignmentTemplates { get; set; } = new List<AssignmentTemplate>();

    public virtual ICollection<Class> ClassSemesters { get; set; } = new List<Class>();

    public virtual ICollection<Class> ClassSubjects { get; set; } = new List<Class>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class UserRole
{
    public long UserId { get; set; }

    public long RoleId { get; set; }

    public DateTime AssignedAt { get; set; }

    public virtual Setting Role { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

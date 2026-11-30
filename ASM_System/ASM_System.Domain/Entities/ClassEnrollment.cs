using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class ClassEnrollment
{
    public long ClassId { get; set; }

    public long StudentId { get; set; }

    public DateTime EnrolledAt { get; set; }

    public string EnrollmentStatus { get; set; } = null!;

    public virtual Class Class { get; set; } = null!;

    public virtual User Student { get; set; } = null!;
}

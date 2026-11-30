using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class Class
{
    public long ClassId { get; set; }

    public string ClassCode { get; set; } = null!;

    public long SubjectId { get; set; }

    public long SemesterId { get; set; }

    public long TeacherId { get; set; }

    public int MaxStudents { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();

    public virtual ICollection<ClassEnrollment> ClassEnrollments { get; set; } = new List<ClassEnrollment>();

    public virtual ICollection<Group> Groups { get; set; } = new List<Group>();

    public virtual Setting Semester { get; set; } = null!;

    public virtual Setting Subject { get; set; } = null!;

    public virtual User Teacher { get; set; } = null!;
}

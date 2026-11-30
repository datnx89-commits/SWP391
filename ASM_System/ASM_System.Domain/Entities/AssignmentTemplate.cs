using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class AssignmentTemplate
{
    public long TemplateId { get; set; }

    public long SubjectId { get; set; }

    public long CreatedBySubjectManagerId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public decimal Weight { get; set; }

    public string SubmissionType { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();

    public virtual User CreatedBySubjectManager { get; set; } = null!;

    public virtual Setting Subject { get; set; } = null!;
}

using System;
using System.Collections.Generic;

namespace ASM_System.Domain.Entities;

public partial class User
{
    public long UserId { get; set; }

    public string Username { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? PendingEmail { get; set; }

    public string PasswordHash { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string? Phone { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? AvatarUrl { get; set; }

    public string? Address { get; set; }

    public string? Bio { get; set; }

    public string AccountStatus { get; set; } = null!;

    public string? Token { get; set; }

    public DateTime? TokenExpiresAt { get; set; }

    public DateTime? EmailVerifiedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AssignmentGroup> AssignmentGroups { get; set; } = new List<AssignmentGroup>();

    public virtual ICollection<AssignmentTemplate> AssignmentTemplates { get; set; } = new List<AssignmentTemplate>();

    public virtual ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();

    public virtual ICollection<ClassEnrollment> ClassEnrollments { get; set; } = new List<ClassEnrollment>();

    public virtual ICollection<Class> Classes { get; set; } = new List<Class>();

    public virtual ICollection<GroupMember> GroupMemberAddedByTeachers { get; set; } = new List<GroupMember>();

    public virtual ICollection<GroupMember> GroupMemberStudents { get; set; } = new List<GroupMember>();

    public virtual ICollection<Group> Groups { get; set; } = new List<Group>();

    public virtual ICollection<Task> TaskAssignees { get; set; } = new List<Task>();

    public virtual ICollection<Task> TaskAssigners { get; set; } = new List<Task>();

    public virtual ICollection<TimeLog> TimeLogs { get; set; } = new List<TimeLog>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

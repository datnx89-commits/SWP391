using System;
using System.Collections.Generic;
using ASM_System.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Task = ASM_System.Domain.Entities.Task;

namespace ASM_System.Infrastructure.DbContext;

public partial class AppDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Assignment> Assignments { get; set; }

    public virtual DbSet<AssignmentGroup> AssignmentGroups { get; set; }

    public virtual DbSet<AssignmentTemplate> AssignmentTemplates { get; set; }

    public virtual DbSet<Class> Classes { get; set; }

    public virtual DbSet<ClassEnrollment> ClassEnrollments { get; set; }

    public virtual DbSet<Group> Groups { get; set; }

    public virtual DbSet<GroupMember> GroupMembers { get; set; }

    public virtual DbSet<Setting> Settings { get; set; }

    public virtual DbSet<Task> Tasks { get; set; }

    public virtual DbSet<TimeLog> TimeLogs { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserRole> UserRoles { get; set; }

    public virtual DbSet<Vote> Votes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assignment>(entity =>
        {
            entity.HasIndex(e => new { e.ClassId, e.TemplateId }, "UQ_Assignments_class_template").IsUnique();

            entity.Property(e => e.AssignmentId).HasColumnName("assignment_id");
            entity.Property(e => e.ClassId).HasColumnName("class_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Assignments_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.DueAt)
                .HasPrecision(0)
                .HasColumnName("due_at");
            entity.Property(e => e.OpenAt)
                .HasPrecision(0)
                .HasColumnName("open_at");
            entity.Property(e => e.PublishedByTeacherId).HasColumnName("published_by_teacher_id");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("DRAFT", "DF_Assignments_status")
                .HasColumnName("status");
            entity.Property(e => e.TemplateId).HasColumnName("template_id");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Assignments_updated_at")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Class).WithMany(p => p.Assignments)
                .HasForeignKey(d => d.ClassId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Assignments_class");

            entity.HasOne(d => d.PublishedByTeacher).WithMany(p => p.Assignments)
                .HasForeignKey(d => d.PublishedByTeacherId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Assignments_teacher");

            entity.HasOne(d => d.Template).WithMany(p => p.Assignments)
                .HasForeignKey(d => d.TemplateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Assignments_template");
        });

        modelBuilder.Entity<AssignmentGroup>(entity =>
        {
            entity.HasKey(e => new { e.AssignmentId, e.GroupId });

            entity.Property(e => e.AssignmentId).HasColumnName("assignment_id");
            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.Property(e => e.FileStorageKey)
                .HasMaxLength(500)
                .HasColumnName("file_storage_key");
            entity.Property(e => e.FinalFeedback)
                .HasDefaultValue("", "DF_AssignmentGroups_feedback")
                .HasColumnName("final_feedback");
            entity.Property(e => e.FinalScore)
                .HasColumnType("decimal(4, 2)")
                .HasColumnName("final_score");
            entity.Property(e => e.GradedAt)
                .HasPrecision(0)
                .HasColumnName("graded_at");
            entity.Property(e => e.GradedByTeacherId).HasColumnName("graded_by_teacher_id");
            entity.Property(e => e.OriginalFileName)
                .HasMaxLength(255)
                .HasColumnName("original_file_name");
            entity.Property(e => e.SubmissionVersionNo).HasColumnName("submission_version_no");
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(0)
                .HasColumnName("submitted_at");
            entity.Property(e => e.TextNote)
                .HasDefaultValue("", "DF_AssignmentGroups_text_note")
                .HasColumnName("text_note");

            entity.HasOne(d => d.Assignment).WithMany(p => p.AssignmentGroups)
                .HasForeignKey(d => d.AssignmentId)
                .HasConstraintName("FK_AssignmentGroups_assignment");

            entity.HasOne(d => d.GradedByTeacher).WithMany(p => p.AssignmentGroups)
                .HasForeignKey(d => d.GradedByTeacherId)
                .HasConstraintName("FK_AssignmentGroups_grader");

            entity.HasOne(d => d.Group).WithMany(p => p.AssignmentGroups)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK_AssignmentGroups_group");
        });

        modelBuilder.Entity<AssignmentTemplate>(entity =>
        {
            entity.HasKey(e => e.TemplateId);

            entity.HasIndex(e => new { e.SubjectId, e.Title }, "UQ_AssignmentTemplates_subject_title").IsUnique();

            entity.Property(e => e.TemplateId).HasColumnName("template_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AssignmentTemplates_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBySubjectManagerId).HasColumnName("created_by_subject_manager_id");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.SubjectId).HasColumnName("subject_id");
            entity.Property(e => e.SubmissionType)
                .HasMaxLength(20)
                .HasColumnName("submission_type");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AssignmentTemplates_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.Weight)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("weight");

            entity.HasOne(d => d.CreatedBySubjectManager).WithMany(p => p.AssignmentTemplates)
                .HasForeignKey(d => d.CreatedBySubjectManagerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AssignmentTemplates_creator");

            entity.HasOne(d => d.Subject).WithMany(p => p.AssignmentTemplates)
                .HasForeignKey(d => d.SubjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AssignmentTemplates_subject");
        });

        modelBuilder.Entity<Class>(entity =>
        {
            entity.HasIndex(e => e.ClassCode, "UQ_Classes_class_code").IsUnique();

            entity.Property(e => e.ClassId).HasColumnName("class_id");
            entity.Property(e => e.ClassCode)
                .HasMaxLength(30)
                .HasColumnName("class_code");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Classes_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.MaxStudents).HasColumnName("max_students");
            entity.Property(e => e.SemesterId).HasColumnName("semester_id");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("ACTIVE", "DF_Classes_status")
                .HasColumnName("status");
            entity.Property(e => e.SubjectId).HasColumnName("subject_id");
            entity.Property(e => e.TeacherId).HasColumnName("teacher_id");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Classes_updated_at")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Semester).WithMany(p => p.ClassSemesters)
                .HasForeignKey(d => d.SemesterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Classes_semester");

            entity.HasOne(d => d.Subject).WithMany(p => p.ClassSubjects)
                .HasForeignKey(d => d.SubjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Classes_subject");

            entity.HasOne(d => d.Teacher).WithMany(p => p.Classes)
                .HasForeignKey(d => d.TeacherId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Classes_teacher");
        });

        modelBuilder.Entity<ClassEnrollment>(entity =>
        {
            entity.HasKey(e => new { e.ClassId, e.StudentId });

            entity.Property(e => e.ClassId).HasColumnName("class_id");
            entity.Property(e => e.StudentId).HasColumnName("student_id");
            entity.Property(e => e.EnrolledAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClassEnrollments_enrolled_at")
                .HasColumnName("enrolled_at");
            entity.Property(e => e.EnrollmentStatus)
                .HasMaxLength(20)
                .HasDefaultValue("ENROLLED", "DF_ClassEnrollments_status")
                .HasColumnName("enrollment_status");

            entity.HasOne(d => d.Class).WithMany(p => p.ClassEnrollments)
                .HasForeignKey(d => d.ClassId)
                .HasConstraintName("FK_ClassEnrollments_class");

            entity.HasOne(d => d.Student).WithMany(p => p.ClassEnrollments)
                .HasForeignKey(d => d.StudentId)
                .HasConstraintName("FK_ClassEnrollments_student");
        });

        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasIndex(e => new { e.ClassId, e.GroupName }, "UQ_Groups_class_name").IsUnique();

            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.Property(e => e.ClassId).HasColumnName("class_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Groups_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedByTeacherId).HasColumnName("created_by_teacher_id");
            entity.Property(e => e.GroupName)
                .HasMaxLength(100)
                .HasColumnName("group_name");

            entity.HasOne(d => d.Class).WithMany(p => p.Groups)
                .HasForeignKey(d => d.ClassId)
                .HasConstraintName("FK_Groups_class");

            entity.HasOne(d => d.CreatedByTeacher).WithMany(p => p.Groups)
                .HasForeignKey(d => d.CreatedByTeacherId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Groups_teacher");
        });

        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.HasKey(e => new { e.GroupId, e.StudentId });

            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.Property(e => e.StudentId).HasColumnName("student_id");
            entity.Property(e => e.AddedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_GroupMembers_added_at")
                .HasColumnName("added_at");
            entity.Property(e => e.AddedByTeacherId).HasColumnName("added_by_teacher_id");

            entity.HasOne(d => d.AddedByTeacher).WithMany(p => p.GroupMemberAddedByTeachers)
                .HasForeignKey(d => d.AddedByTeacherId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GroupMembers_teacher");

            entity.HasOne(d => d.Group).WithMany(p => p.GroupMembers)
                .HasForeignKey(d => d.GroupId)
                .HasConstraintName("FK_GroupMembers_group");

            entity.HasOne(d => d.Student).WithMany(p => p.GroupMemberStudents)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GroupMembers_student");
        });

        modelBuilder.Entity<Setting>(entity =>
        {
            entity.HasIndex(e => e.SettingKey, "UQ_Settings_setting_key").IsUnique();

            entity.Property(e => e.SettingId).HasColumnName("setting_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Settings_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .HasDefaultValue("", "DF_Settings_description")
                .HasColumnName("description");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true, "DF_Settings_is_active")
                .HasColumnName("is_active");
            entity.Property(e => e.SettingKey)
                .HasMaxLength(100)
                .HasColumnName("setting_key");
            entity.Property(e => e.SettingValue)
                .HasMaxLength(500)
                .HasColumnName("setting_value");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Settings_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.ValueType)
                .HasMaxLength(20)
                .HasDefaultValue("STRING", "DF_Settings_value_type")
                .HasColumnName("value_type");
        });

        modelBuilder.Entity<Task>(entity =>
        {
            entity.Property(e => e.TaskId).HasColumnName("task_id");
            entity.Property(e => e.AssigneeId).HasColumnName("assignee_id");
            entity.Property(e => e.AssignerId).HasColumnName("assigner_id");
            entity.Property(e => e.AssignmentId).HasColumnName("assignment_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Tasks_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.Description)
                .HasDefaultValue("", "DF_Tasks_description")
                .HasColumnName("description");
            entity.Property(e => e.DueAt)
                .HasPrecision(0)
                .HasColumnName("due_at");
            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.Property(e => e.IsHidden).HasColumnName("is_hidden");
            entity.Property(e => e.TaskStatus)
                .HasMaxLength(20)
                .HasDefaultValue("TODO", "DF_Tasks_status")
                .HasColumnName("task_status");
            entity.Property(e => e.Title)
                .HasMaxLength(200)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Tasks_updated_at")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Assignee).WithMany(p => p.TaskAssignees)
                .HasForeignKey(d => d.AssigneeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tasks_assignee");

            entity.HasOne(d => d.Assigner).WithMany(p => p.TaskAssigners)
                .HasForeignKey(d => d.AssignerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tasks_assigner");

            entity.HasOne(d => d.AssignmentGroup).WithMany(p => p.Tasks)
                .HasForeignKey(d => new { d.AssignmentId, d.GroupId })
                .HasConstraintName("FK_Tasks_assignment_group");
        });

        modelBuilder.Entity<TimeLog>(entity =>
        {
            entity.Property(e => e.TimeLogId).HasColumnName("time_log_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TimeLogs_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.DurationMinutes).HasColumnName("duration_minutes");
            entity.Property(e => e.IsHidden).HasColumnName("is_hidden");
            entity.Property(e => e.Note)
                .HasMaxLength(1000)
                .HasDefaultValue("", "DF_TimeLogs_note")
                .HasColumnName("note");
            entity.Property(e => e.TaskId).HasColumnName("task_id");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TimeLogs_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.WorkDate).HasColumnName("work_date");

            entity.HasOne(d => d.Task).WithMany(p => p.TimeLogs)
                .HasForeignKey(d => d.TaskId)
                .HasConstraintName("FK_TimeLogs_task");

            entity.HasOne(d => d.User).WithMany(p => p.TimeLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TimeLogs_user");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email, "UQ_Users_email").IsUnique();

            entity.HasIndex(e => e.Username, "UQ_Users_username").IsUnique();

            entity.HasIndex(e => e.Token, "UX_Users_token_not_null")
                .IsUnique()
                .HasFilter("([token] IS NOT NULL)");

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.AccountStatus)
                .HasMaxLength(30)
                .HasDefaultValue("PENDING_VERIFICATION", "DF_Users_status")
                .HasColumnName("account_status");
            entity.Property(e => e.Address)
                .HasMaxLength(500)
                .HasColumnName("address");
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .HasColumnName("avatar_url");
            entity.Property(e => e.Bio)
                .HasMaxLength(1000)
                .HasColumnName("bio");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Users_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.DateOfBirth).HasColumnName("date_of_birth");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.EmailVerifiedAt)
                .HasPrecision(0)
                .HasColumnName("email_verified_at");
            entity.Property(e => e.FullName)
                .HasMaxLength(200)
                .HasColumnName("full_name");
            entity.Property(e => e.Gender)
                .HasMaxLength(20)
                .HasColumnName("gender");
            entity.Property(e => e.LastLoginAt)
                .HasPrecision(0)
                .HasColumnName("last_login_at");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.PendingEmail)
                .HasMaxLength(255)
                .HasColumnName("pending_email");
            entity.Property(e => e.Phone)
                .HasMaxLength(30)
                .HasColumnName("phone");
            entity.Property(e => e.Token)
                .HasMaxLength(255)
                .HasColumnName("token");
            entity.Property(e => e.TokenExpiresAt)
                .HasPrecision(0)
                .HasColumnName("token_expires_at");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Users_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.Username)
                .HasMaxLength(50)
                .HasColumnName("username");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.RoleId });

            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.AssignedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UserRoles_assigned_at")
                .HasColumnName("assigned_at");

            entity.HasOne(d => d.Role).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserRoles_role");

            entity.HasOne(d => d.User).WithMany(p => p.UserRoles)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_UserRoles_user");
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.HasIndex(
                e => new { e.AssignmentId, e.GroupId, e.StudentId, e.TargetStudentId },
                "UQ_Votes_assignment_group_student_target").IsUnique();

            entity.Property(e => e.VoteId).HasColumnName("vote_id");
            entity.Property(e => e.AssignmentId).HasColumnName("assignment_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Votes_created_at")
                .HasColumnName("created_at");
            entity.Property(e => e.GroupId).HasColumnName("group_id");
            entity.Property(e => e.Stars).HasColumnName("stars");
            entity.Property(e => e.StudentId).HasColumnName("student_id");
            entity.Property(e => e.TargetStudentId).HasColumnName("target_student_id");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Votes_updated_at")
                .HasColumnName("updated_at");
            entity.Property(e => e.VoteComment)
                .HasMaxLength(500)
                .HasDefaultValue("", "DF_Votes_vote_comment")
                .HasColumnName("vote_comment");

            entity.HasOne(d => d.AssignmentGroup).WithMany(p => p.Votes)
                .HasForeignKey(d => new { d.AssignmentId, d.GroupId })
                .HasConstraintName("FK_Votes_assignment_group");

            entity.HasOne(d => d.GroupMember).WithMany(p => p.Votes)
                .HasForeignKey(d => new { d.GroupId, d.StudentId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Votes_voter_member");

            entity.HasOne(d => d.TargetGroupMember).WithMany()
                .HasForeignKey(d => new { d.GroupId, d.TargetStudentId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Votes_target_member");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

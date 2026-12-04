using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

public class LecturerGroupService(ILecturerGroupRepository groupRepository)
    : ILecturerGroupService
{
    private const string DraftStatus = "DRAFT";
    private const string GroupSubmissionType = "GROUP";
    private const int MaxGroupNameLength = 100;

    public async Task<ApiResponse<PagedResult<LecturerGroupListItemDto>>> GetGroupsAsync(
        long lecturerId,
        LecturerGroupFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<PagedResult<LecturerGroupListItemDto>>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (filter is null)
        {
            return Fail<PagedResult<LecturerGroupListItemDto>>(400, "MSG-GROUP-01", "Filter parameters are required.");
        }

        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();

        var filterError = ValidateGroupFilter(filter);
        if (filterError is not null)
        {
            return Fail<PagedResult<LecturerGroupListItemDto>>(400, "MSG-GROUP-01", filterError);
        }

        if (filter.ClassId.HasValue)
        {
            var (_, classError) = await LoadOwnedClassAsync<PagedResult<LecturerGroupListItemDto>>(
                lecturerId,
                filter.ClassId.Value,
                cancellationToken);
            if (classError is not null)
            {
                return classError;
            }
        }

        var (items, totalCount) = await groupRepository.GetPagedLecturerGroupsAsync(
            lecturerId,
            filter.ClassId,
            filter.Keyword,
            filter.Page,
            filter.PageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)filter.PageSize);
        var paged = new PagedResult<LecturerGroupListItemDto>
        {
            Items = items.Select(MapToListItemDto).ToList(),
            Pagination = new PaginationInfo
            {
                Page = filter.Page,
                PageSize = filter.PageSize,
                TotalItems = totalCount,
                TotalPages = totalPages
            }
        };

        return ApiResponse<PagedResult<LecturerGroupListItemDto>>.Ok(
            paged,
            "MSG-GROUP-00",
            "Group list retrieved successfully.");
    }

    public async Task<ApiResponse<LecturerGroupDetailDto>> GetGroupDetailAsync(
        long lecturerId,
        long groupId,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (groupId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-03", "Group id is required.");
        }

        var group = await groupRepository.GetGroupDetailByIdAsync(groupId, cancellationToken);
        if (group is null)
        {
            return Fail<LecturerGroupDetailDto>(404, "MSG-GROUP-04", "Group was not found.");
        }

        if (group.Class.TeacherId != lecturerId)
        {
            return Fail<LecturerGroupDetailDto>(403, "MSG-AUTH-02", "Access denied. You do not have permission to access this group.");
        }

        var eligibleStudents = await groupRepository.GetEnrolledNonDroppedStudentsInClassAsync(
            group.ClassId,
            cancellationToken);
        var classAssignments = await groupRepository.GetGroupAssignmentsInClassAsync(
            group.ClassId,
            cancellationToken);

        return ApiResponse<LecturerGroupDetailDto>.Ok(
            MapToDetailDto(group, eligibleStudents, classAssignments),
            "MSG-GROUP-00",
            "Group detail retrieved successfully.");
    }

    public async Task<ApiResponse<LecturerGroupDetailDto>> GetCreateGroupSetupAsync(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        var (classEntity, classError) = await LoadOwnedClassAsync<LecturerGroupDetailDto>(
            lecturerId,
            classId,
            cancellationToken);
        if (classError is not null)
        {
            return classError;
        }

        var eligibleStudents = await groupRepository.GetEnrolledNonDroppedStudentsInClassAsync(classId, cancellationToken);
        var classAssignments = await groupRepository.GetGroupAssignmentsInClassAsync(classId, cancellationToken);

        var dto = new LecturerGroupDetailDto
        {
            ClassId = classEntity!.ClassId,
            ClassCode = classEntity.ClassCode,
            SubjectName = classEntity.Subject?.SettingValue ?? string.Empty,
            IsMemberEditable = true,
            EligibleClassStudents = eligibleStudents.Select(MapUserToMemberDto).ToList(),
            ClassGroupAssignments = classAssignments.Select(MapAssignmentOption).ToList()
        };

        return ApiResponse<LecturerGroupDetailDto>.Ok(
            dto,
            "MSG-GROUP-00",
            "Group setup options loaded successfully.");
    }

    public async Task<ApiResponse<LecturerGroupDetailDto>> CreateGroupAsync(
        long lecturerId,
        CreateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (request is null || request.ClassId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-02", "Class is required.");
        }

        var groupName = request.GroupName?.Trim() ?? string.Empty;
        var nameError = ValidateGroupName(groupName);
        if (nameError is not null)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-01", nameError);
        }

        var (_, classError) = await LoadOwnedClassAsync<LecturerGroupDetailDto>(
            lecturerId,
            request.ClassId,
            cancellationToken);
        if (classError is not null)
        {
            return classError;
        }

        if (await groupRepository.ExistsGroupNameInClassAsync(request.ClassId, groupName, null, cancellationToken))
        {
            return Fail<LecturerGroupDetailDto>(
                409,
                "MSG-GROUP-05",
                "Unable to create group. Check duplicate group name, selected class, assignment, and members.");
        }

        if (request.AssignmentId.HasValue && request.AssignmentId.Value <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-05", "AssignmentId must be greater than 0.");
        }

        var assignmentLink = await ValidateOptionalAssignmentLinkAsync(
            request.ClassId,
            request.AssignmentId,
            cancellationToken);
        if (request.AssignmentId.HasValue && assignmentLink is null)
        {
            return Fail<LecturerGroupDetailDto>(
                409,
                "MSG-GROUP-05",
                "Unable to create group. Check duplicate group name, selected class, assignment, and members.");
        }

        if (request.StudentIds is not null && request.StudentIds.Any(id => id <= 0))
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-05", "StudentIds must contain valid positive IDs.");
        }

        var distinctStudentIds = (request.StudentIds ?? new List<long>()).Distinct().ToList();
        var eligibleStudents = await groupRepository.GetEnrolledNonDroppedStudentsInClassAsync(
            request.ClassId,
            cancellationToken);

        if (distinctStudentIds.Count > 0 && eligibleStudents.Count == 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-29", "No enrolled students to create a group.");
        }

        var eligibleIds = eligibleStudents.Select(s => s.UserId).ToHashSet();
        if (distinctStudentIds.Any(id => !eligibleIds.Contains(id)))
        {
            return Fail<LecturerGroupDetailDto>(
                409,
                "MSG-GROUP-05",
                "Unable to create group. Check duplicate group name, selected class, assignment, and members.");
        }

        var now = DateTime.UtcNow;
        var group = new Group
        {
            ClassId = request.ClassId,
            GroupName = groupName,
            CreatedByTeacherId = lecturerId,
            CreatedAt = now
        };

        var members = distinctStudentIds.Select(studentId => new GroupMember
        {
            StudentId = studentId,
            AddedByTeacherId = lecturerId,
            AddedAt = now
        }).ToList();

        var createdId = await groupRepository.CreateGroupAsync(group, members, assignmentLink, cancellationToken);
        var created = await groupRepository.GetGroupDetailByIdAsync(createdId, cancellationToken);
        var classAssignments = await groupRepository.GetGroupAssignmentsInClassAsync(request.ClassId, cancellationToken);

        return ApiResponse<LecturerGroupDetailDto>.Ok(
            MapToDetailDto(created!, eligibleStudents, classAssignments),
            "MSG-GROUP-06",
            "Group created successfully.",
            201);
    }

    public async Task<ApiResponse<LecturerGroupDetailDto>> UpdateGroupAsync(
        long lecturerId,
        long groupId,
        UpdateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (groupId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-03", "Group id is required.");
        }

        if (request is null || request.ClassId <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-02", "Class is required.");
        }

        var groupName = request.GroupName?.Trim() ?? string.Empty;
        var nameError = ValidateGroupName(groupName);
        if (nameError is not null)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-01", nameError);
        }

        var group = await groupRepository.GetGroupDetailByIdAsync(groupId, cancellationToken);
        if (group is null)
        {
            return Fail<LecturerGroupDetailDto>(404, "MSG-GROUP-04", "Group was not found.");
        }

        if (group.Class.TeacherId != lecturerId)
        {
            return Fail<LecturerGroupDetailDto>(403, "MSG-AUTH-02", "Access denied. You do not have permission to update this group.");
        }

        if (request.ClassId != group.ClassId)
        {
            return Fail<LecturerGroupDetailDto>(
                409,
                "MSG-GROUP-07",
                "Unable to update group. Check selected class, assignment, and members.");
        }

        if (await groupRepository.ExistsGroupNameInClassAsync(group.ClassId, groupName, groupId, cancellationToken))
        {
            return Fail<LecturerGroupDetailDto>(
                409,
                "MSG-GROUP-07",
                "Unable to update group. Check selected class, assignment, and members.");
        }

        if (request.AssignmentId.HasValue && request.AssignmentId.Value <= 0)
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-07", "AssignmentId must be greater than 0.");
        }

        var assignmentLink = await ValidateOptionalAssignmentLinkAsync(
            group.ClassId,
            request.AssignmentId,
            cancellationToken);
        if (request.AssignmentId.HasValue && assignmentLink is null)
        {
            return Fail<LecturerGroupDetailDto>(
                409,
                "MSG-GROUP-07",
                "Unable to update group. Check selected class, assignment, and members.");
        }

        if (request.StudentIds is not null && request.StudentIds.Any(id => id <= 0))
        {
            return Fail<LecturerGroupDetailDto>(400, "MSG-GROUP-07", "StudentIds must contain valid positive IDs.");
        }

        var isMemberEditable = AreAllLinkedAssignmentsDraft(group);
        var currentMemberIds = group.GroupMembers.Select(gm => gm.StudentId).ToHashSet();
        var desiredMemberIds = (request.StudentIds ?? new List<long>()).Distinct().ToList();
        var membersChanged = !currentMemberIds.SetEquals(desiredMemberIds);

        if (!isMemberEditable && membersChanged)
        {
            return Fail<LecturerGroupDetailDto>(
                400,
                "MSG-GROUP-11",
                "Group members can only be changed while all linked assignments are DRAFT.");
        }

        var eligibleStudents = await groupRepository.GetEnrolledNonDroppedStudentsInClassAsync(
            group.ClassId,
            cancellationToken);
        if (isMemberEditable)
        {
            var eligibleIds = eligibleStudents.Select(s => s.UserId).ToHashSet();
            if (desiredMemberIds.Any(id => !eligibleIds.Contains(id)))
            {
                return Fail<LecturerGroupDetailDto>(
                    409,
                    "MSG-GROUP-07",
                    "Unable to update group. Check selected class, assignment, and members.");
            }
        }

        await groupRepository.UpdateGroupAsync(
            groupId,
            groupName,
            request.AssignmentId,
            isMemberEditable ? desiredMemberIds : null,
            lecturerId,
            cancellationToken);

        var updated = await groupRepository.GetGroupDetailByIdAsync(groupId, cancellationToken);
        var classAssignments = await groupRepository.GetGroupAssignmentsInClassAsync(group.ClassId, cancellationToken);

        return ApiResponse<LecturerGroupDetailDto>.Ok(
            MapToDetailDto(updated!, eligibleStudents, classAssignments),
            "MSG-GROUP-08",
            "Group updated successfully.");
    }

    private async Task<AssignmentGroup?> ValidateOptionalAssignmentLinkAsync(
        long classId,
        long? assignmentId,
        CancellationToken cancellationToken)
    {
        if (!assignmentId.HasValue)
        {
            return null;
        }

        if (assignmentId.Value <= 0)
        {
            return null;
        }

        var assignment = await groupRepository.GetAssignmentByIdAsync(assignmentId.Value, cancellationToken);
        if (assignment is null
            || assignment.ClassId != classId
            || !string.Equals(assignment.Template.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new AssignmentGroup
        {
            AssignmentId = assignment.AssignmentId
        };
    }

    private async Task<(Class? ClassEntity, ApiResponse<T>? Error)> LoadOwnedClassAsync<T>(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken)
    {
        if (classId <= 0)
        {
            return (null, Fail<T>(400, "MSG-GROUP-02", "ClassId must be greater than 0."));
        }

        var classEntity = await groupRepository.GetClassByIdAsync(classId, cancellationToken);
        if (classEntity is null)
        {
            return (null, Fail<T>(404, "MSG-LECT-CLASS-06", "Class was not found."));
        }

        if (classEntity.TeacherId != lecturerId)
        {
            return (null, Fail<T>(403, "MSG-AUTH-02", "Access denied. You do not have permission to access this class."));
        }

        return (classEntity, null);
    }

    private static string? ValidateGroupFilter(LecturerGroupFilterDto filter)
    {
        var errors = new List<string>();

        if (!string.IsNullOrEmpty(filter.Keyword)
            && filter.Keyword.Length > LecturerInputValidator.MaxKeywordLength)
        {
            errors.Add($"Keyword must not exceed {LecturerInputValidator.MaxKeywordLength} characters.");
        }

        if (filter.Page is < 1 or > LecturerInputValidator.MaxPageNumber)
        {
            errors.Add($"Page must be between 1 and {LecturerInputValidator.MaxPageNumber}.");
        }

        if (filter.PageSize is < 1 or > LecturerInputValidator.MaxPageSize)
        {
            errors.Add($"PageSize must be between 1 and {LecturerInputValidator.MaxPageSize}.");
        }

        return errors.Count == 0 ? null : string.Join(" ", errors);
    }

    private static string? ValidateGroupName(string groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            return "Group name is required.";
        }

        if (groupName.Length > MaxGroupNameLength)
        {
            return $"Group name must not exceed {MaxGroupNameLength} characters.";
        }

        return null;
    }

    private static bool AreAllLinkedAssignmentsDraft(Group group)
    {
        return group.AssignmentGroups.All(ag =>
            string.Equals(ag.Assignment?.Status, DraftStatus, StringComparison.OrdinalIgnoreCase));
    }

    private static LecturerGroupListItemDto MapToListItemDto(Group group)
    {
        return new LecturerGroupListItemDto
        {
            GroupId = group.GroupId,
            ClassId = group.ClassId,
            ClassCode = group.Class?.ClassCode ?? string.Empty,
            SubjectName = group.Class?.Subject?.SettingValue ?? string.Empty,
            GroupName = group.GroupName,
            MemberCount = group.GroupMembers.Count,
            CreatedByName = group.CreatedByTeacher?.FullName ?? string.Empty,
            CreatedAt = group.CreatedAt,
            IsMemberEditable = AreAllLinkedAssignmentsDraft(group),
            LinkedAssignments = group.AssignmentGroups
                .OrderByDescending(ag => ag.Assignment?.DueAt)
                .Select(MapLinkedAssignment)
                .ToList()
        };
    }

    private static LecturerGroupDetailDto MapToDetailDto(
        Group group,
        List<User> eligibleStudents,
        List<Assignment> classAssignments)
    {
        return new LecturerGroupDetailDto
        {
            GroupId = group.GroupId,
            ClassId = group.ClassId,
            ClassCode = group.Class?.ClassCode ?? string.Empty,
            SubjectName = group.Class?.Subject?.SettingValue ?? string.Empty,
            GroupName = group.GroupName,
            CreatedByTeacherName = group.CreatedByTeacher?.FullName ?? string.Empty,
            CreatedAt = group.CreatedAt,
            IsMemberEditable = AreAllLinkedAssignmentsDraft(group),
            Members = group.GroupMembers
                .OrderBy(gm => gm.Student?.FullName ?? string.Empty)
                .Select(gm => new GroupMemberDetailDto
                {
                    StudentId = gm.StudentId,
                    Username = gm.Student?.Username ?? string.Empty,
                    FullName = gm.Student?.FullName ?? string.Empty,
                    Email = gm.Student?.Email ?? string.Empty,
                    AddedAt = gm.AddedAt
                })
                .ToList(),
            LinkedAssignments = group.AssignmentGroups
                .OrderByDescending(ag => ag.Assignment?.DueAt)
                .Select(MapLinkedAssignment)
                .ToList(),
            EligibleClassStudents = eligibleStudents.Select(MapUserToMemberDto).ToList(),
            ClassGroupAssignments = classAssignments.Select(MapAssignmentOption).ToList()
        };
    }

    private static LinkedGroupAssignmentDto MapLinkedAssignment(AssignmentGroup ag)
    {
        return new LinkedGroupAssignmentDto
        {
            AssignmentId = ag.AssignmentId,
            TemplateTitle = ag.Assignment?.Template?.Title ?? string.Empty,
            Status = ag.Assignment?.Status ?? string.Empty,
            SubmissionVersionNo = ag.SubmissionVersionNo,
            SubmittedAt = ag.SubmittedAt,
            FinalScore = ag.FinalScore,
            TaskCount = ag.Tasks.Count
        };
    }

    private static GroupMemberDetailDto MapUserToMemberDto(User user)
    {
        return new GroupMemberDetailDto
        {
            StudentId = user.UserId,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email
        };
    }

    private static ReusableGroupAssignmentOptionDto MapAssignmentOption(Assignment assignment)
    {
        return new ReusableGroupAssignmentOptionDto
        {
            AssignmentId = assignment.AssignmentId,
            TemplateTitle = assignment.Template?.Title ?? string.Empty,
            Status = assignment.Status,
            GroupCount = assignment.AssignmentGroups.Count
        };
    }

    private static ApiResponse<T> Fail<T>(int statusCode, string messageCode, string message)
    {
        return ApiResponse<T>.Fail(statusCode, messageCode, message);
    }
}

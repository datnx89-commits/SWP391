using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

public class LecturerAssignmentService(ILecturerAssignmentRepository assignmentRepository)
    : ILecturerAssignmentService
{
    private const string DraftStatus = "DRAFT";
    private const string GroupSubmissionType = "GROUP";
    private const int MaxGroupNameLength = 100;

    private static readonly HashSet<string> AllowedAssignmentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "DRAFT",
        "OPEN",
        "CLOSED"
    };

    private static readonly HashSet<string> AllowedGroupModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "REUSE",
        "MANUAL",
        "AUTO_ORDERED",
        "AUTO_RANDOM"
    };

    public async Task<ApiResponse<PagedResult<LecturerAssignmentListItemDto>>> GetAssignmentsAsync(
        long lecturerId,
        LecturerAssignmentFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<PagedResult<LecturerAssignmentListItemDto>>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (filter is null)
        {
            return Fail<PagedResult<LecturerAssignmentListItemDto>>(400, "MSG-ASSIGN-01", "Filter parameters are required.");
        }

        NormalizeFilter(filter);

        var filterError = ValidateAssignmentFilter(filter);
        if (filterError is not null)
        {
            return Fail<PagedResult<LecturerAssignmentListItemDto>>(400, "MSG-ASSIGN-01", filterError);
        }

        if (filter.ClassId.HasValue)
        {
            var (_, classError) = await LoadOwnedClassAsync<PagedResult<LecturerAssignmentListItemDto>>(
                lecturerId,
                filter.ClassId.Value,
                cancellationToken);
            if (classError is not null)
            {
                return classError;
            }
        }

        await assignmentRepository.CloseExpiredOpenAssignmentsAsync(lecturerId, cancellationToken);

        var (items, totalCount) = await assignmentRepository.GetPagedLecturerAssignmentsAsync(
            lecturerId,
            filter.ClassId,
            filter.Status,
            filter.DueFrom,
            filter.DueTo,
            filter.Keyword,
            filter.Page,
            filter.PageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)filter.PageSize);
        var paged = new PagedResult<LecturerAssignmentListItemDto>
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

        return ApiResponse<PagedResult<LecturerAssignmentListItemDto>>.Ok(
            paged,
            paged.Items.Count == 0 ? "MSG-ASSIGN-20" : "MSG-ASSIGN-00",
            paged.Items.Count == 0
                ? "No assignments found for the selected filters."
                : "Assignment list retrieved successfully.");
    }

    public async Task<ApiResponse<AssignmentSetupOptionsDto>> GetSetupOptionsAsync(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<AssignmentSetupOptionsDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        var (classEntity, classError) = await LoadOwnedClassAsync<AssignmentSetupOptionsDto>(
            lecturerId,
            classId,
            cancellationToken);
        if (classError is not null)
        {
            return classError;
        }

        var templates = await assignmentRepository.GetAvailableTemplatesForClassAsync(
            classId,
            classEntity!.SubjectId,
            cancellationToken);
        var reusable = await assignmentRepository.GetReusableGroupAssignmentsInClassAsync(classId, cancellationToken);
        var students = await assignmentRepository.GetEnrolledActiveStudentsInClassAsync(classId, cancellationToken);

        var dto = new AssignmentSetupOptionsDto
        {
            ClassId = classEntity.ClassId,
            ClassCode = classEntity.ClassCode,
            SubjectName = classEntity.Subject?.SettingValue ?? string.Empty,
            Templates = templates.Select(t => new AvailableAssignmentTemplateDto
            {
                TemplateId = t.TemplateId,
                Title = t.Title,
                Description = t.Description,
                Weight = t.Weight,
                SubmissionType = t.SubmissionType
            }).ToList(),
            ReusableAssignments = reusable.Select(a => new ReusableGroupAssignmentOptionDto
            {
                AssignmentId = a.AssignmentId,
                TemplateTitle = a.Template?.Title ?? string.Empty,
                Status = a.Status,
                GroupCount = a.AssignmentGroups.Count
            }).ToList(),
            EnrolledStudents = students.Select(MapStudent).ToList()
        };

        return ApiResponse<AssignmentSetupOptionsDto>.Ok(
            dto,
            "MSG-ASSIGN-00",
            "Setup options loaded successfully.");
    }

    public async Task<ApiResponse<LecturerAssignmentDetailDto>> GetAssignmentDetailAsync(
        long lecturerId,
        long assignmentId,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (assignmentId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-ASSIGN-09", "Assignment id is required.");
        }

        await assignmentRepository.CloseExpiredOpenAssignmentsAsync(lecturerId, cancellationToken);

        var assignment = await assignmentRepository.GetAssignmentDetailByIdAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            return Fail<LecturerAssignmentDetailDto>(404, "MSG-ASSIGN-10", "Assignment was not found.");
        }

        if (assignment.Class.TeacherId != lecturerId)
        {
            return Fail<LecturerAssignmentDetailDto>(403, "MSG-AUTH-02", "Access denied. You do not have permission to access this assignment.");
        }

        var enrolledStudents = await assignmentRepository.GetEnrolledActiveStudentsInClassAsync(
            assignment.ClassId,
            cancellationToken);

        return ApiResponse<LecturerAssignmentDetailDto>.Ok(
            MapToDetailDto(assignment, enrolledStudents),
            "MSG-ASSIGN-00",
            "Assignment detail retrieved successfully.");
    }

    public async Task<ApiResponse<LecturerAssignmentDetailDto>> CreateAssignmentAsync(
        long lecturerId,
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (request is null || request.ClassId <= 0 || request.TemplateId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-ASSIGN-05", "Class and assignment template are required.");
        }

        var coreError = ValidateAssignmentTimingAndStatus<LecturerAssignmentDetailDto>(
            request.OpenAt,
            request.DueAt,
            request.Status);
        if (coreError is not null)
        {
            return coreError;
        }

        var (classEntity, classError) = await LoadOwnedClassAsync<LecturerAssignmentDetailDto>(
            lecturerId,
            request.ClassId,
            cancellationToken);
        if (classError is not null)
        {
            return classError;
        }

        var template = await assignmentRepository.GetTemplateByIdAsync(request.TemplateId, cancellationToken);
        if (template is null || template.SubjectId != classEntity!.SubjectId)
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-ASSIGN-15",
                "Assignment template is not available for selected class.");
        }

        if (await assignmentRepository.ExistsAssignmentForClassTemplateAsync(request.ClassId, request.TemplateId, cancellationToken))
        {
            return Fail<LecturerAssignmentDetailDto>(
                409,
                "MSG-ASSIGN-11",
                "Unable to create assignment. Check duplicate class/template, matching subject, and selected groups.");
        }

        var now = DateTime.UtcNow;
        var normalizedStatus = request.Status.Trim().ToUpperInvariant();
        var assignment = new Assignment
        {
            ClassId = request.ClassId,
            TemplateId = request.TemplateId,
            PublishedByTeacherId = lecturerId,
            OpenAt = request.OpenAt,
            DueAt = request.DueAt,
            Status = normalizedStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        var newGroups = new List<Group>();
        var assignmentGroups = new List<AssignmentGroup>();

        if (string.Equals(template.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase))
        {
            var groupPrepError = await PrepareGroupLinksAsync(
                lecturerId,
                request,
                assignment,
                newGroups,
                assignmentGroups,
                now,
                cancellationToken);
            if (groupPrepError is not null)
            {
                return groupPrepError;
            }
        }

        await assignmentRepository.AddAssignmentAsync(assignment, cancellationToken);
        if (newGroups.Count > 0 || assignmentGroups.Count > 0)
        {
            await assignmentRepository.AddGroupsAndLinksAsync(newGroups, assignmentGroups, cancellationToken);
        }

        await assignmentRepository.SaveChangesAsync(cancellationToken);

        var created = await assignmentRepository.GetAssignmentDetailByIdAsync(assignment.AssignmentId, cancellationToken);
        var enrolledStudents = await assignmentRepository.GetEnrolledActiveStudentsInClassAsync(request.ClassId, cancellationToken);

        return ApiResponse<LecturerAssignmentDetailDto>.Ok(
            MapToDetailDto(created!, enrolledStudents),
            "MSG-ASSIGN-12",
            "Assignment created successfully.",
            201);
    }

    public async Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateAssignmentAsync(
        long lecturerId,
        long assignmentId,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (assignmentId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-ASSIGN-09", "Assignment id is required.");
        }

        if (request is null)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-ASSIGN-06", "Open at and due at are required.");
        }

        var coreError = ValidateAssignmentTimingAndStatus<LecturerAssignmentDetailDto>(
            request.OpenAt,
            request.DueAt,
            request.Status);
        if (coreError is not null)
        {
            return coreError;
        }

        var assignment = await assignmentRepository.GetAssignmentDetailByIdAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            return Fail<LecturerAssignmentDetailDto>(404, "MSG-ASSIGN-10", "Assignment was not found.");
        }

        if (assignment.Class.TeacherId != lecturerId)
        {
            return Fail<LecturerAssignmentDetailDto>(403, "MSG-AUTH-02", "Access denied. You do not have permission to update this assignment.");
        }

        if (string.Equals(assignment.Template.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase)
            && assignment.AssignmentGroups.Count == 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-ASSIGN-17", "Current assignment has no group set to keep.");
        }

        var normalizedStatus = request.Status.Trim().ToUpperInvariant();
        await assignmentRepository.UpdateAssignmentCoreAsync(
            assignmentId,
            request.OpenAt,
            request.DueAt,
            normalizedStatus,
            cancellationToken);

        var updated = await assignmentRepository.GetAssignmentDetailByIdAsync(assignmentId, cancellationToken);
        var enrolledStudents = await assignmentRepository.GetEnrolledActiveStudentsInClassAsync(
            updated!.ClassId,
            cancellationToken);

        return ApiResponse<LecturerAssignmentDetailDto>.Ok(
            MapToDetailDto(updated, enrolledStudents),
            "MSG-ASSIGN-14",
            "Assignment updated successfully.");
    }

    public async Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateDraftGroupMembersAsync(
        long lecturerId,
        long assignmentId,
        UpdateDraftAssignmentGroupMembersRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-AUTH-02", "LecturerId must be greater than 0.");
        }

        if (assignmentId <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-13", "Selected assignment is not valid.");
        }

        if (request is null || request.GroupAssignments is null || request.GroupAssignments.Count == 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-15", "Selected group is not valid.");
        }

        var assignment = await assignmentRepository.GetAssignmentDetailByIdAsync(assignmentId, cancellationToken);
        if (assignment is null)
        {
            return Fail<LecturerAssignmentDetailDto>(404, "MSG-ASSIGN-10", "Assignment was not found.");
        }

        if (assignment.Class.TeacherId != lecturerId)
        {
            return Fail<LecturerAssignmentDetailDto>(403, "MSG-AUTH-02", "Access denied. You do not have permission to edit group members.");
        }

        if (!string.Equals(assignment.Template.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase))
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-09", "Only group assignments can manage group members.");
        }

        if (!string.Equals(assignment.Status, DraftStatus, StringComparison.OrdinalIgnoreCase))
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-10", "Group members can only be changed while the assignment is DRAFT.");
        }

        if (assignment.AssignmentGroups.Count == 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-14", "This assignment does not have a group set to edit.");
        }

        var validGroupIds = assignment.AssignmentGroups.Select(ag => ag.GroupId).ToHashSet();
        var enrolledStudents = await assignmentRepository.GetEnrolledActiveStudentsInClassAsync(
            assignment.ClassId,
            cancellationToken);
        var validStudentIds = enrolledStudents.Select(s => s.UserId).ToHashSet();

        var seenGroupIds = new HashSet<long>();
        var seenStudentIds = new HashSet<long>();
        var groupMap = new Dictionary<long, List<long>>();

        foreach (var item in request.GroupAssignments)
        {
            if (item.GroupId <= 0 || !validGroupIds.Contains(item.GroupId) || !seenGroupIds.Add(item.GroupId))
            {
                return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-15", "Selected group is not valid.");
            }

            var memberIds = (item.StudentIds ?? new List<long>()).Distinct().ToList();
            foreach (var studentId in memberIds)
            {
                if (studentId <= 0 || !validStudentIds.Contains(studentId))
                {
                    return Fail<LecturerAssignmentDetailDto>(
                        400,
                        "MSG-GROUP-26",
                        "Unable to update group members. Check assignment status and selected students.");
                }

                if (!seenStudentIds.Add(studentId))
                {
                    return Fail<LecturerAssignmentDetailDto>(
                        400,
                        "MSG-GROUP-16",
                        "Each student can belong to only one group in the selected assignment.");
                }
            }

            groupMap[item.GroupId] = memberIds;
        }

        // Ensure students moved into updated groups are also removed from any omitted groups in this assignment.
        foreach (var ag in assignment.AssignmentGroups.Where(ag => !groupMap.ContainsKey(ag.GroupId)))
        {
            var remainingIds = ag.Group.GroupMembers
                .Select(gm => gm.StudentId)
                .Where(id => !seenStudentIds.Contains(id))
                .ToList();

            if (remainingIds.Count != ag.Group.GroupMembers.Count)
            {
                groupMap[ag.GroupId] = remainingIds;
            }
        }

        await assignmentRepository.ReplaceGroupMembersAsync(groupMap, lecturerId, cancellationToken);

        var updated = await assignmentRepository.GetAssignmentDetailByIdAsync(assignmentId, cancellationToken);
        return ApiResponse<LecturerAssignmentDetailDto>.Ok(
            MapToDetailDto(updated!, enrolledStudents),
            "MSG-GROUP-27",
            "Group members updated successfully.");
    }

    private async Task<ApiResponse<LecturerAssignmentDetailDto>?> PrepareGroupLinksAsync(
        long lecturerId,
        CreateAssignmentRequestDto request,
        Assignment assignment,
        List<Group> newGroups,
        List<AssignmentGroup> assignmentGroups,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var config = request.GroupConfig;
        if (config is null || string.IsNullOrWhiteSpace(config.Mode))
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-ASSIGN-16",
                "Choose whether to reuse a previous group set or create a new group set.");
        }

        var mode = config.Mode.Trim().ToUpperInvariant();
        if (!AllowedGroupModes.Contains(mode))
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-ASSIGN-16",
                "Group setup mode must be REUSE, MANUAL, AUTO_ORDERED, or AUTO_RANDOM.");
        }

        if (mode == "REUSE")
        {
            return await PrepareReuseGroupsAsync(request.ClassId, config, assignment, assignmentGroups, cancellationToken);
        }

        var enrolledStudents = await assignmentRepository.GetEnrolledActiveStudentsInClassAsync(
            request.ClassId,
            cancellationToken);
        var existingGroupNames = (await assignmentRepository.GetExistingGroupNamesInClassAsync(
            request.ClassId,
            cancellationToken)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (mode == "MANUAL")
        {
            return PrepareManualGroups(
                lecturerId,
                request.ClassId,
                config.ManualGroups,
                enrolledStudents,
                existingGroupNames,
                assignment,
                newGroups,
                assignmentGroups,
                now);
        }

        return PrepareAutoGroups(
            lecturerId,
            request.ClassId,
            mode == "AUTO_RANDOM",
            config.NumberOfGroups,
            enrolledStudents,
            existingGroupNames,
            assignment,
            newGroups,
            assignmentGroups,
            now);
    }

    private async Task<ApiResponse<LecturerAssignmentDetailDto>?> PrepareReuseGroupsAsync(
        long classId,
        AssignmentGroupConfigDto config,
        Assignment assignment,
        List<AssignmentGroup> assignmentGroups,
        CancellationToken cancellationToken)
    {
        if (!config.ReuseAssignmentId.HasValue || config.ReuseAssignmentId.Value <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(400, "MSG-ASSIGN-18", "Select a previous group set to reuse.");
        }

        var sourceAssignment = await assignmentRepository.GetGroupAssignmentWithGroupsAsync(
            config.ReuseAssignmentId.Value,
            cancellationToken);

        if (sourceAssignment is null
            || sourceAssignment.ClassId != classId
            || !string.Equals(sourceAssignment.Template.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase)
            || sourceAssignment.AssignmentGroups.Count == 0)
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-ASSIGN-19",
                "Selected previous assignment has no reusable group set.");
        }

        foreach (var sourceLink in sourceAssignment.AssignmentGroups)
        {
            assignmentGroups.Add(new AssignmentGroup
            {
                Assignment = assignment,
                GroupId = sourceLink.GroupId
            });
        }

        return null;
    }

    private static ApiResponse<LecturerAssignmentDetailDto>? PrepareManualGroups(
        long lecturerId,
        long classId,
        List<ManualGroupCreateDto>? manualGroups,
        List<User> enrolledStudents,
        HashSet<string> existingGroupNames,
        Assignment assignment,
        List<Group> newGroups,
        List<AssignmentGroup> assignmentGroups,
        DateTime now)
    {
        if (manualGroups is null || manualGroups.Count == 0)
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-GROUP-21",
                "Create at least one group or reuse a previous group set.");
        }

        var validStudentIds = enrolledStudents.Select(s => s.UserId).ToHashSet();
        var requestGroupNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var assignedStudentIds = new HashSet<long>();

        foreach (var item in manualGroups)
        {
            var groupName = item.GroupName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(groupName))
            {
                return Fail<LecturerAssignmentDetailDto>(
                    400,
                    "MSG-GROUP-17",
                    "New group name is required when students are selected.");
            }

            if (groupName.Length > MaxGroupNameLength)
            {
                return Fail<LecturerAssignmentDetailDto>(
                    400,
                    "MSG-GROUP-17",
                    $"Group name must not exceed {MaxGroupNameLength} characters.");
            }

            if (!requestGroupNames.Add(groupName))
            {
                return Fail<LecturerAssignmentDetailDto>(400, "MSG-GROUP-19", "New group names must be unique.");
            }

            if (existingGroupNames.Contains(groupName))
            {
                return Fail<LecturerAssignmentDetailDto>(
                    409,
                    "MSG-ASSIGN-11",
                    $"Group name '{groupName}' already exists in this class.");
            }

            var studentIds = (item.StudentIds ?? new List<long>()).Distinct().ToList();
            if (studentIds.Count == 0)
            {
                return Fail<LecturerAssignmentDetailDto>(
                    400,
                    "MSG-GROUP-18",
                    "Each new group must include at least one student.");
            }

            foreach (var studentId in studentIds)
            {
                if (studentId <= 0 || !validStudentIds.Contains(studentId))
                {
                    return Fail<LecturerAssignmentDetailDto>(
                        400,
                        "MSG-ASSIGN-11",
                        "All selected group members must be active enrolled students in this class.");
                }

                if (!assignedStudentIds.Add(studentId))
                {
                    return Fail<LecturerAssignmentDetailDto>(
                        400,
                        "MSG-GROUP-20",
                        "Each student can belong to only one new group.");
                }
            }

            var groupEntity = CreateGroupEntity(classId, groupName, lecturerId, studentIds, now);
            newGroups.Add(groupEntity);
            assignmentGroups.Add(new AssignmentGroup
            {
                Assignment = assignment,
                Group = groupEntity
            });
        }

        return null;
    }

    private static ApiResponse<LecturerAssignmentDetailDto>? PrepareAutoGroups(
        long lecturerId,
        long classId,
        bool randomize,
        int? numberOfGroups,
        List<User> enrolledStudents,
        HashSet<string> existingGroupNames,
        Assignment assignment,
        List<Group> newGroups,
        List<AssignmentGroup> assignmentGroups,
        DateTime now)
    {
        if (!numberOfGroups.HasValue || numberOfGroups.Value <= 0)
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-GROUP-23",
                "Number of groups must be greater than zero.");
        }

        if (enrolledStudents.Count == 0)
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-GROUP-24",
                "No enrolled students to create groups.");
        }

        if (numberOfGroups.Value > enrolledStudents.Count)
        {
            return Fail<LecturerAssignmentDetailDto>(
                400,
                "MSG-GROUP-25",
                "Number of groups cannot be greater than enrolled students.");
        }

        var orderedStudents = randomize
            ? enrolledStudents.OrderBy(_ => Random.Shared.Next()).ToList()
            : enrolledStudents;

        var buckets = Enumerable.Range(0, numberOfGroups.Value)
            .Select(_ => new List<long>())
            .ToList();

        for (var i = 0; i < orderedStudents.Count; i++)
        {
            buckets[i % numberOfGroups.Value].Add(orderedStudents[i].UserId);
        }

        var nameCounter = 1;
        foreach (var bucket in buckets)
        {
            while (existingGroupNames.Contains($"Group {nameCounter}"))
            {
                nameCounter++;
            }

            var generatedName = $"Group {nameCounter}";
            existingGroupNames.Add(generatedName);
            nameCounter++;

            var groupEntity = CreateGroupEntity(classId, generatedName, lecturerId, bucket, now);
            newGroups.Add(groupEntity);
            assignmentGroups.Add(new AssignmentGroup
            {
                Assignment = assignment,
                Group = groupEntity
            });
        }

        return null;
    }

    private static Group CreateGroupEntity(
        long classId,
        string groupName,
        long lecturerId,
        List<long> studentIds,
        DateTime now)
    {
        var group = new Group
        {
            ClassId = classId,
            GroupName = groupName,
            CreatedByTeacherId = lecturerId,
            CreatedAt = now
        };

        foreach (var studentId in studentIds)
        {
            group.GroupMembers.Add(new GroupMember
            {
                StudentId = studentId,
                AddedByTeacherId = lecturerId,
                AddedAt = now
            });
        }

        return group;
    }

    private async Task<(Class? ClassEntity, ApiResponse<T>? Error)> LoadOwnedClassAsync<T>(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken)
    {
        if (classId <= 0)
        {
            return (null, Fail<T>(400, "MSG-ASSIGN-05", "ClassId must be greater than 0."));
        }

        var classEntity = await assignmentRepository.GetClassWithSubjectAsync(classId, cancellationToken);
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

    private static ApiResponse<T>? ValidateAssignmentTimingAndStatus<T>(
        DateTime openAt,
        DateTime dueAt,
        string? status)
    {
        if (openAt == default || dueAt == default)
        {
            return Fail<T>(400, "MSG-ASSIGN-06", "Open at and due at are required.");
        }

        if (dueAt <= openAt)
        {
            return Fail<T>(400, "MSG-ASSIGN-07", "Due at must be after open at.");
        }

        if (string.IsNullOrWhiteSpace(status) || !AllowedAssignmentStatuses.Contains(status.Trim()))
        {
            return Fail<T>(400, "MSG-ASSIGN-08", "Assignment status is not valid.");
        }

        return null;
    }

    private static void NormalizeFilter(LecturerAssignmentFilterDto filter)
    {
        filter.Status = string.IsNullOrWhiteSpace(filter.Status)
            ? null
            : filter.Status.Trim().ToUpperInvariant();

        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword)
            ? null
            : filter.Keyword.Trim();
    }

    private static string? ValidateAssignmentFilter(LecturerAssignmentFilterDto filter)
    {
        var errors = new List<string>();

        if (!string.IsNullOrEmpty(filter.Status) && !AllowedAssignmentStatuses.Contains(filter.Status))
        {
            errors.Add("Assignment status filter is not valid.");
        }

        if (filter.DueFrom.HasValue && filter.DueTo.HasValue && filter.DueTo.Value <= filter.DueFrom.Value)
        {
            errors.Add("Due to date must be after due from date.");
        }

        if (!string.IsNullOrEmpty(filter.Keyword) && filter.Keyword.Length > LecturerInputValidator.MaxKeywordLength)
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

    private static LecturerAssignmentListItemDto MapToListItemDto(Assignment entity)
    {
        return new LecturerAssignmentListItemDto
        {
            AssignmentId = entity.AssignmentId,
            ClassId = entity.ClassId,
            ClassCode = entity.Class?.ClassCode ?? string.Empty,
            SubjectName = entity.Class?.Subject?.SettingValue ?? string.Empty,
            TemplateId = entity.TemplateId,
            TemplateTitle = entity.Template?.Title ?? string.Empty,
            SubmissionType = entity.Template?.SubmissionType ?? string.Empty,
            Weight = entity.Template?.Weight ?? 0m,
            GroupCount = entity.AssignmentGroups.Count,
            OpenAt = entity.OpenAt,
            DueAt = entity.DueAt,
            Status = entity.Status
        };
    }

    private static LecturerAssignmentDetailDto MapToDetailDto(
        Assignment entity,
        List<User> enrolledStudents)
    {
        var groups = entity.AssignmentGroups
            .Select(ag => ag.Group)
            .OrderBy(g => g.GroupName)
            .Select(g => new AssignmentGroupItemDto
            {
                GroupId = g.GroupId,
                GroupName = g.GroupName,
                Members = g.GroupMembers
                    .Select(gm => gm.Student)
                    .OrderBy(s => s.FullName)
                    .Select(MapStudent)
                    .ToList()
            })
            .ToList();

        var assignedIds = groups
            .SelectMany(g => g.Members.Select(m => m.StudentId))
            .ToHashSet();

        var unassigned = string.Equals(entity.Template?.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase)
            ? enrolledStudents
                .Where(s => !assignedIds.Contains(s.UserId))
                .Select(MapStudent)
                .ToList()
            : new List<AssignmentGroupMemberItemDto>();

        return new LecturerAssignmentDetailDto
        {
            AssignmentId = entity.AssignmentId,
            ClassId = entity.ClassId,
            ClassCode = entity.Class?.ClassCode ?? string.Empty,
            OpenAt = entity.OpenAt,
            DueAt = entity.DueAt,
            Status = entity.Status,
            IsGroupMemberEditable = string.Equals(entity.Template?.SubmissionType, GroupSubmissionType, StringComparison.OrdinalIgnoreCase)
                                    && string.Equals(entity.Status, DraftStatus, StringComparison.OrdinalIgnoreCase),
            Template = new AssignmentTemplateInfoDto
            {
                TemplateId = entity.TemplateId,
                Title = entity.Template?.Title ?? string.Empty,
                SubjectName = entity.Class?.Subject?.SettingValue ?? string.Empty,
                Weight = entity.Template?.Weight ?? 0m,
                SubmissionType = entity.Template?.SubmissionType ?? string.Empty,
                Description = entity.Template?.Description ?? string.Empty
            },
            Groups = groups,
            UnassignedStudents = unassigned
        };
    }

    private static AssignmentGroupMemberItemDto MapStudent(User user)
    {
        return new AssignmentGroupMemberItemDto
        {
            StudentId = user.UserId,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email
        };
    }

    private static ApiResponse<T> Fail<T>(int statusCode, string messageCode, string message)
    {
        return ApiResponse<T>.Fail(statusCode, messageCode, message);
    }
}

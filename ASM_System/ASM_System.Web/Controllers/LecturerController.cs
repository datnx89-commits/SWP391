using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.DTOs.Lecturer.Students;
using ASM_System.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

[Authorize(Roles = "ROLE_LECTURER")]
public class LecturerController(ILecturerPageService lecturerPageService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Dashboard(long? semesterId, CancellationToken cancellationToken)
    {
        var model = await lecturerPageService.BuildDashboardViewModelAsync(semesterId, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Classes(
        [FromQuery] LecturerClassFilterDto filter,
        CancellationToken cancellationToken)
    {
        var model = await lecturerPageService.BuildClassListViewModelAsync(filter, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ClassDetail(long id, CancellationToken cancellationToken)
    {
        var model = await lecturerPageService.BuildClassDetailViewModelAsync(id, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Students(
        [FromQuery] LecturerStudentFilterDto filter,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["StudentSuccess"] as string;
        var errorMessage = TempData["StudentError"] as string;
        var model = await lecturerPageService.BuildStudentListViewModelAsync(
            filter,
            importResult: null,
            successMessage: successMessage,
            errorMessage: errorMessage,
            cancellationToken: cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportStudents(
        IFormFile? excelFile,
        [FromQuery] LecturerStudentFilterDto filter,
        CancellationToken cancellationToken)
    {
        var response = await lecturerPageService.ImportStudentsAsync(excelFile, cancellationToken);
        var model = await lecturerPageService.BuildStudentListViewModelAsync(
            filter,
            importResult: response.Data,
            successMessage: response.Success ? response.Message : null,
            errorMessage: response.Success ? null : response.Message,
            cancellationToken: cancellationToken);

        return View("Students", model);
    }

    [HttpGet]
    public async Task<IActionResult> AddStudents(
        long? classId,
        string? keyword,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["StudentSuccess"] as string;
        var errorMessage = TempData["StudentError"] as string;
        var model = await lecturerPageService.BuildAddStudentsViewModelAsync(
            classId,
            keyword,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStudents(
        long classId,
        List<long>? studentIds,
        string? enrollmentStatus,
        string? keyword,
        CancellationToken cancellationToken)
    {
        var response = await lecturerPageService.AddStudentsToClassAsync(
            classId,
            studentIds,
            enrollmentStatus,
            cancellationToken);

        if (response.Success)
        {
            TempData["StudentSuccess"] = response.Message;
            return RedirectToAction(nameof(Students), new { classId });
        }

        var model = await lecturerPageService.BuildAddStudentsViewModelAsync(
            classId,
            keyword,
            successMessage: null,
            errorMessage: response.Message,
            cancellationToken: cancellationToken);

        model.EnrollmentStatus = string.IsNullOrWhiteSpace(enrollmentStatus)
            ? "ENROLLED"
            : enrollmentStatus.Trim().ToUpperInvariant();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> StudentDetail(
        long classId,
        long studentId,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["StudentSuccess"] as string;
        var errorMessage = TempData["StudentError"] as string;
        var model = await lecturerPageService.BuildStudentDetailViewModelAsync(
            classId,
            studentId,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StudentDetail(
        long classId,
        long studentId,
        long targetClassId,
        string? enrollmentStatus,
        CancellationToken cancellationToken)
    {
        var response = await lecturerPageService.UpdateStudentEnrollmentAsync(
            classId,
            studentId,
            targetClassId,
            enrollmentStatus,
            cancellationToken);

        if (response.Success)
        {
            TempData["StudentSuccess"] = response.Message;
            return RedirectToAction(nameof(StudentDetail), new { classId = targetClassId, studentId });
        }

        var model = await lecturerPageService.BuildStudentDetailViewModelAsync(
            classId,
            studentId,
            successMessage: null,
            errorMessage: response.Message,
            cancellationToken: cancellationToken);

        if (model.HasData)
        {
            model.TargetClassId = targetClassId;
            if (!string.IsNullOrWhiteSpace(enrollmentStatus))
            {
                model.EnrollmentStatus = enrollmentStatus.Trim().ToUpperInvariant();
            }
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Assignments(
        [FromQuery] LecturerAssignmentFilterDto filter,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["AssignmentSuccess"] as string;
        var errorMessage = TempData["AssignmentError"] as string;
        var model = await lecturerPageService.BuildAssignmentListViewModelAsync(
            filter,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> AddAssignment(long? classId, CancellationToken cancellationToken)
    {
        var model = await lecturerPageService.BuildAddAssignmentViewModelAsync(
            classId,
            successMessage: null,
            errorMessage: null,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAssignment(
        long classId,
        long templateId,
        string? openAt,
        string? dueAt,
        string? status,
        string? groupMode,
        long? reuseAssignmentId,
        int? numberOfGroups,
        List<ManualGroupCreateDto>? manualGroups,
        CancellationToken cancellationToken)
    {
        if (!DateTime.TryParse(openAt, out var parsedOpenAt) || !DateTime.TryParse(dueAt, out var parsedDueAt))
        {
            var invalidModel = await lecturerPageService.BuildAddAssignmentViewModelAsync(
                classId,
                successMessage: null,
                errorMessage: "Open at and due at are required.",
                cancellationToken);
            invalidModel.TemplateId = templateId;
            invalidModel.OpenAtInput = openAt ?? string.Empty;
            invalidModel.DueAtInput = dueAt ?? string.Empty;
            invalidModel.Status = status ?? "DRAFT";
            invalidModel.GroupMode = groupMode ?? "AUTO_ORDERED";
            invalidModel.ReuseAssignmentId = reuseAssignmentId;
            invalidModel.NumberOfGroups = numberOfGroups;
            return View(invalidModel);
        }

        var request = new CreateAssignmentRequestDto
        {
            ClassId = classId,
            TemplateId = templateId,
            OpenAt = parsedOpenAt,
            DueAt = parsedDueAt,
            Status = status ?? "DRAFT",
            GroupConfig = string.IsNullOrWhiteSpace(groupMode)
                ? null
                : new AssignmentGroupConfigDto
                {
                    Mode = groupMode.Trim().ToUpperInvariant(),
                    ReuseAssignmentId = reuseAssignmentId,
                    NumberOfGroups = numberOfGroups,
                    ManualGroups = manualGroups ?? new List<ManualGroupCreateDto>()
                }
        };

        var response = await lecturerPageService.CreateAssignmentAsync(request, cancellationToken);
        if (response.Success && response.Data is not null)
        {
            TempData["AssignmentSuccess"] = response.Message;
            return RedirectToAction(nameof(AssignmentDetail), new { id = response.Data.AssignmentId });
        }

        var model = await lecturerPageService.BuildAddAssignmentViewModelAsync(
            classId,
            successMessage: null,
            errorMessage: response.Message,
            cancellationToken);

        model.TemplateId = templateId;
        model.OpenAtInput = openAt ?? string.Empty;
        model.DueAtInput = dueAt ?? string.Empty;
        model.Status = status ?? "DRAFT";
        model.GroupMode = groupMode ?? "AUTO_ORDERED";
        model.ReuseAssignmentId = reuseAssignmentId;
        model.NumberOfGroups = numberOfGroups;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> AssignmentDetail(long id, CancellationToken cancellationToken)
    {
        var successMessage = TempData["AssignmentSuccess"] as string;
        var errorMessage = TempData["AssignmentError"] as string;
        var model = await lecturerPageService.BuildAssignmentDetailViewModelAsync(
            id,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateAssignment(
        long assignmentId,
        string? openAt,
        string? dueAt,
        string? status,
        CancellationToken cancellationToken)
    {
        if (!DateTime.TryParse(openAt, out var parsedOpenAt) || !DateTime.TryParse(dueAt, out var parsedDueAt))
        {
            var invalidModel = await lecturerPageService.BuildAssignmentDetailViewModelAsync(
                assignmentId,
                successMessage: null,
                errorMessage: "Open at and due at are required.",
                cancellationToken);
            if (invalidModel.HasData)
            {
                invalidModel.OpenAtInput = openAt ?? string.Empty;
                invalidModel.DueAtInput = dueAt ?? string.Empty;
                invalidModel.Status = status ?? invalidModel.Status;
            }
            return View("AssignmentDetail", invalidModel);
        }

        var response = await lecturerPageService.UpdateAssignmentAsync(
            assignmentId,
            new UpdateAssignmentRequestDto
            {
                OpenAt = parsedOpenAt,
                DueAt = parsedDueAt,
                Status = status ?? "DRAFT"
            },
            cancellationToken);

        if (response.Success)
        {
            TempData["AssignmentSuccess"] = response.Message;
            return RedirectToAction(nameof(AssignmentDetail), new { id = assignmentId });
        }

        var model = await lecturerPageService.BuildAssignmentDetailViewModelAsync(
            assignmentId,
            successMessage: null,
            errorMessage: response.Message,
            cancellationToken);
        if (model.HasData)
        {
            model.OpenAtInput = openAt ?? string.Empty;
            model.DueAtInput = dueAt ?? string.Empty;
            model.Status = status ?? model.Status;
        }
        return View("AssignmentDetail", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDraftGroupMembers(
        long assignmentId,
        List<long>? groupIds,
        Dictionary<long, long?>? studentGroupMap,
        CancellationToken cancellationToken)
    {
        var allGroupIds = (groupIds ?? new List<long>()).Distinct().ToList();
        var groupedStudents = allGroupIds.ToDictionary(gid => gid, _ => new List<long>());

        if (studentGroupMap is not null)
        {
            foreach (var entry in studentGroupMap)
            {
                if (entry.Value.HasValue && groupedStudents.TryGetValue(entry.Value.Value, out var list))
                {
                    list.Add(entry.Key);
                }
            }
        }

        var request = new UpdateDraftAssignmentGroupMembersRequestDto
        {
            GroupAssignments = groupedStudents
                .Select(kvp => new DraftGroupMemberAssignmentDto
                {
                    GroupId = kvp.Key,
                    StudentIds = kvp.Value
                })
                .ToList()
        };

        var response = await lecturerPageService.UpdateDraftAssignmentGroupMembersAsync(
            assignmentId,
            request,
            cancellationToken);

        if (response.Success)
        {
            TempData["AssignmentSuccess"] = response.Message;
        }
        else
        {
            TempData["AssignmentError"] = response.Message;
        }

        return RedirectToAction(nameof(AssignmentDetail), new { id = assignmentId });
    }

    [HttpGet]
    public async Task<IActionResult> Groups(
        [FromQuery] LecturerGroupFilterDto filter,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["GroupSuccess"] as string;
        var errorMessage = TempData["GroupError"] as string;
        var model = await lecturerPageService.BuildGroupListViewModelAsync(
            filter,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> AddGroup(long? classId, CancellationToken cancellationToken)
    {
        var model = await lecturerPageService.BuildAddGroupViewModelAsync(
            classId,
            successMessage: null,
            errorMessage: null,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddGroup(
        long classId,
        string? groupName,
        long? assignmentId,
        List<long>? studentIds,
        CancellationToken cancellationToken)
    {
        var response = await lecturerPageService.CreateGroupAsync(
            new CreateLecturerGroupRequestDto
            {
                ClassId = classId,
                GroupName = groupName ?? string.Empty,
                AssignmentId = assignmentId,
                StudentIds = studentIds ?? new List<long>()
            },
            cancellationToken);

        if (response.Success)
        {
            TempData["GroupSuccess"] = response.Message;
            return RedirectToAction(nameof(Groups), new { classId });
        }

        var model = await lecturerPageService.BuildAddGroupViewModelAsync(
            classId,
            successMessage: null,
            errorMessage: response.Message,
            cancellationToken);
        model.GroupName = groupName ?? string.Empty;
        model.AssignmentId = assignmentId;
        model.SelectedStudentIds = studentIds ?? new List<long>();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> GroupDetail(long id, CancellationToken cancellationToken)
    {
        var successMessage = TempData["GroupSuccess"] as string;
        var errorMessage = TempData["GroupError"] as string;
        var model = await lecturerPageService.BuildGroupDetailViewModelAsync(
            id,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GroupDetail(
        long groupId,
        long classId,
        string? groupName,
        long? assignmentId,
        List<long>? studentIds,
        CancellationToken cancellationToken)
    {
        var response = await lecturerPageService.UpdateGroupAsync(
            groupId,
            new UpdateLecturerGroupRequestDto
            {
                ClassId = classId,
                GroupName = groupName ?? string.Empty,
                AssignmentId = assignmentId,
                StudentIds = studentIds ?? new List<long>()
            },
            cancellationToken);

        if (response.Success)
        {
            TempData["GroupSuccess"] = response.Message;
            return RedirectToAction(nameof(GroupDetail), new { id = groupId });
        }

        var model = await lecturerPageService.BuildGroupDetailViewModelAsync(
            groupId,
            successMessage: null,
            errorMessage: response.Message,
            cancellationToken);
        if (model.HasData)
        {
            model.GroupName = groupName ?? model.GroupName;
            model.SelectedAssignmentId = assignmentId;
            if (model.IsMemberEditable)
            {
                model.SelectedStudentIds = studentIds ?? new List<long>();
            }
        }
        return View(model);
    }
}

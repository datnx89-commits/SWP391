using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Web.Models.Admin;
using ASM_System.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

public class AdminController(IAdminPageService adminPageService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Settings(
        [FromQuery] AdminSettingFilterDto filter,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["AdminSuccess"] as string;
        var errorMessage = TempData["AdminError"] as string;

        var model = await adminPageService.BuildSettingListViewModelAsync(
            filter,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpGet]
    public IActionResult CreateSetting()
    {
        return View(new AdminSettingFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSetting(
        AdminSettingFormViewModel form,
        CancellationToken cancellationToken)
    {
        var response = await adminPageService.CreateSettingAsync(form, cancellationToken);
        if (!response.Success)
        {
            form.ErrorMessage = response.Message;
            return View(form);
        }

        TempData["AdminSuccess"] = response.Message;
        var selectedType = response.Data?.TypeCode ?? form.Type?.Trim().ToUpperInvariant();
        return RedirectToAction(nameof(Settings), new { type = selectedType });
    }

    [HttpGet]
    public async Task<IActionResult> EditSetting(long id, CancellationToken cancellationToken)
    {
        var (model, errorMessage) = await adminPageService.BuildEditSettingViewModelAsync(id, cancellationToken);
        if (model is null)
        {
            TempData["AdminError"] = errorMessage ?? "Setting does not exist.";
            return RedirectToAction(nameof(Settings));
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSetting(
        long id,
        AdminSettingFormViewModel form,
        CancellationToken cancellationToken)
    {
        form.SettingId = id;
        var response = await adminPageService.UpdateSettingAsync(id, form, cancellationToken);
        if (!response.Success)
        {
            // Reload original read-only key/code so the form stays consistent on validation error.
            var (existing, _) = await adminPageService.BuildEditSettingViewModelAsync(id, cancellationToken);
            if (existing is not null)
            {
                form.SettingKey = existing.SettingKey;
                form.SettingCode = existing.SettingCode;
            }

            form.ErrorMessage = response.Message;
            return View(form);
        }

        TempData["AdminSuccess"] = response.Message;
        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSettingStatus(
        long id,
        bool isActive,
        string? type,
        string? status,
        string? keyword,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var response = await adminPageService.ChangeSettingStatusAsync(id, isActive, cancellationToken);
        if (response.Success)
        {
            TempData["AdminSuccess"] = response.Message;
        }
        else
        {
            TempData["AdminError"] = response.Message;
        }

        return RedirectToAction(nameof(Settings), new
        {
            type,
            status,
            keyword,
            page,
            pageSize
        });
    }

    // =========================================================================
    // ASSIGNMENT TEMPLATES (UC-22..25)
    // =========================================================================

    [HttpGet]
    public async Task<IActionResult> AssignmentTemplates(
        [FromQuery] AdminTemplateFilterDto filter,
        CancellationToken cancellationToken)
    {
        var successMessage = TempData["AdminSuccess"] as string;
        var errorMessage = TempData["AdminError"] as string;

        var model = await adminPageService.BuildTemplateListViewModelAsync(
            filter,
            successMessage,
            errorMessage,
            cancellationToken);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> CreateAssignmentTemplate(CancellationToken cancellationToken)
    {
        var model = await adminPageService.BuildCreateTemplateViewModelAsync(null, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAssignmentTemplate(
        AdminTemplateFormViewModel form,
        CancellationToken cancellationToken)
    {
        var response = await adminPageService.CreateAssignmentTemplateAsync(form, cancellationToken);
        if (!response.Success)
        {
            form.ErrorMessage = response.Message;
            form.ValidationErrors = response.Errors;
            var hydrated = await adminPageService.BuildCreateTemplateViewModelAsync(form, cancellationToken);
            return View(hydrated);
        }

        TempData["AdminSuccess"] = response.Message;
        return RedirectToAction(nameof(AssignmentTemplates));
    }

    [HttpGet]
    public async Task<IActionResult> EditAssignmentTemplate(long id, CancellationToken cancellationToken)
    {
        var (model, errorMessage) = await adminPageService.BuildEditTemplateViewModelAsync(id, null, cancellationToken);
        if (model is null)
        {
            TempData["AdminError"] = errorMessage ?? "Assignment template was not found.";
            return RedirectToAction(nameof(AssignmentTemplates));
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAssignmentTemplate(
        long id,
        AdminTemplateFormViewModel form,
        CancellationToken cancellationToken)
    {
        form.TemplateId = id;
        var response = await adminPageService.UpdateAssignmentTemplateAsync(id, form, cancellationToken);
        if (!response.Success)
        {
            form.ErrorMessage = response.Message;
            form.ValidationErrors = response.Errors;
            var (hydrated, _) = await adminPageService.BuildEditTemplateViewModelAsync(id, form, cancellationToken);
            return View(hydrated ?? form);
        }

        TempData["AdminSuccess"] = response.Message;
        return RedirectToAction(nameof(AssignmentTemplates));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAssignmentTemplate(
        long id,
        long? subjectId,
        string? keyword,
        int page = 1,
        int pageSize = 8,
        CancellationToken cancellationToken = default)
    {
        var response = await adminPageService.DeleteAssignmentTemplateAsync(id, cancellationToken);
        if (response.Success)
        {
            TempData["AdminSuccess"] = response.Message;
        }
        else
        {
            TempData["AdminError"] = response.Message;
        }

        return RedirectToAction(nameof(AssignmentTemplates), new
        {
            subjectId,
            keyword,
            page,
            pageSize
        });
    }
}

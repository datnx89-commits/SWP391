using System.Security.Claims;
using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Web.Models.AdminUsers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

[Route("Admin/Users"), Authorize(Roles = "ROLE_ADMINISTRATOR")]
public sealed class AdminUsersController(IAdminUserService users) : Controller
{
    [HttpGet(""), HttpGet("Index")]
    public async Task<IActionResult> Index(string? query, string? status, int page = 1)
    {
        ViewData["Query"] = query;
        ViewData["Status"] = status;
        return View(await users.SearchAsync(query, status, page));
    }

    [HttpGet("Create")] public IActionResult Create() => View(new AdminCreateUserModel());

    [HttpPost("Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCreateUserModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await users.CreateAsync(new RegisterRequest(model.Username, model.Email, model.Password, model.FullName), model.Role);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã tạo tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:long}")]
    public async Task<IActionResult> Edit(long id)
    {
        var user = await users.GetAsync(id);
        if (user is null) return NotFound();
        return View(new AdminEditUserModel { Id = user.Id, Email = user.Email,
            FullName = user.FullName, Role = user.Roles.FirstOrDefault() ?? "ROLE_STUDENT" });
    }

    [HttpPost("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminEditUserModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var actorId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await users.UpdateAsync(model.Id, new AdminUserUpdate(model.FullName, model.Email, model.Role), actorId);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã cập nhật tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("ChangeStatus"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(long id, bool active)
    {
        var actorId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await users.ChangeStatusAsync(id, active, actorId);
        TempData["Message"] = result.Success ? "Đã cập nhật trạng thái." : result.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("ResetPassword/{id:long}")]
    public async Task<IActionResult> ResetPassword(long id)
    {
        if (await users.GetAsync(id) is null) return NotFound();
        return View(new AdminResetPasswordModel { Id = id });
    }

    [HttpPost("ResetPassword"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(AdminResetPasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await users.ResetPasswordAsync(model.Id, model.NewPassword);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã đặt lại mật khẩu tài khoản.";
        return RedirectToAction(nameof(Index));
    }
}

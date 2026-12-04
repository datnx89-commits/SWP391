using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

[Authorize]
public sealed class DashboardController(IAdminUserService users) : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("ROLE_ADMINISTRATOR")) return RedirectToAction(nameof(Admin));
        if (User.IsInRole("ROLE_SUBJECT_MANAGER")) return RedirectToAction(nameof(SubjectManager));
        if (User.IsInRole("ROLE_LECTURER")) return RedirectToAction(nameof(Lecturer));
        if (User.IsInRole("ROLE_STUDENT")) return RedirectToAction(nameof(Student));
        return Forbid();
    }

    [HttpGet("/Admin"), HttpGet("/Admin/Dashboard"), HttpGet("/Admin/Dashboard/Index")]
    [Authorize(Roles = "ROLE_ADMINISTRATOR")]
    public async Task<IActionResult> Admin() => View(await users.GetStatsAsync());

    [Authorize(Roles = "ROLE_SUBJECT_MANAGER")]
    public IActionResult SubjectManager() => View("Role", "Subject Manager");

    [Authorize(Roles = "ROLE_LECTURER")]
    public IActionResult Lecturer() => RedirectToAction("Dashboard", "Lecturer");

    [Authorize(Roles = "ROLE_STUDENT")]
    public IActionResult Student() => View("Role", "Sinh viên");
}

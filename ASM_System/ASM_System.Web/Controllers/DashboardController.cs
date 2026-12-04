using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

[Authorize]
public sealed class DashboardController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("ROLE_ADMINISTRATOR"))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (User.IsInRole("ROLE_SUBJECT_MANAGER")) return RedirectToAction(nameof(SubjectManager));
        if (User.IsInRole("ROLE_LECTURER")) return RedirectToAction(nameof(Lecturer));
        if (User.IsInRole("ROLE_STUDENT")) return RedirectToAction(nameof(Student));
        return Forbid();
    }

    [Authorize(Roles = "ROLE_SUBJECT_MANAGER")]
    public IActionResult SubjectManager() => View("Role", "Subject Manager");

    [Authorize(Roles = "ROLE_LECTURER")]
    public IActionResult Lecturer() => View("Role", "Giảng viên");

    [Authorize(Roles = "ROLE_STUDENT")]
    public IActionResult Student() => View("Role", "Sinh viên");
}

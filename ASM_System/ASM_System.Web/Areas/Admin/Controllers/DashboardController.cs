using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "ROLE_ADMINISTRATOR")]
public sealed class DashboardController(IAdminUserService users) : Controller
{
    public async Task<IActionResult> Index() => View(await users.GetStatsAsync());
}

using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Web.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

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
}

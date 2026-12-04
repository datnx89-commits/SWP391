using System.Security.Claims;
using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Web.Models.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

[Authorize]
public sealed class ProfileController(IProfileService profiles) : Controller
{
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await profiles.GetProfileAsync(UserId);
        if (user is null) return NotFound();
        return View(new ProfileModel { FullName = user.FullName, Phone = user.Phone,
            Address = user.Address, Bio = user.Bio, AvatarUrl = user.AvatarUrl });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Index(ProfileModel model)
    {
        if (!ModelState.IsValid) return View(model);
        await using var avatar = model.AvatarFile?.OpenReadStream();
        var result = await profiles.UpdateProfileAsync(UserId,
            new ProfileUpdate(model.FullName, model.Phone, model.Address, model.Bio),
            avatar, HttpContext.RequestAborted);
        if (!result.Success)
        {
            ModelState.AddModelError(model.AvatarFile is null ? "" : nameof(model.AvatarFile), result.Error!);
            model.AvatarUrl = (await profiles.GetProfileAsync(UserId))?.AvatarUrl;
            return View(model);
        }
        TempData["Message"] = "Đã cập nhật hồ sơ.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet] public IActionResult ChangePassword() => View(new ChangePasswordModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await profiles.ChangePasswordAsync(UserId, model.CurrentPassword, model.NewPassword);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã đổi mật khẩu.";
        return RedirectToAction(nameof(Index));
    }
}

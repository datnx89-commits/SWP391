using System.Security.Claims;
using ASM_System.Application.Accounts;
using ASM_System.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.Web.Controllers;

[Authorize]
public sealed class ProfileController(IAccountService accounts, IAvatarStorage avatars) : Controller
{
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await accounts.GetProfileAsync(UserId);
        if (user is null) return NotFound();
        return View(new ProfileModel { FullName = user.FullName, Phone = user.Phone,
            Address = user.Address, Bio = user.Bio, AvatarUrl = user.AvatarUrl });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> Index(ProfileModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var current = await accounts.GetProfileAsync(UserId);
        if (current is null) return NotFound();
        var avatarUrl = current.AvatarUrl;
        if (model.AvatarFile is not null)
        {
            await using var stream = model.AvatarFile.OpenReadStream();
            var upload = await avatars.SaveAsync(stream, HttpContext.RequestAborted);
            if (!upload.Success)
            {
                ModelState.AddModelError(nameof(model.AvatarFile), upload.Error!);
                model.AvatarUrl = avatarUrl;
                return View(model);
            }
            avatarUrl = upload.Value;
        }
        var result = await accounts.UpdateProfileAsync(UserId,
            new ProfileUpdate(model.FullName, model.Phone, model.Address, model.Bio, avatarUrl));
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã cập nhật hồ sơ.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet] public IActionResult ChangePassword() => View(new ChangePasswordModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await accounts.ChangePasswordAsync(UserId, model.CurrentPassword, model.NewPassword);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã đổi mật khẩu.";
        return RedirectToAction(nameof(Index));
    }
}

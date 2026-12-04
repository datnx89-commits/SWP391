using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Web.Models.Account;
using ASM_System.Web.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ASM_System.Web.Controllers;

public sealed class AccountController(IAccountAuthenticationService authentication,
    IRegistrationService registration, IPasswordResetService passwordReset,
    IAccountSessionService sessions, IEmailLinkService emailLinks) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied() => View();

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) { ViewData["ReturnUrl"] = returnUrl; return View(new LoginModel()); }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await authentication.LoginAsync(model.Identifier, model.Password);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        await sessions.SignInAsync(HttpContext, result.Value!);
        if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl!);
        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await sessions.SignOutAsync(HttpContext);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet] public IActionResult Register() => View(new RegisterModel());

    [AllowAnonymous, HttpGet] public IActionResult ResendVerification() => View(new EmailModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResendVerification(EmailModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var url = emailLinks.Create(Url.Action(nameof(VerifyEmail), "Account"));
        if (url is null) { ModelState.AddModelError("", "Chưa cấu hình App:PublicBaseUrl hợp lệ."); return View(model); }
        var result = await registration.ResendVerificationAsync(model.Email, url);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Nếu tài khoản đang chờ xác thực, email mới đã được gửi.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var url = emailLinks.Create(Url.Action(nameof(VerifyEmail), "Account"));
        if (url is null) { ModelState.AddModelError("", "Chưa cấu hình App:PublicBaseUrl hợp lệ."); return View(model); }
        var result = await registration.RegisterAsync(new RegisterRequest(model.Username, model.Email, model.Password, model.FullName), url);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Tài khoản đã được tạo. Hãy kiểm tra email để xác thực.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> VerifyEmail(string token)
    {
        var result = await registration.VerifyEmailAsync(token);
        TempData["Message"] = result.Success ? "Email đã được xác thực. Bạn có thể đăng nhập." : result.Error;
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet] public IActionResult ForgotPassword() => View(new EmailModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(EmailModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var url = emailLinks.Create(Url.Action(nameof(ResetPassword), "Account"));
        if (url is null) { ModelState.AddModelError("", "Chưa cấu hình App:PublicBaseUrl hợp lệ."); return View(model); }
        var result = await passwordReset.RequestPasswordResetAsync(model.Email, url);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Nếu tài khoản tồn tại, liên kết đặt lại mật khẩu đã được gửi.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ResetPassword(string token) => View(new ResetPasswordModel { Token = token });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await passwordReset.ResetPasswordAsync(model.Token, model.NewPassword);
        if (!result.Success) { ModelState.AddModelError("", result.Error!); return View(model); }
        TempData["Message"] = "Đã đặt lại mật khẩu.";
        return RedirectToAction(nameof(Login));
    }
}

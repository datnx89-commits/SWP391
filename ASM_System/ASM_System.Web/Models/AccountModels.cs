using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ASM_System.Web.Models;

public sealed class LoginModel
{
    [Required, Display(Name = "Tên đăng nhập hoặc email")]
    public string Identifier { get; set; } = "";
    [Required, DataType(DataType.Password), Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";
}

public sealed class RegisterModel
{
    [Required, StringLength(15, MinimumLength = 5), Display(Name = "Tên đăng nhập")]
    public string Username { get; set; } = "";
    [Required, EmailAddress, Display(Name = "Email")]
    public string Email { get; set; } = "";
    [Required, StringLength(200), Display(Name = "Họ tên")]
    public string FullName { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";
}

public sealed class EmailModel
{
    [Required, EmailAddress, Display(Name = "Email")]
    public string Email { get; set; } = "";
}

public sealed class ResetPasswordModel
{
    [Required] public string Token { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";
}

public sealed class ProfileModel
{
    [Required, StringLength(200), Display(Name = "Họ tên")]
    public string FullName { get; set; } = "";
    [StringLength(30), Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }
    [StringLength(500), Display(Name = "Địa chỉ")]
    public string? Address { get; set; }
    [StringLength(1000), Display(Name = "Tiểu sử")]
    public string? Bio { get; set; }
    [Display(Name = "Ảnh đại diện")]
    public string? AvatarUrl { get; set; }
    [Display(Name = "Tải ảnh đại diện (JPEG, PNG hoặc WebP; tối đa 2 MB)")]
    public IFormFile? AvatarFile { get; set; }
}

public sealed class ChangePasswordModel
{
    [Required, DataType(DataType.Password), Display(Name = "Mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";
}

public sealed class AdminCreateUserModel
{
    [Required, StringLength(15, MinimumLength = 5)] public string Username { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string FullName { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "ROLE_STUDENT";
}

public sealed class AdminEditUserModel
{
    public long Id { get; set; }
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string FullName { get; set; } = "";
    [Required] public string Role { get; set; } = "ROLE_STUDENT";
}

public sealed class AdminResetPasswordModel
{
    public long Id { get; set; }
    [Required, MinLength(12), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
}

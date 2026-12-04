using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.Account;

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

using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.Account;

public sealed class LoginModel
{
    [Required, Display(Name = "Tên đăng nhập hoặc email")]
    public string Identifier { get; set; } = "";
    [Required, DataType(DataType.Password), Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";
}

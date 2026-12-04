using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.Account;

public sealed class ResetPasswordModel
{
    [Required] public string Token { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";
}

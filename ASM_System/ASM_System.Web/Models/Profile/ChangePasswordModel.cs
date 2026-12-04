using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.Profile;

public sealed class ChangePasswordModel
{
    [Required, DataType(DataType.Password), Display(Name = "Mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password), Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";
}

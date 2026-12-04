using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.AdminUsers;

public sealed class AdminResetPasswordModel
{
    public long Id { get; set; }
    [Required, MinLength(12), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
}

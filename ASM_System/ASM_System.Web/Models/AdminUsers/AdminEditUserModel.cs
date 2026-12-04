using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.AdminUsers;

public sealed class AdminEditUserModel
{
    public long Id { get; set; }
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string FullName { get; set; } = "";
    [Required] public string Role { get; set; } = "ROLE_STUDENT";
}

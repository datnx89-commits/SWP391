using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.AdminUsers;

public sealed class AdminCreateUserModel
{
    [Required, StringLength(15, MinimumLength = 5)] public string Username { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(200)] public string FullName { get; set; } = "";
    [Required, MinLength(12), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required] public string Role { get; set; } = "ROLE_STUDENT";
}

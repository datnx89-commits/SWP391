using System.ComponentModel.DataAnnotations;

namespace ASM_System.Web.Models.Account;

public sealed class EmailModel
{
    [Required, EmailAddress, Display(Name = "Email")]
    public string Email { get; set; } = "";
}

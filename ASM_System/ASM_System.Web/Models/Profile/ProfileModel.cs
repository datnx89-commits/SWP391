using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ASM_System.Web.Models.Profile;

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

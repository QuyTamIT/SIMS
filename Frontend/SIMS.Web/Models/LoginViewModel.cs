using System.ComponentModel.DataAnnotations;

namespace SIMS.Web.Models;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256, ErrorMessage = "Email không được vượt quá 256 ký tự.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(1024, ErrorMessage = "Mật khẩu không được vượt quá 1024 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;

    [StringLength(2048, ErrorMessage = "Đường dẫn trở về không hợp lệ.")]
    public string? ReturnUrl { get; set; }
}

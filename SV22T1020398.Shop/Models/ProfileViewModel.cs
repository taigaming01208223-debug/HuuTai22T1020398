using System.ComponentModel.DataAnnotations;

namespace SV22T1020398.Shop.Models
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Họ tên không được để trống")]
        public string CustomerName { get; set; } = "";

        public string? ContactName { get; set; }

        public string? Phone { get; set; }

        public string? Address { get; set; }

        public string? Province { get; set; }

        // Phần đổi mật khẩu
        [DataType(DataType.Password)]
        public string? OldPassword { get; set; }

        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string? ConfirmPassword { get; set; }
    }
}
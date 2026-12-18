using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models.Dto
{
    public class UserDto
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string LoginId { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Name { get; set; }

        [MaxLength(50)]
        public string? Role { get; set; }
    }

    public class CreateUserDto
    {
        [Required(ErrorMessage ="ログインIDは必須です。")]
        [MaxLength(100)]
        public string LoginId { get; set; } = string.Empty;

        [Required(ErrorMessage ="パスワードは必須です。")]
        // API 側の PlainPassword.MinNewPasswordLength と揃える
        [MinLength(8, ErrorMessage = "パスワードは8文字以上で入力してください。"), MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage ="表示名は必須です。")]
        [MaxLength(100)]
        public string? Name { get; set; }

        [MaxLength(50)]
        public string? Role { get; set; } = "ROLE_WORKER";

        public string? UpdateUserName { get; set; }
    }

    public class EditUserDto
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string LoginId { get; set; } = string.Empty;

        // API 側の PlainPassword.MinNewPasswordLength と揃える
        [MinLength(8, ErrorMessage = "パスワードは8文字以上で入力してください。"), MaxLength(100)]
        public string? NewPassword { get; set; }

        [MaxLength(100)]
        public string? Name { get; set; }

        [MaxLength(50)]
        public string? Role { get; set; }

        public string? UpdateUserName { get; set; }
    }

}

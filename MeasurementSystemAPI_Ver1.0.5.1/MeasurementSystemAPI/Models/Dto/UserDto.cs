using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models.Dto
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
        [Required, MaxLength(100)]
        public string LoginId { get; set; } = string.Empty;

        // 文字数などの規則は PlainPassword（MeasurementSystem.Domain）が検査する
        [Required, MaxLength(100)]
        public string Password { get; set; } = string.Empty;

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

        // 文字数などの規則は PlainPassword（MeasurementSystem.Domain）が検査する
        [MaxLength(100)]
        public string? NewPassword { get; set; }

        [MaxLength(100)]
        public string? Name { get; set; }

        [MaxLength(50)]
        public string? Role { get; set; }

        public string? UpdateUserName { get; set; }
    }

}

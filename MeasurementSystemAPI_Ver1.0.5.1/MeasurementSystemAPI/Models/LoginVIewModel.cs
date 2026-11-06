using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models
{
    public class LoginViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "ユーザー名は必須です")]
        public string? UserName { get; set; }

        [Required(ErrorMessage = "パスワードは必須です")]
        public string? Password { get; set; }

        public string? Token { get; set; }

        public string? UserRole { get; set; }
    }
}

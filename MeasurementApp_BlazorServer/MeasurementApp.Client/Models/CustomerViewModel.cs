using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class CustomerViewModel
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage ="顧客名は必須です。")]
        [MinLength(1)]
        public string Name { get; set; } = null!;

        public String UpdateDateTime { get; set; } = string.Empty;
    }

}

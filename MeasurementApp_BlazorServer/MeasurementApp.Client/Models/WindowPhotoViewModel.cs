using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class WindowPhotoViewModel
    {
        public int Id { get; set; }
        public int WindowNumberId { get; set; }
        public string? PhotoUrl { get; set; } = String.Empty;   // 写真(オリジナルサイズのURLを格納)
        public bool DeleteFlag { get; set; }
        public String InsertUser { get; set; } = String.Empty;
        public String InsertDateTime { get; set; } = String.Empty;
        public String UpdateUser { get; set; } = String.Empty;
        public String UpdateDateTime { get; set; } = String.Empty;

        public string? Image { get; set; } = String.Empty;      // 写真データ(Base64)
    }

}

using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models
{
    public class FloorPdfViewModel
    {
        public int Id { get; set; }
        public int FloorId { get; set; }
        public String? FileName { get; set; }
        public DateTime UploadedAt { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class BuildingViewModel
    {
        public int Id { get; set; }

        [Range(1, 999, ErrorMessage = "棟番号は1〜999で入力してください。")]
        public int BuildingNumber { get; set; }

        // 任意
        public String? BuildingName { get; set; }

        public String? UpdateDateTime { get; set; }
    }

}

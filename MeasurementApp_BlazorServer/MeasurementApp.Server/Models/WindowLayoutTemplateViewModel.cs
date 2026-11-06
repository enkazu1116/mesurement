using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class WindowLayoutTemplateViewModel
    {
        public int Id { get; set; }

        // テンプレが所属する単位（必要なら OrgId 等に変えてOK）
        public int BuildingId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public int WallNumber { get; set; }
        public int EntrancePositionNumber { get; set; }

        public bool DeleteFlag { get; set; }

        public string InsertUser { get; set; } = string.Empty;
        public string InsertDateTime { get; set; } = string.Empty;

        public string UpdateUser { get; set; } = string.Empty;
        public string UpdateDateTime { get; set; } = string.Empty;

        public List<WindowLayoutTemplateItemViewModel> Items { get; set; } = new();
    }
}

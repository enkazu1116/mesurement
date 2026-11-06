using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class WindowLayoutTemplateItemViewModel
    {
        public int Id { get; set; }
        public int TemplateId { get; set; }

        // 既存 WindowNumberViewModel に合わせた最小構成（配置に必要なもの）
        public int WallNumber { get; set; }
        public int PositionNumber { get; set; }   // 壁上の位置（1..segments）
        public string WindowNumber { get; set; } = string.Empty; // 表示用（A-1等）※不要なら空でOK

        public bool DeleteFlag { get; set; }

        public string InsertUser { get; set; } = string.Empty;
        public string InsertDateTime { get; set; } = string.Empty;

        public string UpdateUser { get; set; } = string.Empty;
        public string UpdateDateTime { get; set; } = string.Empty;
    }
}

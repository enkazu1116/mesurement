using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class SiteViewModel
    {
        public int Id { get; set; }

        // 任意
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "現場名は必須です。")]
        [MinLength(1, ErrorMessage = "現場名は1文字以上で入力してください。")]
        public string Name { get; set; } = string.Empty;
        /// <summary>
        /// 完工フラグ（true: 完工, false: 進行中）
        /// </summary>
        public bool Complete { get; set; }

        public String? UpdateDateTime { get; set; }
    }

}

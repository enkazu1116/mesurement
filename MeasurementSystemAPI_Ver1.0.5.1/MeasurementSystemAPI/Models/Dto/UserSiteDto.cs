using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models.Dto
{
    public class UserSite
    {
        public int UserId { get; set; }
        public int SiteId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

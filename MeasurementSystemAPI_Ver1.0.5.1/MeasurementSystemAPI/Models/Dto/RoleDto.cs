using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models.Dto
{
    public class RoleDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}

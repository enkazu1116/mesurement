using System.ComponentModel.DataAnnotations;

namespace MeasurementApp.Models
{
    public class FloorPlanViewModel
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public int WallNumber { get; set; }
        public int EntrancePositionNumber { get; set; }
        public String Name { get; set; } = String.Empty;
        public bool DeleteFlag { get; set; }
        public String InsertUser { get; set; } = null!;
        public String InsertDateTime { get; set; } = String.Empty;
        public String UpdateUser { get; set; } = null!;
        public String UpdateDateTime { get; set; } = String.Empty;
        public virtual List<WindowNumberViewModel> Windows { get; set; } = new List<WindowNumberViewModel>();
        public virtual List<DisabledCellViewModel> DisabledCells { get; set; } = new List<DisabledCellViewModel>();
    }

}

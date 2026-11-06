using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models;

public partial class FloorViewModel
{
    public int Id { get; set; }

    public int FloorNumber { get; set; }

    public String? UpdateDateTime { get; set; }

    public virtual List<RoomViewModel> Rooms { get; set; } = new List<RoomViewModel>();

    public bool HasPdf { get; set; } = false;

    public string? OriginalFilename { get; set; } = null;
}

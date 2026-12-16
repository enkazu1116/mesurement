namespace MeasurementSystemAPI.Models;

public partial class RoomViewModel
{
    public int Id { get; set; }

    public int RoomNumber { get; set; }

    public int CompleteNum { get; set; }

    public int WindowNum { get; set; }

    public String UpdateDateTime { get; set; } = string.Empty;
}

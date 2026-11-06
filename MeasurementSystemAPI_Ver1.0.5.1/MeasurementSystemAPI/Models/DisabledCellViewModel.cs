namespace MeasurementSystemAPI.Models;

public partial class DisabledCellViewModel
{
    public int Id { get; set; }
    public int RowNumber { get; set; }
    public int ColNumber { get; set; }
    public bool DeleteFlag { get; set; }
}

namespace MeasurementSystemAPI.Models;

public partial class WindowNumberViewModel
{
    public int Id { get; set; }
    public int FloorPlanId { get; set; }
    public int WindowNumber { get; set; }
    public string? ModelNumber { get; set; }

    // 既存配置互換用
    public int WallNumber { get; set; }
    public int PositionNumber { get; set; }

    // 旧UI互換用
    public int? PlacementId { get; set; }
    public int LineType { get; set; }
    public int LineNumber { get; set; }

    // 新仕様（5×5マスの外周線配置）
    public int CellRow { get; set; }
    public int CellCol { get; set; }
    public int EdgeType { get; set; }
    public int PositionIndex { get; set; }

    public bool CompleteFlag { get; set; }
    public bool DeleteFlag { get; set; }
}

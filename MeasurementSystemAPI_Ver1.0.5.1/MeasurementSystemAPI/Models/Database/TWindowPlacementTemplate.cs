using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class TWindowPlacementTemplate
{
    public int Id { get; set; }
    public int WindowNumberTemplateId { get; set; }
    public int CellRow { get; set; }
    public int CellCol { get; set; }
    public int EdgeType { get; set; }
    public int PositionIndex { get; set; }
    public bool DeleteFlag { get; set; }
    public string InsertUser { get; set; } = null!;
    public DateTime InsertDateTime { get; set; }
    public string UpdateUser { get; set; } = null!;
    public DateTime UpdateDateTime { get; set; }
    public virtual MWindowNumberTemplate WindowNumberTemplate { get; set; } = null!;
}

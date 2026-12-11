using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MWindowNumberTemplate
{
    public int Id { get; set; }

    public int FloorPlanTemplateId { get; set; }

    public int WallNumber { get; set; }

    public int PositionNumber { get; set; }

    public int WindowNumber { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual MFloorPlanTemplate FloorPlanTemplate { get; set; } = null!;

    public virtual ICollection<TWindowPlacementTemplate> TWindowPlacementTemplates { get; set; } = new List<TWindowPlacementTemplate>();
}

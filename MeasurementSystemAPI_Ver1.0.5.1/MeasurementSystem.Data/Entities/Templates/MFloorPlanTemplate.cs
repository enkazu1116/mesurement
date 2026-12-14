using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MFloorPlanTemplate
{
    public int Id { get; set; }

    public int WallNumber { get; set; }

    public int EntrancePositionNumber { get; set; }

    public string FloorPlanTemplateName { get; set; } = null!;

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual ICollection<MWindowNumberTemplate> MWindowNumberTemplates { get; set; } = new List<MWindowNumberTemplate>();
}

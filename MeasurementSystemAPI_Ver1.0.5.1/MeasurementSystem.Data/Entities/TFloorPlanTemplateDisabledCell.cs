using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class TFloorPlanTemplateDisabledCell
{
    public int Id { get; set; }

    public int FloorPlanTemplateId { get; set; }

    public int RowNumber { get; set; }

    public int ColNumber { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }
}

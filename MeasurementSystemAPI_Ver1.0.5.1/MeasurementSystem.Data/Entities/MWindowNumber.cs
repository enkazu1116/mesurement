using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MWindowNumber
{
    public int Id { get; set; }

    public int FloorPlanId { get; set; }

    public int WindowNumber { get; set; }

    public int WallNumber { get; set; }

    public int PositionNumber { get; set; }

    public bool CompleteFlag { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual MFloorPlan FloorPlan { get; set; } = null!;

    public virtual ICollection<TWindowPhoto> TWindowPhotos { get; set; } = new List<TWindowPhoto>();

    public virtual ICollection<TWindowPlacement> TWindowPlacements { get; set; } = new List<TWindowPlacement>();
}

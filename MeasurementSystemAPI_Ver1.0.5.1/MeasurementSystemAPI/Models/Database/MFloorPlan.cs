using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MFloorPlan
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public int WallNumber { get; set; }

    public int EntrancePositionNumber { get; set; }

    public string Name { get; set; } = null!;

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual ICollection<MWindowNumber> MWindowNumbers { get; set; } = new List<MWindowNumber>();

    public virtual MRoom Room { get; set; } = null!;
}

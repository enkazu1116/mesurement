using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MRoom
{
    public int Id { get; set; }

    public int FloorId { get; set; }

    public int RoomNumber { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual MFloor Floor { get; set; } = null!;

    public virtual ICollection<MFloorPlan> MFloorPlans { get; set; } = new List<MFloorPlan>();
}

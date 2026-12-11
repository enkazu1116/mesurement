using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MFloor
{
    public int Id { get; set; }

    public int BuildingId { get; set; }

    public int FloorNumber { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual MBuilding Building { get; set; } = null!;

    public virtual ICollection<MRoom> MRooms { get; set; } = new List<MRoom>();
}

using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MBuilding
{
    public int Id { get; set; }

    public int SiteId { get; set; }

    public int BuildingNumber { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public string? BuildingName { get; set; }

    public virtual ICollection<MFloor> MFloors { get; set; } = new List<MFloor>();

    public virtual MSite Site { get; set; } = null!;
}

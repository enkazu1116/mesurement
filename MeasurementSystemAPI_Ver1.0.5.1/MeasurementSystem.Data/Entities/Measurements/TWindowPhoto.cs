using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class TWindowPhoto
{
    public int Id { get; set; }

    public int WindowNumberId { get; set; }

    public string FileName { get; set; } = null!;

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual MWindowNumber WindowNumber { get; set; } = null!;
}

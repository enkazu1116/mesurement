using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MSashManufacturer
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }
}

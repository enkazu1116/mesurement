using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class TFloorPdf
{
    public int Id { get; set; }

    public int FloorId { get; set; }

    public bool DeleteFlag { get; set; }

    public string Filename { get; set; } = null!;

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public string? OriginalFilename { get; set; } = null!;
}

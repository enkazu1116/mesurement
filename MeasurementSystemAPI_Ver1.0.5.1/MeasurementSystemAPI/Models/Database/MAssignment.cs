using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MAssignment
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int SiteId { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual MSite Site { get; set; } = null!;

    public virtual MUser User { get; set; } = null!;
}

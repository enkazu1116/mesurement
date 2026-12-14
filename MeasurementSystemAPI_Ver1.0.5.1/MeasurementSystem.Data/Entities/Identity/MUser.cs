using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MUser
{
    public int Id { get; set; }

    public string LoginId { get; set; } = null!;

    public string Name { get; set; } = null!;

    public string Password { get; set; } = null!;

    public int RoleId { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual ICollection<MAssignment> MAssignments { get; set; } = new List<MAssignment>();

    public virtual MRole Role { get; set; } = null!;
}

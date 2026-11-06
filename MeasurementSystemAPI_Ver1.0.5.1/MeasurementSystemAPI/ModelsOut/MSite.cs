using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.ModelsOut;

public partial class MSite
{
    public int Id { get; set; }

    public string? Code { get; set; }

    public int CustomerId { get; set; }

    public string Name { get; set; } = null!;

    public string? PostalCode { get; set; }

    public string? Prefectures { get; set; }

    public string? Municipalities { get; set; }

    public string? StreetAddress { get; set; }

    public string? BuildingName { get; set; }

    public string? ManagerName { get; set; }

    public string? SiteStatus { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public bool Complete { get; set; }

    public virtual MCustomer Customer { get; set; } = null!;

    public virtual ICollection<MAssignment> MAssignments { get; set; } = new List<MAssignment>();

    public virtual ICollection<MBuilding> MBuildings { get; set; } = new List<MBuilding>();
}

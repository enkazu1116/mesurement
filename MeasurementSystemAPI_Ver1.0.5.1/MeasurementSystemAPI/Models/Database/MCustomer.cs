using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MCustomer
{
    public int Id { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; } = null!;

    public string? RepresentativeName { get; set; }

    public string? PostalCode { get; set; }

    public string? Prefectures { get; set; }

    public string? Municipalities { get; set; }

    public string? StreetAddress { get; set; }

    public string? BuildingName { get; set; }

    public string? PhoneNumber { get; set; }

    public bool DeleteFlag { get; set; }

    public string InsertUser { get; set; } = null!;

    public DateTime InsertDateTime { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public virtual ICollection<MSite> MSites { get; set; } = new List<MSite>();
}

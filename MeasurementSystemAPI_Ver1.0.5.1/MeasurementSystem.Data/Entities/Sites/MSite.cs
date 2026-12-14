using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class MSite
{
    public int Id { get; set; }

    public string? Code { get; set; } = null!;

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


    // デフォルトコンストラクタ
    public MSite()
    {
    }

    // コピーコンストラクタ
    public MSite(MSite other)
    {
        Id = other.Id;
        Code = other.Code;
        CustomerId = other.CustomerId;
        Name = other.Name;
        PostalCode = other.PostalCode;
        Prefectures = other.Prefectures;
        Municipalities = other.Municipalities;
        StreetAddress = other.StreetAddress;
        BuildingName = other.BuildingName;
        ManagerName = other.ManagerName;
        SiteStatus = other.SiteStatus;
        DeleteFlag = other.DeleteFlag;

        InsertUser = other.InsertUser;
        InsertDateTime = other.InsertDateTime;
        UpdateUser = other.UpdateUser;
        UpdateDateTime = other.UpdateDateTime;

        // ナビゲーションプロパティ
        Customer = other.Customer; // 参照コピー（必要なら new MCustomer(other.Customer) とする）

        // コレクションは新しいリストに詰め直し（浅いコピー）
        MAssignments = new List<MAssignment>(other.MAssignments);
        MBuildings = new List<MBuilding>(other.MBuildings);
    }
}

using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace MeasurementSystemAPI;

public partial class ApplicationDbContext : DbContext
{
    public ApplicationDbContext()
    {
    }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Identity
    public virtual DbSet<MRole> MRoles { get; set; }
    public virtual DbSet<MUser> MUsers { get; set; }
    public virtual DbSet<MAssignment> MAssignments { get; set; }

    // Sites
    public virtual DbSet<MCustomer> MCustomers { get; set; }
    public virtual DbSet<MSite> MSites { get; set; }
    public virtual DbSet<MBuilding> MBuildings { get; set; }
    public virtual DbSet<MFloor> MFloors { get; set; }
    public virtual DbSet<TFloorPdf> TFloorPdfs { get; set; }
    public virtual DbSet<MRoom> MRooms { get; set; }
    public virtual DbSet<MFloorPlan> MFloorPlans { get; set; }
    public virtual DbSet<TFloorPlanDisabledCell> TFloorPlanDisabledCells { get; set; }
    public virtual DbSet<MWindowNumber> MWindowNumbers { get; set; }

    // Templates
    public virtual DbSet<MFloorPlanTemplate> MFloorPlanTemplates { get; set; }
    public virtual DbSet<TFloorPlanTemplateDisabledCell> TFloorPlanTemplateDisabledCells { get; set; }
    public virtual DbSet<MWindowNumberTemplate> MWindowNumberTemplates { get; set; }
    public virtual DbSet<TWindowPlacementTemplate> TWindowPlacementTemplates { get; set; }

    // Measurements
    public virtual DbSet<TWindowDetail> TWindowDetails { get; set; }
    public virtual DbSet<TWindowPhoto> TWindowPhotos { get; set; }
    public virtual DbSet<TWindowPlacement> TWindowPlacements { get; set; }

    // Shared
    public virtual DbSet<MCode> MCodes { get; set; }
    public virtual DbSet<MSashManufacturer> MSashManufacturers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

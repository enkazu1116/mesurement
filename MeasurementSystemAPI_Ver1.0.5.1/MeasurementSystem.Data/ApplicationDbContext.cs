using System;
using System.Collections.Generic;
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

    public virtual DbSet<MAssignment> MAssignments { get; set; }

    public virtual DbSet<MBuilding> MBuildings { get; set; }

    public virtual DbSet<MCode> MCodes { get; set; }

    public virtual DbSet<MCustomer> MCustomers { get; set; }

    public virtual DbSet<MFloor> MFloors { get; set; }

    public virtual DbSet<MFloorPlan> MFloorPlans { get; set; }

    public virtual DbSet<MFloorPlanTemplate> MFloorPlanTemplates { get; set; }

    public virtual DbSet<MRole> MRoles { get; set; }

    public virtual DbSet<MRoom> MRooms { get; set; }

    public virtual DbSet<MSashManufacturer> MSashManufacturers { get; set; }

    public virtual DbSet<MSite> MSites { get; set; }

    public virtual DbSet<MUser> MUsers { get; set; }

    public virtual DbSet<MWindowNumber> MWindowNumbers { get; set; }

    public virtual DbSet<MWindowNumberTemplate> MWindowNumberTemplates { get; set; }

    public virtual DbSet<TFloorPdf> TFloorPdfs { get; set; }

    public virtual DbSet<TFloorPlanDisabledCell> TFloorPlanDisabledCells { get; set; }

    public virtual DbSet<TFloorPlanTemplateDisabledCell> TFloorPlanTemplateDisabledCells { get; set; }

    public virtual DbSet<TWindowDetail> TWindowDetails { get; set; }

    public virtual DbSet<TWindowPhoto> TWindowPhotos { get; set; }

    public virtual DbSet<TWindowPlacement> TWindowPlacements { get; set; }

    public virtual DbSet<TWindowPlacementTemplate> TWindowPlacementTemplates { get; set; }

//    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//        => optionsBuilder.UseNpgsql("Host=localhost;Database=mss_db;Username=postgres;Password=");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MAssignment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_assignment_pkey");

            entity.ToTable("m_assignment");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.SiteId).HasColumnName("site_id");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.Site).WithMany(p => p.MAssignments)
                .HasForeignKey(d => d.SiteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_assignment_site");

            entity.HasOne(d => d.User).WithMany(p => p.MAssignments)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_assignment_user");
        });

        modelBuilder.Entity<MBuilding>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_building_pkey");

            entity.ToTable("m_building");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.BuildingName)
                .HasMaxLength(64)
                .HasColumnName("building_name");
            entity.Property(e => e.BuildingNumber).HasColumnName("building_number");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.SiteId).HasColumnName("site_id");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Site).WithMany(p => p.MBuildings)
                .HasForeignKey(d => d.SiteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_building_site");
        });

        modelBuilder.Entity<MCode>(entity =>
        {
            entity.HasKey(e => new { e.Type, e.Value }).HasName("m_code_pkey");

            entity.ToTable("m_code");

            entity.Property(e => e.Type)
                .HasMaxLength(32)
                .HasColumnName("type");
            entity.Property(e => e.Value)
                .HasMaxLength(3)
                .HasColumnName("value");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.Name)
                .HasMaxLength(32)
                .HasColumnName("name");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<MCustomer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_customer_pkey");

            entity.ToTable("m_customer");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.BuildingName)
                .HasMaxLength(64)
                .HasColumnName("building_name");
            entity.Property(e => e.Code)
                .HasMaxLength(32)
                .HasColumnName("code");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.Municipalities)
                .HasMaxLength(64)
                .HasColumnName("municipalities");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(32)
                .HasColumnName("phone_number");
            entity.Property(e => e.PostalCode)
                .HasMaxLength(7)
                .HasColumnName("postal_code");
            entity.Property(e => e.Prefectures)
                .HasMaxLength(32)
                .HasColumnName("prefectures");
            entity.Property(e => e.RepresentativeName)
                .HasMaxLength(100)
                .HasColumnName("representative_name");
            entity.Property(e => e.StreetAddress)
                .HasMaxLength(32)
                .HasColumnName("street_address");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<MFloor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_floor_pkey");

            entity.ToTable("m_floor");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.BuildingId).HasColumnName("building_id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.FloorNumber).HasColumnName("floor_number");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Building).WithMany(p => p.MFloors)
                .HasForeignKey(d => d.BuildingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_floor_building");
        });

        modelBuilder.Entity<MFloorPlan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_floor_plan_pkey");

            entity.ToTable("m_floor_plan");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.EntrancePositionNumber).HasColumnName("entrance_position_number");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.Name)
                .HasMaxLength(32)
                .HasColumnName("name");
            entity.Property(e => e.RoomId).HasColumnName("room_id");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WallNumber).HasColumnName("wall_number");

            entity.HasOne(d => d.Room).WithMany(p => p.MFloorPlans)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_floor_plan_room");
        });

        modelBuilder.Entity<MFloorPlanTemplate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_floor_plan_template_pkey");

            entity.ToTable("m_floor_plan_template");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.EntrancePositionNumber).HasColumnName("entrance_position_number");
            entity.Property(e => e.FloorPlanTemplateName)
                .HasMaxLength(32)
                .HasColumnName("floor_plan_template_name");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WallNumber).HasColumnName("wall_number");
        });

        modelBuilder.Entity<MRole>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_role_pkey");

            entity.ToTable("m_role");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.Name)
                .HasMaxLength(32)
                .HasColumnName("name");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<MRoom>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_room_pkey");

            entity.ToTable("m_room");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.FloorId).HasColumnName("floor_id");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.RoomNumber).HasColumnName("room_number");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Floor).WithMany(p => p.MRooms)
                .HasForeignKey(d => d.FloorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_room_floor");
        });

        modelBuilder.Entity<MSashManufacturer>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_sash_manufacturer_pkey");

            entity.ToTable("m_sash_manufacturer");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.Name)
                .HasMaxLength(32)
                .HasColumnName("name");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<MSite>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_site_pkey");

            entity.ToTable("m_site");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.BuildingName)
                .HasMaxLength(64)
                .HasColumnName("building_name");
            entity.Property(e => e.Code)
                .HasMaxLength(32)
                .HasColumnName("code");
            entity.Property(e => e.Complete).HasColumnName("complete");
            entity.Property(e => e.CustomerId).HasColumnName("customer_id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.ManagerName)
                .HasMaxLength(100)
                .HasColumnName("manager_name");
            entity.Property(e => e.Municipalities)
                .HasMaxLength(64)
                .HasColumnName("municipalities");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.PostalCode)
                .HasMaxLength(7)
                .HasColumnName("postal_code");
            entity.Property(e => e.Prefectures)
                .HasMaxLength(32)
                .HasColumnName("prefectures");
            entity.Property(e => e.SiteStatus)
                .HasMaxLength(32)
                .HasColumnName("site_status");
            entity.Property(e => e.StreetAddress)
                .HasMaxLength(32)
                .HasColumnName("street_address");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Customer).WithMany(p => p.MSites)
                .HasForeignKey(d => d.CustomerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_site_customer");
        });

        modelBuilder.Entity<MUser>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_user_pkey");

            entity.ToTable("m_user");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.LoginId)
                .HasMaxLength(10)
                .HasColumnName("login_id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.Password)
                .HasMaxLength(100)
                .HasColumnName("password");
            entity.Property(e => e.RoleId).HasColumnName("role_id");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");

            entity.HasOne(d => d.Role).WithMany(p => p.MUsers)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_user_role");
        });

        modelBuilder.Entity<MWindowNumber>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_window_number_pkey");

            entity.ToTable("m_window_number");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CompleteFlag)
                .HasDefaultValue(false)
                .HasColumnName("complete_flag");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.FloorPlanId).HasColumnName("floor_plan_id");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.PositionNumber).HasColumnName("position_number");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WallNumber).HasColumnName("wall_number");
            entity.Property(e => e.WindowNumber).HasColumnName("window_number");

            entity.HasOne(d => d.FloorPlan).WithMany(p => p.MWindowNumbers)
                .HasForeignKey(d => d.FloorPlanId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_window_number_floor_plan");
        });

        modelBuilder.Entity<MWindowNumberTemplate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("m_window_number_template_pkey");

            entity.ToTable("m_window_number_template");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.FloorPlanTemplateId).HasColumnName("floor_plan_template_id");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.PositionNumber).HasColumnName("position_number");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WallNumber).HasColumnName("wall_number");
            entity.Property(e => e.WindowNumber).HasColumnName("window_number");

            entity.HasOne(d => d.FloorPlanTemplate).WithMany(p => p.MWindowNumberTemplates)
                .HasForeignKey(d => d.FloorPlanTemplateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_window_number_template_floor_plan_template");
        });

        modelBuilder.Entity<TFloorPdf>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_floor_pdf_pkey");

            entity.ToTable("t_floor_pdf");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag)
                .HasDefaultValue(false)
                .HasColumnName("delete_flag");
            entity.Property(e => e.Filename)
                .HasMaxLength(255)
                .HasColumnName("filename");
            entity.Property(e => e.FloorId).HasColumnName("floor_id");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.OriginalFilename)
                .HasMaxLength(255)
                .HasColumnName("original_filename");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<TFloorPlanDisabledCell>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_floor_plan_disabled_cell_pkey");

            entity.ToTable("t_floor_plan_disabled_cell");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ColNumber).HasColumnName("col_number");
            entity.Property(e => e.DeleteFlag)
                .HasDefaultValue(false)
                .HasColumnName("delete_flag");
            entity.Property(e => e.FloorPlanId).HasColumnName("floor_plan_id");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.RowNumber).HasColumnName("row_number");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<TFloorPlanTemplateDisabledCell>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_floor_plan_template_disabled_cell_pkey");

            entity.ToTable("t_floor_plan_template_disabled_cell");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ColNumber).HasColumnName("col_number");
            entity.Property(e => e.DeleteFlag)
                .HasDefaultValue(false)
                .HasColumnName("delete_flag");
            entity.Property(e => e.FloorPlanTemplateId).HasColumnName("floor_plan_template_id");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.RowNumber).HasColumnName("row_number");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
        });

        modelBuilder.Entity<TWindowDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_window_detail_pkey");

            entity.ToTable("t_window_detail");

            // 旧 DB は別テーブル名のシーケンス（t_window_number_id_seq）を流用していたが、
            // マイグレーションからは他テーブルと同じ identity 列として作成する
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.An).HasColumnName("an");
            entity.Property(e => e.BaggageStatus)
                .HasColumnType("character varying")
                .HasColumnName("baggage_status");
            entity.Property(e => e.BottomAngleAppearance).HasColumnName("bottom_angle_appearance");
            entity.Property(e => e.Chin).HasColumnName("chin");
            entity.Property(e => e.ChinSlope).HasColumnName("chin_slope");
            entity.Property(e => e.CrescentBelow).HasColumnName("crescent_below");
            entity.Property(e => e.Direction)
                .HasColumnType("character varying")
                .HasColumnName("direction");
            entity.Property(e => e.ExternalGrid)
                .HasColumnType("character varying")
                .HasColumnName("external_grid");
            entity.Property(e => e.ExternalHeight).HasColumnName("external_height");
            entity.Property(e => e.ExternalShiftBottom).HasColumnName("external_shift_bottom");
            entity.Property(e => e.ExternalShiftBottomframeBottom).HasColumnName("external_shift_bottomframe_bottom");
            entity.Property(e => e.ExternalShiftBottomframeTop).HasColumnName("external_shift_bottomframe_top");
            entity.Property(e => e.ExternalShiftLeft).HasColumnName("external_shift_left");
            entity.Property(e => e.ExternalShiftRight).HasColumnName("external_shift_right");
            entity.Property(e => e.ExternalShiftTop).HasColumnName("external_shift_top");
            entity.Property(e => e.FloorHeight).HasColumnName("floor_height");
            entity.Property(e => e.FrameEstimate).HasColumnName("frame_estimate");
            entity.Property(e => e.GTypeMesh1)
                .HasColumnType("character varying")
                .HasColumnName("g_type_mesh1");
            entity.Property(e => e.GTypeMesh2)
                .HasColumnType("character varying")
                .HasColumnName("g_type_mesh2");
            entity.Property(e => e.GTypeMesh3)
                .HasColumnType("character varying")
                .HasColumnName("g_type_mesh3");
            entity.Property(e => e.GdLeft).HasColumnName("gd_left");
            entity.Property(e => e.GdRight).HasColumnName("gd_right");
            entity.Property(e => e.GdUp).HasColumnName("gd_up");
            entity.Property(e => e.GdWateredgeEaves).HasColumnName("gd_wateredge_eaves");
            entity.Property(e => e.GdWateredgeOverhang).HasColumnName("gd_wateredge_overhang");
            entity.Property(e => e.Gh1).HasColumnName("gh1");
            entity.Property(e => e.Gh2).HasColumnName("gh2");
            entity.Property(e => e.Gh3).HasColumnName("gh3");
            entity.Property(e => e.Gw1).HasColumnName("gw1");
            entity.Property(e => e.Gw2).HasColumnName("gw2");
            entity.Property(e => e.Gw3).HasColumnName("gw3");
            entity.Property(e => e.H1).HasColumnName("h1");
            entity.Property(e => e.H2).HasColumnName("h2");
            entity.Property(e => e.H3).HasColumnName("h3");
            entity.Property(e => e.InternalMemberGap).HasColumnName("internal_member_gap");
            entity.Property(e => e.InternalPictureFrameFunction).HasColumnName("internal_picture_frame_function");
            entity.Property(e => e.InternalShiftBottom).HasColumnName("internal_shift_bottom");
            entity.Property(e => e.InternalShiftLeft).HasColumnName("internal_shift_left");
            entity.Property(e => e.InternalShiftRight).HasColumnName("internal_shift_right");
            entity.Property(e => e.InternalShiftTop).HasColumnName("internal_shift_top");
            entity.Property(e => e.Manufacturer)
                .HasMaxLength(32)
                .HasColumnName("manufacturer");
            entity.Property(e => e.ModelNumber)
                .HasColumnType("character varying")
                .HasColumnName("model_number");
            entity.Property(e => e.NakasanAbove).HasColumnName("nakasan_above");
            entity.Property(e => e.Nd11).HasColumnName("nd1_1");
            entity.Property(e => e.Nd12).HasColumnName("nd1_2");
            entity.Property(e => e.Nd21).HasColumnName("nd2_1");
            entity.Property(e => e.Nd22).HasColumnName("nd2_2");
            entity.Property(e => e.Nd31).HasColumnName("nd3_1");
            entity.Property(e => e.Nd32).HasColumnName("nd3_2");
            entity.Property(e => e.Nd41).HasColumnName("nd4_1");
            entity.Property(e => e.Nd42).HasColumnName("nd4_2");
            entity.Property(e => e.Nh1).HasColumnName("nh1");
            entity.Property(e => e.Nh2).HasColumnName("nh2");
            entity.Property(e => e.Nh3).HasColumnName("nh3");
            entity.Property(e => e.Nw1).HasColumnName("nw1");
            entity.Property(e => e.Nw2).HasColumnName("nw2");
            entity.Property(e => e.Nw3).HasColumnName("nw3");
            entity.Property(e => e.Remarks)
                .HasColumnType("character varying")
                .HasColumnName("remarks");
            entity.Property(e => e.ShojiInnerSash)
                .HasColumnType("character varying")
                .HasColumnName("shoji_inner_sash");
            entity.Property(e => e.ThreeWayAngleAppearance).HasColumnName("three_way_angle_appearance");
            entity.Property(e => e.Transom)
                .HasColumnType("character varying")
                .HasColumnName("transom");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.VentilationFanWithSmallWindow)
                .HasColumnType("character varying")
                .HasColumnName("ventilation_fan_with_small_window");
            entity.Property(e => e.Vertical1)
                .HasColumnType("character varying")
                .HasColumnName("vertical1");
            entity.Property(e => e.Vertical2)
                .HasColumnType("character varying")
                .HasColumnName("vertical2");
            entity.Property(e => e.W1).HasColumnName("w1");
            entity.Property(e => e.W2).HasColumnName("w2");
            entity.Property(e => e.W3).HasColumnName("w3");
            entity.Property(e => e.WacAc)
                .HasColumnType("character varying")
                .HasColumnName("wac_ac");
            entity.Property(e => e.WindowNumberId).HasColumnName("window_number_id");
            entity.Property(e => e.WindowType1)
                .HasColumnType("character varying")
                .HasColumnName("window_type1");
            entity.Property(e => e.WindowType2)
                .HasColumnType("character varying")
                .HasColumnName("window_type2");
            entity.Property(e => e.WindowType3)
                .HasColumnType("character varying")
                .HasColumnName("window_type3");
            entity.Property(e => e.Wm).HasColumnName("wm");
        });

        modelBuilder.Entity<TWindowPhoto>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_window_photo_pkey");

            entity.ToTable("t_window_photo");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
            entity.Property(e => e.FileName)
                .HasMaxLength(255)
                .HasColumnName("file_name");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WindowNumberId).HasColumnName("window_number_id");

            entity.HasOne(d => d.WindowNumber).WithMany(p => p.TWindowPhotos)
                .HasForeignKey(d => d.WindowNumberId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_window_number_photo");
        });

        modelBuilder.Entity<TWindowPlacement>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_window_placement_pkey");

            entity.ToTable("t_window_placement");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CellCol).HasColumnName("cell_col");
            entity.Property(e => e.CellRow).HasColumnName("cell_row");
            entity.Property(e => e.DeleteFlag)
                .HasDefaultValue(false)
                .HasColumnName("delete_flag");
            entity.Property(e => e.EdgeType).HasColumnName("edge_type");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.PositionIndex).HasColumnName("position_index");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WindowNumberId).HasColumnName("window_number_id");

            // 旧 SQL（Sql/20260427_create_t_window_placement.sql）と同じ制約名・NO ACTION
            entity.HasOne(d => d.WindowNumber).WithMany(p => p.TWindowPlacements)
                .HasForeignKey(d => d.WindowNumberId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_window_placement_window_number");
        });

        modelBuilder.Entity<TWindowPlacementTemplate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("t_window_placement_template_pkey");

            entity.ToTable("t_window_placement_template");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CellCol).HasColumnName("cell_col");
            entity.Property(e => e.CellRow).HasColumnName("cell_row");
            entity.Property(e => e.DeleteFlag)
                .HasDefaultValue(false)
                .HasColumnName("delete_flag");
            entity.Property(e => e.EdgeType).HasColumnName("edge_type");
            entity.Property(e => e.InsertDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("insert_date_time");
            entity.Property(e => e.InsertUser)
                .HasMaxLength(32)
                .HasColumnName("insert_user");
            entity.Property(e => e.PositionIndex).HasColumnName("position_index");
            entity.Property(e => e.UpdateDateTime)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("update_date_time");
            entity.Property(e => e.UpdateUser)
                .HasMaxLength(32)
                .HasColumnName("update_user");
            entity.Property(e => e.WindowNumberTemplateId).HasColumnName("window_number_template_id");

            entity.HasOne(d => d.WindowNumberTemplate).WithMany(p => p.TWindowPlacementTemplates)
                .HasForeignKey(d => d.WindowNumberTemplateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_window_placement_template_window_number_template");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MBuildingConfiguration : IEntityTypeConfiguration<MBuilding>
{
    public void Configure(EntityTypeBuilder<MBuilding> entity)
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
    }
}

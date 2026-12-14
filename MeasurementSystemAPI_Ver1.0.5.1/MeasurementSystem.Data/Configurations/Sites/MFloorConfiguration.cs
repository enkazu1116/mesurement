using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MFloorConfiguration : IEntityTypeConfiguration<MFloor>
{
    public void Configure(EntityTypeBuilder<MFloor> entity)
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
    }
}

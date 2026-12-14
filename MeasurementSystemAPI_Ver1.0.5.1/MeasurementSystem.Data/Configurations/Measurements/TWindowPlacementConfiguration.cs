using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Measurements;

public sealed class TWindowPlacementConfiguration : IEntityTypeConfiguration<TWindowPlacement>
{
    public void Configure(EntityTypeBuilder<TWindowPlacement> entity)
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
    }
}

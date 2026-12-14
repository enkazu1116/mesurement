using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Templates;

public sealed class TWindowPlacementTemplateConfiguration : IEntityTypeConfiguration<TWindowPlacementTemplate>
{
    public void Configure(EntityTypeBuilder<TWindowPlacementTemplate> entity)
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
    }
}

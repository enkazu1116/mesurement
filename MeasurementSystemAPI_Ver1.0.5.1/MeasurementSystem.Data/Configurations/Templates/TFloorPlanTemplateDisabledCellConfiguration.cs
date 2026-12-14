using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Templates;

public sealed class TFloorPlanTemplateDisabledCellConfiguration : IEntityTypeConfiguration<TFloorPlanTemplateDisabledCell>
{
    public void Configure(EntityTypeBuilder<TFloorPlanTemplateDisabledCell> entity)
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
    }
}

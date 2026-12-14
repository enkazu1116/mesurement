using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Templates;

public sealed class MFloorPlanTemplateConfiguration : IEntityTypeConfiguration<MFloorPlanTemplate>
{
    public void Configure(EntityTypeBuilder<MFloorPlanTemplate> entity)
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
    }
}

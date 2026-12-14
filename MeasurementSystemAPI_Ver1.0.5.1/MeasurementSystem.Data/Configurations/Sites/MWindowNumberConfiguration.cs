using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MWindowNumberConfiguration : IEntityTypeConfiguration<MWindowNumber>
{
    public void Configure(EntityTypeBuilder<MWindowNumber> entity)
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
    }
}

using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MFloorPlanConfiguration : IEntityTypeConfiguration<MFloorPlan>
{
    public void Configure(EntityTypeBuilder<MFloorPlan> entity)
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
    }
}

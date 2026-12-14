using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MRoomConfiguration : IEntityTypeConfiguration<MRoom>
{
    public void Configure(EntityTypeBuilder<MRoom> entity)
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
    }
}

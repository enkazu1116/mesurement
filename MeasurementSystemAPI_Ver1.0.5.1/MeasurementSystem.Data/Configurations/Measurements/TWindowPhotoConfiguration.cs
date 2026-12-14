using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Measurements;

public sealed class TWindowPhotoConfiguration : IEntityTypeConfiguration<TWindowPhoto>
{
    public void Configure(EntityTypeBuilder<TWindowPhoto> entity)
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
    }
}

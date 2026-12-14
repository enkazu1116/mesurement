using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class TFloorPdfConfiguration : IEntityTypeConfiguration<TFloorPdf>
{
    public void Configure(EntityTypeBuilder<TFloorPdf> entity)
    {
        entity.HasKey(e => e.Id).HasName("t_floor_pdf_pkey");

        entity.ToTable("t_floor_pdf");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.DeleteFlag)
            .HasDefaultValue(false)
            .HasColumnName("delete_flag");
        entity.Property(e => e.Filename)
            .HasMaxLength(255)
            .HasColumnName("filename");
        entity.Property(e => e.FloorId).HasColumnName("floor_id");
        entity.Property(e => e.InsertDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("insert_date_time");
        entity.Property(e => e.InsertUser)
            .HasMaxLength(32)
            .HasColumnName("insert_user");
        entity.Property(e => e.OriginalFilename)
            .HasMaxLength(255)
            .HasColumnName("original_filename");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");
    }
}

using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Shared;

public sealed class MSashManufacturerConfiguration : IEntityTypeConfiguration<MSashManufacturer>
{
    public void Configure(EntityTypeBuilder<MSashManufacturer> entity)
    {
        entity.HasKey(e => e.Id).HasName("m_sash_manufacturer_pkey");

        entity.ToTable("m_sash_manufacturer");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
        entity.Property(e => e.InsertDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("insert_date_time");
        entity.Property(e => e.InsertUser)
            .HasMaxLength(32)
            .HasColumnName("insert_user");
        entity.Property(e => e.Name)
            .HasMaxLength(32)
            .HasColumnName("name");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");
    }
}

using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Shared;

public sealed class MCodeConfiguration : IEntityTypeConfiguration<MCode>
{
    public void Configure(EntityTypeBuilder<MCode> entity)
    {
        entity.HasKey(e => new { e.Type, e.Value }).HasName("m_code_pkey");

        entity.ToTable("m_code");

        entity.Property(e => e.Type)
            .HasMaxLength(32)
            .HasColumnName("type");
        entity.Property(e => e.Value)
            .HasMaxLength(3)
            .HasColumnName("value");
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

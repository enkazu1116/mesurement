using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MSiteConfiguration : IEntityTypeConfiguration<MSite>
{
    public void Configure(EntityTypeBuilder<MSite> entity)
    {
        entity.HasKey(e => e.Id).HasName("m_site_pkey");

        entity.ToTable("m_site");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.BuildingName)
            .HasMaxLength(64)
            .HasColumnName("building_name");
        entity.Property(e => e.Code)
            .HasMaxLength(32)
            .HasColumnName("code");
        entity.Property(e => e.Complete).HasColumnName("complete");
        entity.Property(e => e.CustomerId).HasColumnName("customer_id");
        entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
        entity.Property(e => e.InsertDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("insert_date_time");
        entity.Property(e => e.InsertUser)
            .HasMaxLength(32)
            .HasColumnName("insert_user");
        entity.Property(e => e.ManagerName)
            .HasMaxLength(100)
            .HasColumnName("manager_name");
        entity.Property(e => e.Municipalities)
            .HasMaxLength(64)
            .HasColumnName("municipalities");
        entity.Property(e => e.Name)
            .HasMaxLength(100)
            .HasColumnName("name");
        entity.Property(e => e.PostalCode)
            .HasMaxLength(7)
            .HasColumnName("postal_code");
        entity.Property(e => e.Prefectures)
            .HasMaxLength(32)
            .HasColumnName("prefectures");
        entity.Property(e => e.SiteStatus)
            .HasMaxLength(32)
            .HasColumnName("site_status");
        entity.Property(e => e.StreetAddress)
            .HasMaxLength(32)
            .HasColumnName("street_address");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");

        entity.HasOne(d => d.Customer).WithMany(p => p.MSites)
            .HasForeignKey(d => d.CustomerId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_site_customer");
    }
}

using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Sites;

public sealed class MCustomerConfiguration : IEntityTypeConfiguration<MCustomer>
{
    public void Configure(EntityTypeBuilder<MCustomer> entity)
    {
        entity.HasKey(e => e.Id).HasName("m_customer_pkey");

        entity.ToTable("m_customer");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.BuildingName)
            .HasMaxLength(64)
            .HasColumnName("building_name");
        entity.Property(e => e.Code)
            .HasMaxLength(32)
            .HasColumnName("code");
        entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
        entity.Property(e => e.InsertDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("insert_date_time");
        entity.Property(e => e.InsertUser)
            .HasMaxLength(32)
            .HasColumnName("insert_user");
        entity.Property(e => e.Municipalities)
            .HasMaxLength(64)
            .HasColumnName("municipalities");
        entity.Property(e => e.Name)
            .HasMaxLength(100)
            .HasColumnName("name");
        entity.Property(e => e.PhoneNumber)
            .HasMaxLength(32)
            .HasColumnName("phone_number");
        entity.Property(e => e.PostalCode)
            .HasMaxLength(7)
            .HasColumnName("postal_code");
        entity.Property(e => e.Prefectures)
            .HasMaxLength(32)
            .HasColumnName("prefectures");
        entity.Property(e => e.RepresentativeName)
            .HasMaxLength(100)
            .HasColumnName("representative_name");
        entity.Property(e => e.StreetAddress)
            .HasMaxLength(32)
            .HasColumnName("street_address");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");
    }
}

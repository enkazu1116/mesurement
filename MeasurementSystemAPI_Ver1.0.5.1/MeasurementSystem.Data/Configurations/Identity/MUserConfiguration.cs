using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Identity;

public sealed class MUserConfiguration : IEntityTypeConfiguration<MUser>
{
    public void Configure(EntityTypeBuilder<MUser> entity)
    {
        entity.HasKey(e => e.Id).HasName("m_user_pkey");

        entity.ToTable("m_user");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
        entity.Property(e => e.InsertDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("insert_date_time");
        entity.Property(e => e.InsertUser)
            .HasMaxLength(32)
            .HasColumnName("insert_user");
        entity.Property(e => e.LoginId)
            .HasMaxLength(10)
            .HasColumnName("login_id");
        entity.Property(e => e.Name)
            .HasMaxLength(100)
            .HasColumnName("name");
        entity.Property(e => e.Password)
            .HasMaxLength(100)
            .HasColumnName("password");
        entity.Property(e => e.RoleId).HasColumnName("role_id");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");

        entity.HasOne(d => d.Role).WithMany(p => p.MUsers)
            .HasForeignKey(d => d.RoleId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_user_role");
    }
}

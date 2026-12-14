using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Identity;

public sealed class MAssignmentConfiguration : IEntityTypeConfiguration<MAssignment>
{
    public void Configure(EntityTypeBuilder<MAssignment> entity)
    {
        entity.HasKey(e => e.Id).HasName("m_assignment_pkey");

        entity.ToTable("m_assignment");

        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.DeleteFlag).HasColumnName("delete_flag");
        entity.Property(e => e.InsertDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("insert_date_time");
        entity.Property(e => e.InsertUser)
            .HasMaxLength(32)
            .HasColumnName("insert_user");
        entity.Property(e => e.SiteId).HasColumnName("site_id");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");
        entity.Property(e => e.UserId).HasColumnName("user_id");

        entity.HasOne(d => d.Site).WithMany(p => p.MAssignments)
            .HasForeignKey(d => d.SiteId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_assignment_site");

        entity.HasOne(d => d.User).WithMany(p => p.MAssignments)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("fk_assignment_user");
    }
}

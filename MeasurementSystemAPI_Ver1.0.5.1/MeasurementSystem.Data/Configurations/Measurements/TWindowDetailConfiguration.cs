using MeasurementSystemAPI.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MeasurementSystemAPI.Configurations.Measurements;

public sealed class TWindowDetailConfiguration : IEntityTypeConfiguration<TWindowDetail>
{
    public void Configure(EntityTypeBuilder<TWindowDetail> entity)
    {
        entity.HasKey(e => e.Id).HasName("t_window_detail_pkey");

        entity.ToTable("t_window_detail");

        // 旧 DB は別テーブル名のシーケンス（t_window_number_id_seq）を流用していたが、
        // マイグレーションからは他テーブルと同じ identity 列として作成する
        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.An).HasColumnName("an");
        entity.Property(e => e.BaggageStatus)
            .HasColumnType("character varying")
            .HasColumnName("baggage_status");
        entity.Property(e => e.BottomAngleAppearance).HasColumnName("bottom_angle_appearance");
        entity.Property(e => e.Chin).HasColumnName("chin");
        entity.Property(e => e.ChinSlope).HasColumnName("chin_slope");
        entity.Property(e => e.CrescentBelow).HasColumnName("crescent_below");
        entity.Property(e => e.Direction)
            .HasColumnType("character varying")
            .HasColumnName("direction");
        entity.Property(e => e.ExternalGrid)
            .HasColumnType("character varying")
            .HasColumnName("external_grid");
        entity.Property(e => e.ExternalHeight).HasColumnName("external_height");
        entity.Property(e => e.ExternalShiftBottom).HasColumnName("external_shift_bottom");
        entity.Property(e => e.ExternalShiftBottomframeBottom).HasColumnName("external_shift_bottomframe_bottom");
        entity.Property(e => e.ExternalShiftBottomframeTop).HasColumnName("external_shift_bottomframe_top");
        entity.Property(e => e.ExternalShiftLeft).HasColumnName("external_shift_left");
        entity.Property(e => e.ExternalShiftRight).HasColumnName("external_shift_right");
        entity.Property(e => e.ExternalShiftTop).HasColumnName("external_shift_top");
        entity.Property(e => e.FloorHeight).HasColumnName("floor_height");
        entity.Property(e => e.FrameEstimate).HasColumnName("frame_estimate");
        entity.Property(e => e.GTypeMesh1)
            .HasColumnType("character varying")
            .HasColumnName("g_type_mesh1");
        entity.Property(e => e.GTypeMesh2)
            .HasColumnType("character varying")
            .HasColumnName("g_type_mesh2");
        entity.Property(e => e.GTypeMesh3)
            .HasColumnType("character varying")
            .HasColumnName("g_type_mesh3");
        entity.Property(e => e.GdLeft).HasColumnName("gd_left");
        entity.Property(e => e.GdRight).HasColumnName("gd_right");
        entity.Property(e => e.GdUp).HasColumnName("gd_up");
        entity.Property(e => e.GdWateredgeEaves).HasColumnName("gd_wateredge_eaves");
        entity.Property(e => e.GdWateredgeOverhang).HasColumnName("gd_wateredge_overhang");
        entity.Property(e => e.Gh1).HasColumnName("gh1");
        entity.Property(e => e.Gh2).HasColumnName("gh2");
        entity.Property(e => e.Gh3).HasColumnName("gh3");
        entity.Property(e => e.Gw1).HasColumnName("gw1");
        entity.Property(e => e.Gw2).HasColumnName("gw2");
        entity.Property(e => e.Gw3).HasColumnName("gw3");
        entity.Property(e => e.H1).HasColumnName("h1");
        entity.Property(e => e.H2).HasColumnName("h2");
        entity.Property(e => e.H3).HasColumnName("h3");
        entity.Property(e => e.InternalMemberGap).HasColumnName("internal_member_gap");
        entity.Property(e => e.InternalPictureFrameFunction).HasColumnName("internal_picture_frame_function");
        entity.Property(e => e.InternalShiftBottom).HasColumnName("internal_shift_bottom");
        entity.Property(e => e.InternalShiftLeft).HasColumnName("internal_shift_left");
        entity.Property(e => e.InternalShiftRight).HasColumnName("internal_shift_right");
        entity.Property(e => e.InternalShiftTop).HasColumnName("internal_shift_top");
        entity.Property(e => e.Manufacturer)
            .HasMaxLength(32)
            .HasColumnName("manufacturer");
        entity.Property(e => e.ModelNumber)
            .HasColumnType("character varying")
            .HasColumnName("model_number");
        entity.Property(e => e.NakasanAbove).HasColumnName("nakasan_above");
        entity.Property(e => e.Nd11).HasColumnName("nd1_1");
        entity.Property(e => e.Nd12).HasColumnName("nd1_2");
        entity.Property(e => e.Nd21).HasColumnName("nd2_1");
        entity.Property(e => e.Nd22).HasColumnName("nd2_2");
        entity.Property(e => e.Nd31).HasColumnName("nd3_1");
        entity.Property(e => e.Nd32).HasColumnName("nd3_2");
        entity.Property(e => e.Nd41).HasColumnName("nd4_1");
        entity.Property(e => e.Nd42).HasColumnName("nd4_2");
        entity.Property(e => e.Nh1).HasColumnName("nh1");
        entity.Property(e => e.Nh2).HasColumnName("nh2");
        entity.Property(e => e.Nh3).HasColumnName("nh3");
        entity.Property(e => e.Nw1).HasColumnName("nw1");
        entity.Property(e => e.Nw2).HasColumnName("nw2");
        entity.Property(e => e.Nw3).HasColumnName("nw3");
        entity.Property(e => e.Remarks)
            .HasColumnType("character varying")
            .HasColumnName("remarks");
        entity.Property(e => e.ShojiInnerSash)
            .HasColumnType("character varying")
            .HasColumnName("shoji_inner_sash");
        entity.Property(e => e.ThreeWayAngleAppearance).HasColumnName("three_way_angle_appearance");
        entity.Property(e => e.Transom)
            .HasColumnType("character varying")
            .HasColumnName("transom");
        entity.Property(e => e.UpdateDateTime)
            .HasColumnType("timestamp without time zone")
            .HasColumnName("update_date_time");
        entity.Property(e => e.UpdateUser)
            .HasMaxLength(32)
            .HasColumnName("update_user");
        entity.Property(e => e.VentilationFanWithSmallWindow)
            .HasColumnType("character varying")
            .HasColumnName("ventilation_fan_with_small_window");
        entity.Property(e => e.Vertical1)
            .HasColumnType("character varying")
            .HasColumnName("vertical1");
        entity.Property(e => e.Vertical2)
            .HasColumnType("character varying")
            .HasColumnName("vertical2");
        entity.Property(e => e.W1).HasColumnName("w1");
        entity.Property(e => e.W2).HasColumnName("w2");
        entity.Property(e => e.W3).HasColumnName("w3");
        entity.Property(e => e.WacAc)
            .HasColumnType("character varying")
            .HasColumnName("wac_ac");
        entity.Property(e => e.WindowNumberId).HasColumnName("window_number_id");
        entity.Property(e => e.WindowType1)
            .HasColumnType("character varying")
            .HasColumnName("window_type1");
        entity.Property(e => e.WindowType2)
            .HasColumnType("character varying")
            .HasColumnName("window_type2");
        entity.Property(e => e.WindowType3)
            .HasColumnType("character varying")
            .HasColumnName("window_type3");
        entity.Property(e => e.Wm).HasColumnName("wm");
    }
}

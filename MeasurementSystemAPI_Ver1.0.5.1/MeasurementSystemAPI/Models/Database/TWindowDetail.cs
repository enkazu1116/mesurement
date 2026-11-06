using System;
using System.Collections.Generic;

namespace MeasurementSystemAPI.Models.Database;

public partial class TWindowDetail
{
    public int Id { get; set; }

    public int WindowNumberId { get; set; }

    public string? Manufacturer { get; set; }

    public string? ModelNumber { get; set; }

    public double? FrameEstimate { get; set; }

    public string? WindowType1 { get; set; }

    public string? GTypeMesh1 { get; set; }

    public double? W1 { get; set; }

    public string? Vertical1 { get; set; }

    public string? WindowType2 { get; set; }

    public string? GTypeMesh2 { get; set; }

    public double? W2 { get; set; }

    public string? Vertical2 { get; set; }

    public string? WindowType3 { get; set; }

    public string? GTypeMesh3 { get; set; }

    public double? W3 { get; set; }

    public double? H1 { get; set; }

    public double? CrescentBelow { get; set; }

    public double? NakasanAbove { get; set; }

    public double? ExternalHeight { get; set; }

    public double? InternalShiftBottom { get; set; }

    public double? FloorHeight { get; set; }

    public double? BottomAngleAppearance { get; set; }

    public double? ThreeWayAngleAppearance { get; set; }

    public string? ShojiInnerSash { get; set; }

    public double? InternalMemberGap { get; set; }

    public double? InternalShiftLeft { get; set; }

    public double? InternalShiftTop { get; set; }

    public double? InternalShiftRight { get; set; }

    public double? InternalPictureFrameFunction { get; set; }

    public double? Nd11 { get; set; }

    public double? Nd12 { get; set; }

    public double? ExternalShiftLeft { get; set; }

    public double? ExternalShiftTop { get; set; }

    public double? ExternalShiftRight { get; set; }

    public double? Chin { get; set; }

    public double? ChinSlope { get; set; }

    public string? VentilationFanWithSmallWindow { get; set; }

    public string? WacAc { get; set; }

    public string? ExternalGrid { get; set; }

    public string? BaggageStatus { get; set; }

    public string? Remarks { get; set; }

    public string UpdateUser { get; set; } = null!;

    public DateTime UpdateDateTime { get; set; }

    public double? H2 { get; set; }

    public double? H3 { get; set; }

    public string? Transom { get; set; }

    public string? Direction { get; set; }

    public double? ExternalShiftBottomframeTop { get; set; }

    public double? ExternalShiftBottomframeBottom { get; set; }

    public double? GdUp { get; set; }

    public double? GdLeft { get; set; }

    public double? GdRight { get; set; }

    public double? GdWateredgeOverhang { get; set; }

    public double? GdWateredgeEaves { get; set; }

    public double? Wm { get; set; }

    public double? An { get; set; }

    public double? Nh1 { get; set; }

    public double? Nh2 { get; set; }

    public double? Nh3 { get; set; }

    public double? Gh1 { get; set; }

    public double? Gh2 { get; set; }

    public double? Gh3 { get; set; }

    public double? Nw1 { get; set; }

    public double? Nw2 { get; set; }

    public double? Nw3 { get; set; }

    public double? Gw1 { get; set; }

    public double? Gw2 { get; set; }

    public double? Gw3 { get; set; }

    public double? ExternalShiftBottom { get; set; }

    public double? Nd21 { get; set; }

    public double? Nd22 { get; set; }

    public double? Nd31 { get; set; }

    public double? Nd32 { get; set; }

    public double? Nd41 { get; set; }

    public double? Nd42 { get; set; }

    // デフォルトコンストラクタ
    public TWindowDetail()
    {
    }

    // コピーコンストラクタ
    public TWindowDetail(TWindowDetail other)
    {
        if (other == null) throw new ArgumentNullException(nameof(other));

        Id = other.Id;
        WindowNumberId = other.WindowNumberId;
        Manufacturer = other.Manufacturer;
        ModelNumber = other.ModelNumber;
        FrameEstimate = other.FrameEstimate;
        WindowType1 = other.WindowType1;
        GTypeMesh1 = other.GTypeMesh1;
        W1 = other.W1;
        Vertical1 = other.Vertical1;
        WindowType2 = other.WindowType2;
        GTypeMesh2 = other.GTypeMesh2;
        W2 = other.W2;
        Vertical2 = other.Vertical2;
        WindowType3 = other.WindowType3;
        GTypeMesh3 = other.GTypeMesh3;
        W3 = other.W3;
        H1 = other.H1;
        CrescentBelow = other.CrescentBelow;
        NakasanAbove = other.NakasanAbove;
        ExternalHeight = other.ExternalHeight;
        InternalShiftBottom = other.InternalShiftBottom;
        FloorHeight = other.FloorHeight;
        BottomAngleAppearance = other.BottomAngleAppearance;
        ThreeWayAngleAppearance = other.ThreeWayAngleAppearance;
        ShojiInnerSash = other.ShojiInnerSash;
        InternalMemberGap = other.InternalMemberGap;
        InternalShiftLeft = other.InternalShiftLeft;
        InternalShiftTop = other.InternalShiftTop;
        InternalShiftRight = other.InternalShiftRight;
        InternalPictureFrameFunction = other.InternalPictureFrameFunction;
        Nd11 = other.Nd11;
        Nd12 = other.Nd12;
        ExternalShiftLeft = other.ExternalShiftLeft;
        ExternalShiftTop = other.ExternalShiftTop;
        ExternalShiftRight = other.ExternalShiftRight;
        Chin = other.Chin;
        ChinSlope = other.ChinSlope;
        VentilationFanWithSmallWindow = other.VentilationFanWithSmallWindow;
        WacAc = other.WacAc;
        ExternalGrid = other.ExternalGrid;
        BaggageStatus = other.BaggageStatus;
        Remarks = other.Remarks;
        UpdateUser = other.UpdateUser;
        UpdateDateTime = other.UpdateDateTime;
        H2 = other.H2;
        H3 = other.H3;
        Transom = other.Transom;
        Direction = other.Direction;
        ExternalShiftBottomframeTop = other.ExternalShiftBottomframeTop;
        ExternalShiftBottomframeBottom = other.ExternalShiftBottomframeBottom;
        GdUp = other.GdUp;
        GdLeft = other.GdLeft;
        GdRight = other.GdRight;
        GdWateredgeOverhang = other.GdWateredgeOverhang;
        GdWateredgeEaves = other.GdWateredgeEaves;
        Wm = other.Wm;
        An = other.An;
        Nh1 = other.Nh1;
        Nh2 = other.Nh2;
        Nh3 = other.Nh3;
        Gh1 = other.Gh1;
        Gh2 = other.Gh2;
        Gh3 = other.Gh3;
        Nw1 = other.Nw1;
        Nw2 = other.Nw2;
        Nw3 = other.Nw3;
        Gw1 = other.Gw1;
        Gw2 = other.Gw2;
        Gw3 = other.Gw3;
        ExternalShiftBottom = other.ExternalShiftBottom;
        Nd21 = other.Nd21;
        Nd22 = other.Nd22;
        Nd31 = other.Nd31;
        Nd32 = other.Nd32;
        Nd41 = other.Nd41;
        Nd42 = other.Nd42;
    }
}

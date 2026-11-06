using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models.Dto
{
    public class WindowDetailDto
    {
        public int Id { get; set; }
        public int WindowNumberId { get; set; }
        public int WindowNumber { get; set; }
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
        public double? Nd21 { get; set; }
        public double? Nd22 { get; set; }
        public double? Nd31 { get; set; }
        public double? Nd32 { get; set; }
        public double? Nd41 { get; set; }
        public double? Nd42 { get; set; }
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
        public double? ExternalShiftLeft { get; set; }
        public double? ExternalShiftTop { get; set; }
        public double? ExternalShiftRight { get; set; }
        public double? ExternalShiftBottom { get; set; }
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
        public double? ExternalShiftBottomFrameTop { get; set; }
        public double? ExternalShiftBottomFrameBottom { get; set; }
        public double? GdUp { get; set; }
        public double? GdBottom { get; set; }
        public double? GdLeft { get; set; }
        public double? GdRight { get; set; }
        public double? GdWateredgeOverhang { get; set; }
        public double? GdWateredgeEaves { get; set; }
        public double? Wm { get; set; }
        public double? An { get; set; }
    }
}

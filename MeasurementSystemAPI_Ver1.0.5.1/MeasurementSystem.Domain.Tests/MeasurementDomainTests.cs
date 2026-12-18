using MeasurementSystem.Domain.Common;
using MeasurementSystem.Domain.Measurement;
using Xunit;

namespace MeasurementSystem.Domain.Tests;

public sealed class MeasurementDomainTests
{
    [Fact]
    public void Millimeters_AcceptsValidBoundsAndRoundsToTwoDecimals()
    {
        var mm = Millimeters.Create(1234.567);
        Assert.Equal(1234.57, mm.Value);
        Assert.Equal("1234.57mm", mm.ToString());
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(50_000.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Millimeters_RejectsOutOfRangeOrNonFinite(double raw)
    {
        Assert.Throws<DomainValidationException>(() => Millimeters.Create(raw));
    }

    [Fact]
    public void LaserDistance_ConvertsMetersToMillimeters()
    {
        var laser = LaserDistance.Create(1.825);
        Assert.Equal(1825.0, laser.ToMillimeters().Value);
    }

    [Fact]
    public void DimensionTriplet_ComputesMinMaxAverageSpreadAndTolerance()
    {
        var ok = DimensionTriplet.Create(1800, 1802, 1804);
        Assert.Equal(1800, ok.Min);
        Assert.Equal(1804, ok.Max);
        Assert.Equal(1802, ok.Average);
        Assert.Equal(4, ok.Spread);
        Assert.True(ok.IsWithinTolerance());

        var skewed = DimensionTriplet.Create(1800, 1802, 1808);
        Assert.Equal(8, skewed.Spread);
        Assert.False(skewed.IsWithinTolerance());
    }

    [Fact]
    public void HeightMeasurementCalculator_ComputesFrameInteriorAndExteriorHeights()
    {
        var nh = DimensionTriplet.Create(1850, 1852, 1854);
        var nc = FrameClearance.Create(20, 30);

        var h = HeightMeasurementCalculator.ComputeFrameHeightFromInterior(nh, nc);
        Assert.Equal([1800.0, 1802.0, 1804.0], h.ToValues());

        var recomputedNh = HeightMeasurementCalculator.ComputeInteriorHeightFromFrame(h, nc);
        Assert.Equal(nh.ToValues(), recomputedNh.ToValues());

        var gc = FrameClearance.Create(15, 25);
        var gh = HeightMeasurementCalculator.ComputeExteriorHeightFromFrame(h, gc);
        Assert.Equal([1840.0, 1842.0, 1844.0], gh.ToValues());

        var hFromGh = HeightMeasurementCalculator.ComputeFrameHeightFromExterior(gh, gc);
        Assert.Equal(h.ToValues(), hFromGh.ToValues());
    }

    [Fact]
    public void HeightMeasurementCalculator_ComputeMissingClearance_SucceedsWhenAllThreePointsAgree()
    {
        var nh = DimensionTriplet.Create(1850, 1852, 1854);
        var h = DimensionTriplet.Create(1800, 1802, 1804);
        var nc1 = Millimeters.Create(20);

        var result = HeightMeasurementCalculator.ComputeMissingClearance(nh, h, nc1);

        Assert.True(result.IsConsistent);
        Assert.Equal(30.0, result.ComputedValue);
        Assert.Equal([30.0, 30.0, 30.0], result.PointCandidates);
    }

    [Fact]
    public void HeightMeasurementCalculator_ComputeMissingClearance_DetectsInconsistencyAcrossPoints()
    {
        var nh = DimensionTriplet.Create(1850, 1855, 1854);
        var h = DimensionTriplet.Create(1800, 1802, 1804);
        var nc1 = Millimeters.Create(20);

        var result = HeightMeasurementCalculator.ComputeMissingClearance(nh, h, nc1);

        Assert.False(result.IsConsistent);
        Assert.Null(result.ComputedValue);
        Assert.Equal([30.0, 33.0, 30.0], result.PointCandidates);
    }

    [Fact]
    public void HeightMeasurementCalculator_ValidateHeightConsistency_ChecksAllThreePointsIndependently()
    {
        var h = DimensionTriplet.Create(1800, 1802, 1804);
        var nh = DimensionTriplet.Create(1850, 1852, 1860);
        var nc = FrameClearance.Create(20, 30);

        var result = HeightMeasurementCalculator.ValidateHeightConsistency(h, nh, nc);

        Assert.False(result.IsConsistent);
        Assert.Equal([3], result.MismatchedPointIndices);
    }

    [Fact]
    public void WindowMeasurementValidator_ReportsOutOfRangeSpreadAndHeightMismatch()
    {
        var issues = WindowMeasurementValidator.Validate(
            widths: [1000, 1002, 1012],
            heights: [1800, 1800, 1800],
            interiorHeights: [1850, 1850, 1860],
            nc1: 20,
            nc2: 30);

        Assert.Contains(issues, i => i.Code == "TRIPLET_SPREAD_EXCEEDED" && i.Field == "W");
        Assert.Contains(issues, i => i.Code == "HEIGHT_INTERIOR_MISMATCH" && i.Field == "NH");
    }
}

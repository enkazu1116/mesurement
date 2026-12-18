using MeasurementApp.Features.WindowMeasurement;
using MeasurementApp.Models;
using MeasurementApp.Models.Dto;

namespace MeasurementApp.Server.Tests;

public sealed class WindowMeasurementVerticalSliceTests
{
    [Theory]
    [InlineData("内部腰高さ:NK", "NK")]
    [InlineData("外枠幅：GW", "GW")]
    [InlineData("W1", "W1")]
    [InlineData("H2 採寸", "H2")]
    public void ExtractMeasureId_parses_colon_and_plain_labels(string label, string expected)
    {
        Assert.Equal(expected, WindowDetailFieldAccessor.ExtractMeasureId(label));
    }

    [Fact]
    public void FilterRows_returns_common_and_current_diagram_rows()
    {
        var rows = new[]
        {
            new RowDef { RowId = "w1", Label = "W1", Diagram = "front" },
            new RowDef { RowId = "nk", Label = "内部腰高さ:NK", Diagram = "side" },
            new RowDef { RowId = "gw", Label = "外枠幅:GW", Diagram = "top" }
        };

        var topRows = WindowDetailFieldAccessor.FilterRows(rows, "top").Select(r => r.RowId).ToArray();
        Assert.Equal(new[] { "w1", "gw" }, topRows);
    }

    [Fact]
    public void GetSetString_and_GetSetDecimal_roundtrip_on_WindowDetailDto()
    {
        var dto = new WindowDetailDto();

        Assert.True(WindowDetailFieldAccessor.SetString(dto, nameof(WindowDetailDto.Manufacturer), "YKK AP"));
        Assert.Equal("YKK AP", WindowDetailFieldAccessor.GetString(dto, nameof(WindowDetailDto.Manufacturer)));

        Assert.True(WindowDetailFieldAccessor.SetDecimal(dto, nameof(WindowDetailDto.W1), 1650.5m));
        Assert.Equal(1650.5m, WindowDetailFieldAccessor.GetDecimal(dto, nameof(WindowDetailDto.W1)));

        Assert.Equal("width:120px", WindowDetailFieldAccessor.BuildInputStyle("120px"));
        Assert.Null(WindowDetailFieldAccessor.BuildInputStyle("  "));
    }
}

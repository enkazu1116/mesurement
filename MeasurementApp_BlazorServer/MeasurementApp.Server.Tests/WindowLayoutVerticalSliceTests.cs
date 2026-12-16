using MeasurementApp.Features.WindowLayout;
using MeasurementApp.Models;

namespace MeasurementApp.Server.Tests;

public sealed class WindowLayoutVerticalSliceTests
{
    [Fact]
    public void Full_5x5_grid_has_20_exterior_edges()
    {
        var geometry = new WindowLayoutSvgGeometry(gridCount: 5, canvasX: 30, canvasY: 30, wallWidth: 250);
        var edges = geometry.GetExteriorEdges(Array.Empty<DisabledCellViewModel>()).ToList();

        Assert.Equal(20, edges.Count);
        Assert.Equal(50, geometry.CellSize);
        Assert.Equal(30, geometry.CellX(1));
        Assert.Equal(80, geometry.CellX(2));
    }

    [Fact]
    public void Disabled_corner_cell_updates_exterior_edges_and_entrance_lookup()
    {
        var geometry = new WindowLayoutSvgGeometry(gridCount: 5, canvasX: 30, canvasY: 30, wallWidth: 250);
        var disabled = new[]
        {
            new DisabledCellViewModel { RowNumber = 1, ColNumber = 1, DeleteFlag = false }
        };

        Assert.True(WindowLayoutSvgGeometry.IsDisabledCell(disabled, 1, 1));
        Assert.False(geometry.IsActiveCell(disabled, 1, 1));

        var edges = geometry.GetExteriorEdges(disabled).ToList();
        Assert.Equal(20, edges.Count);
        // (1,1) が無効なので (1,2) の左辺と (2,1) の上辺が外周になる
        Assert.Contains((1, 2, 4), edges);
        Assert.Contains((2, 1, 1), edges);

        var entrance = geometry.GetEntranceEdge(disabled, wallNumber: 1, entrancePositionNumber: 2);
        Assert.Equal((1, 2, 1), entrance);
        Assert.StartsWith("M ", geometry.GetEntrancePath(100, 30, 1), StringComparison.Ordinal);
    }

    [Fact]
    public void EditMode_descriptions_are_non_empty()
    {
        Assert.Contains("部屋形状", WindowLayoutEditMode.Shape.GetDescription());
        Assert.Contains("入口", WindowLayoutEditMode.Entrance.GetDescription());
        Assert.Contains("窓", WindowLayoutEditMode.Window.GetDescription());
    }
}

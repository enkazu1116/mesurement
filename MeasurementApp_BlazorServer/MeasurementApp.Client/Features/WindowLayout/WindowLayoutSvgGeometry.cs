using MeasurementApp.Models;

namespace MeasurementApp.Features.WindowLayout;

/// <summary>
/// キープラン図 SVG グリッドの共通ジオメトリ計算（純粋関数・単体テスト可能）。
/// WindowLayoutDialog / WindowLayoutEdit / WindowLayoutTemplateEdit から共用する。
/// </summary>
public sealed class WindowLayoutSvgGeometry
{
    public int GridCount { get; }
    public int CanvasX { get; }
    public int CanvasY { get; }
    public int WallWidth { get; }
    public int HorizontalWindowWidth { get; }
    public int HorizontalWindowHeight { get; }
    public int VerticalWindowWidth { get; }
    public int VerticalWindowHeight { get; }
    public int EntranceRadius { get; }

    public int CellSize => WallWidth / GridCount;

    public WindowLayoutSvgGeometry(
        int gridCount = 5,
        int canvasX = 30,
        int canvasY = 30,
        int wallWidth = 250,
        int horizontalWindowWidth = 40,
        int horizontalWindowHeight = 10,
        int verticalWindowWidth = 10,
        int verticalWindowHeight = 40,
        int entranceRadius = 25)
    {
        GridCount = gridCount;
        CanvasX = canvasX;
        CanvasY = canvasY;
        WallWidth = wallWidth;
        HorizontalWindowWidth = horizontalWindowWidth;
        HorizontalWindowHeight = horizontalWindowHeight;
        VerticalWindowWidth = verticalWindowWidth;
        VerticalWindowHeight = verticalWindowHeight;
        EntranceRadius = entranceRadius;
    }

    public static bool IsHorizontalEdge(int edgeType) => edgeType == 1 || edgeType == 3;

    public static int GetEntrancePositionIndex(int row, int col, int edgeType)
        => IsHorizontalEdge(edgeType) ? col : row;

    public int CellX(int col) => CanvasX + (col - 1) * CellSize;

    public int CellY(int row) => CanvasY + (row - 1) * CellSize;

    public static bool IsDisabledCell(IEnumerable<DisabledCellViewModel>? disabledCells, int row, int col)
        => disabledCells?.Any(x => x.RowNumber == row && x.ColNumber == col && !x.DeleteFlag) == true;

    public bool IsActiveCell(IEnumerable<DisabledCellViewModel>? disabledCells, int row, int col)
        => row >= 1 && row <= GridCount && col >= 1 && col <= GridCount && !IsDisabledCell(disabledCells, row, col);

    public IEnumerable<(int Row, int Col)> GetActiveCells(IEnumerable<DisabledCellViewModel>? disabledCells)
    {
        for (var row = 1; row <= GridCount; row++)
        {
            for (var col = 1; col <= GridCount; col++)
            {
                if (IsActiveCell(disabledCells, row, col))
                {
                    yield return (row, col);
                }
            }
        }
    }

    public IEnumerable<(int Row, int Col, int EdgeType)> GetExteriorEdges(IEnumerable<DisabledCellViewModel>? disabledCells)
    {
        foreach (var cell in GetActiveCells(disabledCells))
        {
            if (!IsActiveCell(disabledCells, cell.Row - 1, cell.Col)) yield return (cell.Row, cell.Col, 1);
            if (!IsActiveCell(disabledCells, cell.Row, cell.Col + 1)) yield return (cell.Row, cell.Col, 2);
            if (!IsActiveCell(disabledCells, cell.Row + 1, cell.Col)) yield return (cell.Row, cell.Col, 3);
            if (!IsActiveCell(disabledCells, cell.Row, cell.Col - 1)) yield return (cell.Row, cell.Col, 4);
        }
    }

    public (int Row, int Col, int EdgeType) GetEntranceEdge(
        IEnumerable<DisabledCellViewModel>? disabledCells,
        int wallNumber,
        int entrancePositionNumber)
    {
        var edgeType = wallNumber <= 0 ? 1 : wallNumber;
        var pos = entrancePositionNumber <= 0 ? 1 : entrancePositionNumber;
        var edges = GetExteriorEdges(disabledCells).ToList();

        var found = edges.FirstOrDefault(e => e.EdgeType == edgeType && GetEntrancePositionIndex(e.Row, e.Col, e.EdgeType) == pos);
        if (found != default) return found;

        return edges.FirstOrDefault();
    }

    public (int X, int Y) GetEdgeCenter(int row, int col, int edgeType)
    {
        var x = CellX(col);
        var y = CellY(row);
        return edgeType switch
        {
            1 => (x + CellSize / 2, y),
            2 => (x + CellSize, y + CellSize / 2),
            3 => (x + CellSize / 2, y + CellSize),
            4 => (x, y + CellSize / 2),
            _ => (x, y)
        };
    }

    public (int X1, int Y1, int X2, int Y2) GetEdgeLine(int row, int col, int edgeType)
    {
        var x = CellX(col);
        var y = CellY(row);
        return edgeType switch
        {
            1 => (x, y, x + CellSize, y),
            2 => (x + CellSize, y, x + CellSize, y + CellSize),
            3 => (x, y + CellSize, x + CellSize, y + CellSize),
            4 => (x, y, x, y + CellSize),
            _ => (x, y, x, y)
        };
    }

    public (int X, int Y) GetWindowPosition(int row, int col, int edgeType)
    {
        var c = GetEdgeCenter(row, col, edgeType);
        return edgeType switch
        {
            1 or 3 => (c.X - HorizontalWindowWidth / 2, c.Y - HorizontalWindowHeight / 2),
            2 or 4 => (c.X - VerticalWindowWidth / 2, c.Y - VerticalWindowHeight / 2),
            _ => (c.X, c.Y)
        };
    }

    public string GetEntrancePath(int cx, int cy, int wallNumber)
    {
        var r = EntranceRadius;
        return wallNumber switch
        {
            1 => $"M {cx + (r / 2)} {cy} L {cx - r + (r / 2)} {cy} A {r} {r} 0 0 1 {cx + (r / 2)} {cy - r} Z",
            2 => $"M {cx} {cy + (r / 2)} L {cx} {cy - r + (r / 2)} A {r} {r} 0 0 1 {cx + r} {cy + (r / 2)} Z",
            3 => $"M {cx - (r / 2)} {cy} L {cx + r - (r / 2)} {cy} A {r} {r} 0 0 1 {cx - (r / 2)} {cy + r} Z",
            4 => $"M {cx} {cy - (r / 2)} L {cx} {cy + r - (r / 2)} A {r} {r} 0 0 1 {cx - r} {cy - (r / 2)} Z",
            _ => string.Empty
        };
    }
}

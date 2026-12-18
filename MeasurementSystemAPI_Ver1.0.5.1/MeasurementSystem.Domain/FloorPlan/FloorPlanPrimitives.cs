using MeasurementSystem.Domain.Common;

namespace MeasurementSystem.Domain.FloorPlan;

/// <summary>
/// 間取りグリッド上のセル座標（0 始まり）。
/// </summary>
public sealed record GridCell
{
    public int Row { get; }
    public int Col { get; }

    private GridCell(int row, int col)
    {
        Row = row;
        Col = col;
    }

    public static GridCell Create(int row, int col)
    {
        if (row < 0 || col < 0)
        {
            throw new DomainValidationException("GRID_CELL_INVALID", $"グリッド座標は 0 以上である必要があります。（Row: {row}, Col: {col}）");
        }

        return new GridCell(row, col);
    }
}

/// <summary>
/// セルの 4 辺（従来の WallNumber / EdgeType / LineType の表記揺れを統一）。
/// </summary>
public enum WallEdge
{
    Top = 0,
    Right = 1,
    Bottom = 2,
    Left = 3,
}

/// <summary>
/// 間取り上の開口部（窓・入口）の配置位置を表す値オブジェクト。
/// </summary>
public sealed record OpeningPlacement
{
    public GridCell Cell { get; }
    public WallEdge Edge { get; }
    public int PositionIndex { get; }

    private OpeningPlacement(GridCell cell, WallEdge edge, int positionIndex)
    {
        Cell = cell;
        Edge = edge;
        PositionIndex = positionIndex;
    }

    public static OpeningPlacement Create(GridCell cell, WallEdge edge, int positionIndex)
    {
        ArgumentNullException.ThrowIfNull(cell);
        if (positionIndex < 0)
        {
            throw new DomainValidationException("OPENING_PLACEMENT_INVALID", $"配置位置インデックスは 0 以上である必要があります。（指定値: {positionIndex}）");
        }

        return new OpeningPlacement(cell, edge, positionIndex);
    }
}

using MeasurementApp.Features.WindowLayout;
using MeasurementApp.Models;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Radzen;

namespace MeasurementApp.Components.Pages;

public partial class WindowLayoutTemplateEdit
{

    [Parameter] public int templateId { get; set; }
    [Parameter] public int buildingId { get; set; }

    public int floorNumber;
    public int roomNumber;

    private const int gridCount = 5;
    private readonly int canvasX = 30;
    private readonly int canvasY = 30;
    private readonly int wallWidth = 250;
    private readonly int wallHeight = 250;
    private readonly int cellSize = 50;
    private readonly int entranceR = 20;
    private readonly int horizontalWindowWidth = 35;
    private readonly int horizontalWindowHeight = 10;
    private readonly int verticalWindowWidth = 10;
    private readonly int verticalWindowHeight = 35;

    private FloorPlanViewModel? template;
    private WindowItemViewModel windowItemViewModel = new WindowItemViewModel();

    private bool bProcessing = false;
    private WindowLayoutEditMode editMode = WindowLayoutEditMode.Window;

    

    [CascadingParameter(Name = "PageName")] protected EventCallback<string> SetPageTitle { get; set; }
    [CascadingParameter(Name = "FooterDisp")] protected EventCallback<bool> SetFooterDisp { get; set; }

    protected override async void OnInitialized()
    {
        bProcessing = true;
        HeaderService.BackClicked += GoBack;
        NavigationManager.LocationChanged += OnLocationChanged;

        if (templateId <= 0)
        {
            template = new FloorPlanViewModel
            {
                Id = 0,
                RoomId = 0,
                Name = string.Empty,
                WallNumber = 1,
                EntrancePositionNumber = 1,
                DisabledCells = new List<DisabledCellViewModel>(),
                Windows = new List<WindowNumberViewModel>()
            };
        }
        else
        {
            template = await floorPlanTemplateService.GetFloorPlanTemplate(templateId);
        }

        template ??= new FloorPlanViewModel { Id = 0, RoomId = 0, WallNumber = 1, EntrancePositionNumber = 1 };
        template.DisabledCells ??= new List<DisabledCellViewModel>();

        windowItemViewModel.fetchItems(template);
        RemoveInvalidWindows();
        UpdateWindowNumbers();

        await SetFooterDisp.InvokeAsync(false);

        bProcessing = false;
        StateHasChanged();
    }

    private string GetModeDescription()
        => editMode switch
        {
            WindowLayoutEditMode.Shape => "5×5のマスをクリックして部屋形状を編集します。外周に接するマスのみ削除でき、中抜きは不可です。",
            WindowLayoutEditMode.Entrance => "外周線をクリックして入口を配置します。入口位置を起点に、時計回りに窓番を採番します。",
            _ => "実線の外周線をクリックして窓を配置します。同じ位置をクリックすると削除できます。"
        };

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e) => DisposeEvents();

    private void DisposeEvents()
    {
        HeaderService.BackClicked -= GoBack;
        NavigationManager.LocationChanged -= OnLocationChanged;
    }

    private async Task HandleCanvasClick(MouseEventArgs e)
    {
        if (template is null) return;

        var clickX = (int)e.OffsetX;
        var clickY = (int)e.OffsetY;

        if (editMode == WindowLayoutEditMode.Shape)
        {
            var cell = HitTestCell(clickX, clickY);
            if (cell is not null)
            {
                ToggleCell(cell.Value.Row, cell.Value.Col);
                RemoveInvalidWindows();
                UpdateWindowNumbers();
            }
            return;
        }

        var hit = HitTestExteriorEdge(clickX, clickY);
        if (hit is null) return;

        if (editMode == WindowLayoutEditMode.Entrance)
        {
            template.WallNumber = hit.Value.EdgeType;
            template.EntrancePositionNumber = GetEntrancePositionIndex(hit.Value.Row, hit.Value.Col, hit.Value.EdgeType);
        }
        else
        {
            var entrance = GetEntranceEdge();
            if (entrance.Row == hit.Value.Row && entrance.Col == hit.Value.Col && entrance.EdgeType == hit.Value.EdgeType)
            {
                return;
            }

            windowItemViewModel.addWindow(template.Id, hit.Value.Row, hit.Value.Col, hit.Value.EdgeType, 1);
        }

        UpdateWindowNumbers();
    }

    private (int Row, int Col)? HitTestCell(int x, int y)
    {
        if (x < canvasX || y < canvasY || x > canvasX + wallWidth || y > canvasY + wallHeight) return null;
        var col = ((x - canvasX) / cellSize) + 1;
        var row = ((y - canvasY) / cellSize) + 1;
        if (row < 1 || row > gridCount || col < 1 || col > gridCount) return null;
        return (row, col);
    }

    private (int Row, int Col, int EdgeType)? HitTestExteriorEdge(int x, int y)
    {
        foreach (var edge in GetExteriorEdges())
        {
            var r = GetEdgeHitRect(edge.Row, edge.Col, edge.EdgeType);
            if (x >= r.X && x <= r.X + r.Width && y >= r.Y && y <= r.Y + r.Height)
            {
                return edge;
            }
        }
        return null;
    }

    private void ToggleCell(int row, int col)
    {
        if (template is null) return;

        var disabled = IsDisabledCell(row, col);
        if (!disabled && !CanDisableCell(row, col)) return;
        if (disabled && !CanEnableCell(row, col)) return;

        var candidate = template.DisabledCells
            .Where(x => !x.DeleteFlag)
            .Select(x => (x.RowNumber, x.ColNumber))
            .ToHashSet();

        if (disabled) candidate.Remove((row, col));
        else candidate.Add((row, col));

        if (!IsValidShape(candidate)) return;

        var existing = template.DisabledCells.FirstOrDefault(x => x.RowNumber == row && x.ColNumber == col);
        if (existing is null)
        {
            template.DisabledCells.Add(new DisabledCellViewModel { RowNumber = row, ColNumber = col, DeleteFlag = false });
        }
        else
        {
            existing.DeleteFlag = !existing.DeleteFlag;
        }
    }

    private bool IsDisabledCell(int row, int col)
        => template?.DisabledCells?.Any(x => x.RowNumber == row && x.ColNumber == col && !x.DeleteFlag) == true;

    private bool IsActiveCell(int row, int col)
        => row >= 1 && row <= gridCount && col >= 1 && col <= gridCount && !IsDisabledCell(row, col);

    private bool CanDisableCell(int row, int col)
    {
        if (!IsActiveCell(row, col)) return false;
        if (GetActiveCells().Count() <= 1) return false;
        return GetNeighborCells(row, col).Any(n => !IsInsideGrid(n.Row, n.Col) || IsDisabledCell(n.Row, n.Col));
    }

    private bool CanEnableCell(int row, int col)
        => GetNeighborCells(row, col).Any(n => IsInsideGrid(n.Row, n.Col) && IsActiveCell(n.Row, n.Col));

    private bool IsValidShape(HashSet<(int Row, int Col)> disabled)
    {
        var active = Enumerable.Range(1, gridCount)
            .SelectMany(r => Enumerable.Range(1, gridCount).Select(c => (Row: r, Col: c)))
            .Where(x => !disabled.Contains(x))
            .ToList();

        if (active.Count == 0) return false;
        if (!IsConnected(active.ToHashSet())) return false;

        var outsideVisited = new HashSet<(int Row, int Col)>();
        var q = new Queue<(int Row, int Col)>();
        q.Enqueue((0, 0));
        outsideVisited.Add((0, 0));

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            foreach (var n in GetNeighborCells(cur.Row, cur.Col))
            {
                if (n.Row < 0 || n.Row > gridCount + 1 || n.Col < 0 || n.Col > gridCount + 1) continue;
                if (outsideVisited.Contains(n)) continue;
                if (IsInsideGrid(n.Row, n.Col) && !disabled.Contains(n)) continue;
                outsideVisited.Add(n);
                q.Enqueue(n);
            }
        }

        return disabled.All(x => outsideVisited.Contains(x));
    }

    private bool IsConnected(HashSet<(int Row, int Col)> active)
    {
        var start = active.First();
        var visited = new HashSet<(int Row, int Col)> { start };
        var q = new Queue<(int Row, int Col)>();
        q.Enqueue(start);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            foreach (var n in GetNeighborCells(cur.Row, cur.Col))
            {
                if (active.Contains(n) && visited.Add(n)) q.Enqueue(n);
            }
        }

        return visited.Count == active.Count;
    }

    private static bool IsInsideGrid(int row, int col) => row >= 1 && row <= gridCount && col >= 1 && col <= gridCount;

    private static IEnumerable<(int Row, int Col)> GetNeighborCells(int row, int col)
    {
        yield return (row - 1, col);
        yield return (row, col + 1);
        yield return (row + 1, col);
        yield return (row, col - 1);
    }

    private IEnumerable<(int Row, int Col)> GetActiveCells()
    {
        for (var row = 1; row <= gridCount; row++)
            for (var col = 1; col <= gridCount; col++)
                if (IsActiveCell(row, col)) yield return (row, col);
    }

    private IEnumerable<(int Row, int Col, int EdgeType)> GetExteriorEdges()
    {
        foreach (var cell in GetActiveCells())
        {
            if (!IsActiveCell(cell.Row - 1, cell.Col)) yield return (cell.Row, cell.Col, 1);
            if (!IsActiveCell(cell.Row, cell.Col + 1)) yield return (cell.Row, cell.Col, 2);
            if (!IsActiveCell(cell.Row + 1, cell.Col)) yield return (cell.Row, cell.Col, 3);
            if (!IsActiveCell(cell.Row, cell.Col - 1)) yield return (cell.Row, cell.Col, 4);
        }
    }

    private List<(int Row, int Col, int EdgeType, int PositionIndex)> GetOrderedEdges()
    {
        // 削除セルで生まれた壁面も含め、外周を実際に一筆書きでたどる。
        // 角度ソートだと凹形状で順番が崩れるため、境界線の接続順で時計回りに並べる。
        var directedEdges = GetExteriorEdges()
            .Select(e =>
            {
                var line = GetDirectedBoundaryLine(e.Row, e.Col, e.EdgeType);
                return (e.Row, e.Col, e.EdgeType, PositionIndex: 1, line.Sx, line.Sy, line.Ex, line.Ey);
            })
            .ToList();

        if (directedEdges.Count <= 0)
        {
            return new List<(int Row, int Col, int EdgeType, int PositionIndex)>();
        }

        var startIndex = directedEdges
            .Select((e, i) => (Edge: e, Index: i))
            .OrderBy(x => x.Edge.Sy)
            .ThenBy(x => x.Edge.Sx)
            .Select(x => x.Index)
            .First();

        var ordered = new List<(int Row, int Col, int EdgeType, int PositionIndex)>();
        var used = new HashSet<int>();
        var currentIndex = startIndex;

        while (currentIndex >= 0 && used.Add(currentIndex))
        {
            var current = directedEdges[currentIndex];
            ordered.Add((current.Row, current.Col, current.EdgeType, current.PositionIndex));

            currentIndex = directedEdges
                .Select((e, i) => (Edge: e, Index: i))
                .Where(x => !used.Contains(x.Index) && x.Edge.Sx == current.Ex && x.Edge.Sy == current.Ey)
                .OrderBy(x => GetTurnPriority(current.EdgeType, x.Edge.EdgeType))
                .Select(x => x.Index)
                .DefaultIfEmpty(-1)
                .First();
        }

        if (ordered.Count != directedEdges.Count)
        {
            foreach (var e in directedEdges.Where((_, i) => !used.Contains(i)))
            {
                ordered.Add((e.Row, e.Col, e.EdgeType, e.PositionIndex));
            }
        }

        var entrance = GetEntranceEdge();
        var idx = ordered.FindIndex(x => x.Row == entrance.Row && x.Col == entrance.Col && x.EdgeType == entrance.EdgeType);
        if (idx >= 0)
        {
            ordered = ordered.Skip(idx + 1).Concat(ordered.Take(idx)).ToList();
        }

        return ordered;
    }

    private (int Sx, int Sy, int Ex, int Ey) GetDirectedBoundaryLine(int row, int col, int edgeType)
    {
        var left = col - 1;
        var right = col;
        var top = row - 1;
        var bottom = row;

        return edgeType switch
        {
            1 => (left, top, right, top),
            2 => (right, top, right, bottom),
            3 => (right, bottom, left, bottom),
            4 => (left, bottom, left, top),
            _ => (left, top, right, top)
        };
    }

    private static int GetTurnPriority(int currentEdgeType, int nextEdgeType)
    {
        var rightTurn = currentEdgeType switch { 1 => 2, 2 => 3, 3 => 4, 4 => 1, _ => nextEdgeType };
        var straight = currentEdgeType;
        var leftTurn = currentEdgeType switch { 1 => 4, 4 => 3, 3 => 2, 2 => 1, _ => nextEdgeType };

        if (nextEdgeType == rightTurn) return 0;
        if (nextEdgeType == straight) return 1;
        if (nextEdgeType == leftTurn) return 2;
        return 3;
    }
    private void UpdateWindowNumbers()
    {
        var entrance = GetEntranceEdge();
        windowItemViewModel.updateWindowNumber(entrance.Row, entrance.Col, entrance.EdgeType, 1, GetOrderedEdges());
    }

    private void RemoveInvalidWindows()
    {
        var valid = GetExteriorEdges().Select(x => (x.Row, x.Col, x.EdgeType)).ToHashSet();
        foreach (var w in windowItemViewModel.existWindows)
        {
            WindowItemViewModel.NormalizePlacement(w);
            if (!valid.Contains((w.CellRow, w.CellCol, w.EdgeType))) w.DeleteFlag = true;
        }
        windowItemViewModel.addedWindows = windowItemViewModel.addedWindows
            .Where(w => valid.Contains((w.CellRow, w.CellCol, w.EdgeType)))
            .ToList();
    }

    private (int Row, int Col, int EdgeType) GetEntranceEdge()
    {
        if (template is null) return (1, 1, 1);

        var edgeType = template.WallNumber <= 0 ? 1 : template.WallNumber;
        var pos = template.EntrancePositionNumber <= 0 ? 1 : template.EntrancePositionNumber;

        var found = GetExteriorEdges().FirstOrDefault(e => e.EdgeType == edgeType && GetEntrancePositionIndex(e.Row, e.Col, e.EdgeType) == pos);
        if (found != default) return found;

        return GetExteriorEdges().FirstOrDefault();
    }

    private static int GetEntrancePositionIndex(int row, int col, int edgeType)
        => edgeType == 1 || edgeType == 3 ? col : row;

    private int CellX(int col) => canvasX + (col - 1) * cellSize;
    private int CellY(int row) => canvasY + (row - 1) * cellSize;

    private (int X, int Y) GetEdgeCenter(int row, int col, int edgeType)
    {
        var x = CellX(col);
        var y = CellY(row);
        return edgeType switch
        {
            1 => (x + cellSize / 2, y),
            2 => (x + cellSize, y + cellSize / 2),
            3 => (x + cellSize / 2, y + cellSize),
            4 => (x, y + cellSize / 2),
            _ => (x, y)
        };
    }

    private (int X1, int Y1, int X2, int Y2) GetEdgeLine(int row, int col, int edgeType)
    {
        var x = CellX(col);
        var y = CellY(row);
        return edgeType switch
        {
            1 => (x, y, x + cellSize, y),
            2 => (x + cellSize, y, x + cellSize, y + cellSize),
            3 => (x, y + cellSize, x + cellSize, y + cellSize),
            4 => (x, y, x, y + cellSize),
            _ => (x, y, x, y)
        };
    }

    private (int X, int Y, int Width, int Height) GetEdgeHitRect(int row, int col, int edgeType)
    {
        var c = GetEdgeCenter(row, col, edgeType);
        return IsHorizontalEdge(edgeType)
            ? (c.X - cellSize / 2, c.Y - 12, cellSize, 24)
            : (c.X - 12, c.Y - cellSize / 2, 24, cellSize);
    }

    private RenderFragment DrawWindow(WindowNumberViewModel window) => builder =>
    {
        WindowItemViewModel.NormalizePlacement(window);
        var pos = GetWindowPosition(window.CellRow, window.CellCol, window.EdgeType);
        var isHorizontal = IsHorizontalEdge(window.EdgeType);
        var seq = 0;

        builder.OpenElement(seq++, "rect");
        builder.AddAttribute(seq++, "x", pos.X);
        builder.AddAttribute(seq++, "y", pos.Y);
        builder.AddAttribute(seq++, "width", isHorizontal ? horizontalWindowWidth : verticalWindowWidth);
        builder.AddAttribute(seq++, "height", isHorizontal ? horizontalWindowHeight : verticalWindowHeight);
        builder.AddAttribute(seq++, "fill", "skyblue");
        builder.AddAttribute(seq++, "stroke", "black");
        builder.CloseElement();

        builder.OpenElement(seq++, "text");
        builder.AddAttribute(seq++, "x", pos.X + (isHorizontal ? horizontalWindowWidth / 4 : 20));
        builder.AddAttribute(seq++, "y", pos.Y + (isHorizontal ? (window.WallNumber == 1 ? -(horizontalWindowHeight / 2) : 22) : 22));
        builder.AddAttribute(seq++, "font-size", "12");
        builder.AddAttribute(seq++, "text-anchor", "middle");
        builder.AddAttribute(seq++, "fill", "black");
        builder.AddContent(seq++, $"{window.WindowNumber}:");
        builder.CloseElement();

        if (!string.IsNullOrWhiteSpace(window.ModelNumber))
        {
            builder.OpenElement(seq++, "text");
            builder.AddAttribute(seq++, "x", pos.X + (isHorizontal ? horizontalWindowWidth / 2 : 30));
            builder.AddAttribute(seq++, "y", pos.Y + (isHorizontal ? 34 : 22));
            builder.AddAttribute(seq++, "font-size", "12");
            builder.AddAttribute(seq++, "text-anchor", "middle");
            builder.AddAttribute(seq++, "fill", "black");
            builder.AddContent(seq++, window.ModelNumber);
            builder.CloseElement();
        }
    };

    private (int X, int Y) GetWindowPosition(int row, int col, int edgeType)
    {
        var c = GetEdgeCenter(row, col, edgeType);
        return edgeType switch
        {
            1 => (c.X - horizontalWindowWidth / 2, c.Y - horizontalWindowHeight / 2),
            2 => (c.X - verticalWindowWidth / 2, c.Y - verticalWindowHeight / 2),
            3 => (c.X - horizontalWindowWidth / 2, c.Y - horizontalWindowHeight / 2),
            4 => (c.X - verticalWindowWidth / 2, c.Y - verticalWindowHeight / 2),
            _ => (c.X, c.Y)
        };
    }

    private static bool IsHorizontalEdge(int edgeType) => edgeType == 1 || edgeType == 3;

    private string GetEntrancePath(int cx, int cy, int edgeType)
    {
        var r = entranceR;
        return edgeType switch
        {
            1 => $"M {cx + (r / 2)} {cy} L {cx - r + (r / 2)} {cy} A {r} {r} 0 0 1 {cx + (r / 2)} {cy - r} Z",
            2 => $"M {cx} {cy + (r / 2)} L {cx} {cy - r + (r / 2)} A {r} {r} 0 0 1 {cx + r} {cy + (r / 2)} Z",
            3 => $"M {cx - (r / 2)} {cy} L {cx + r - (r / 2)} {cy} A {r} {r} 0 0 1 {cx - (r / 2)} {cy + r} Z",
            4 => $"M {cx} {cy - (r / 2)} L {cx} {cy + r - (r / 2)} A {r} {r} 0 0 1 {cx - r} {cy - (r / 2)} Z",
            _ => string.Empty
        };
    }

    private async void SaveClicked()
    {
        if (template is null) return;

        if (string.IsNullOrWhiteSpace(template.Name))
        {
            await DialogService.Alert("テンプレート名称を入力してください。", "確認");
            return;
        }

        UpdateWindowNumbers();

        if (templateId <= 0 || template.Id <= 0)
        {
            var addedTemplate = await floorPlanTemplateService.AddFloorPlanTemplate(template);
            if (addedTemplate is null) return;

            template.Id = addedTemplate.Id;
            foreach (var item in windowItemViewModel.addedWindows)
            {
                item.FloorPlanId = template.Id;
            }

            if (windowItemViewModel.addedWindows.Any())
            {
                await windowNumberTemplateService.AddWindowNumberTemplate(windowItemViewModel.addedWindows);
            }
        }
        else
        {
            await windowNumberTemplateService.EditWindowNumberTemplate(windowItemViewModel.existWindows);
            if (windowItemViewModel.addedWindows.Any())
            {
                await windowNumberTemplateService.AddWindowNumberTemplate(windowItemViewModel.addedWindows);
            }
            await floorPlanTemplateService.EditFloorPlanTemplate(template);
        }

        DialogService.Close(true);
    }

    private void GoBack()
    {
        if (bProcessing) return;
        DialogService.Close(false);
    }
}

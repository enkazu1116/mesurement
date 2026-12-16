using MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement;
using MeasurementApp.Components.Pages;
using MeasurementApp.Features.WindowLayout;
using MeasurementApp.Models;
using MeasurementApp.Models.Dto;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace MeasurementApp.Components.Dialog.WindowLayout;

public partial class WindowLayoutDialog
{

    [Parameter] public int roomId { get; set; }

    public int floorNumber;
    public int roomNumber;

    private readonly int canvasX = 30;
    private readonly int canvasY = 30;
    private readonly int wallWidth = 260;
    private readonly int wallHeight = 260;
    private readonly int entranceR = 20;
    private readonly int maxWindows = 5;
    private readonly int innerLineCount = 4;
    private readonly int horizontalWindowWidth = 35;
    private readonly int horizontalWindowHeight = 10;
    private readonly int verticalWindowWidth = 10;
    private readonly int verticalWindowHeight = 35;

    private FloorPlanViewModel? floorPlans;
    private List<WindowDetailDto> windowDetails = new();
    private List<WindowNumberViewModel> ActiveWindows
        => floorPlans?.Windows
            ?.Where(x => WindowItemViewModel.ShouldUseWindow(x, HasDisabledCells()))
            .OrderBy(x => x.WindowNumber)
            .ToList() ?? new List<WindowNumberViewModel>();

    private bool bProcessing = false;
    private int? selectedWindowId;
    private bool changed = false;

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        bProcessing = true;
        await InvokeAsync(StateHasChanged);

        floorNumber = HeaderService.selFloorNumber;
        roomNumber = HeaderService.selRoomViewModel.RoomNumber;
        floorPlans = await floorPlanService.GetFloorPlans(roomId);

        windowDetails.Clear();

        if (floorPlans is not null && ActiveWindows.Count > 0)
        {
            foreach (var item in ActiveWindows)
            {
                var windowDetail = await WindowDetailService.GetWindowDetail(item.Id);
                if (windowDetail is not null)
                {
                    windowDetails.Add(windowDetail);
                }
            }
        }

        bProcessing = false;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnClickWindowMap(WindowNumberViewModel window)
    {
        selectedWindowId = window.Id;
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnClickMeasurementSummary(WindowNumberViewModel window)
    {
        HeaderService.selWindowId = window.Id;
        HeaderService.selWindowNo = window.WindowNumber;
        await DialogService.OpenAsync<WindowMeasurementSummary>(
            $"部屋 {roomNumber}　窓番:{window.WindowNumber}　計測表",
            new Dictionary<string, object> { ["windowId"] = window.Id },
            BuildLargeDialogOptions("100vw", "80vh"));
    }

    private async Task OnClickAllMeasurementSummary()
    {
        await DialogService.OpenAsync<WindowMeasurementSummaryAll>(
            $"部屋 {roomNumber}　全窓 計測表",
            new Dictionary<string, object> { ["roomId"] = roomId },
            BuildLargeDialogOptions("100vw", "80vh"));
    }

    private async Task OnClickWindow(WindowNumberViewModel window)
    {
        HeaderService.selWindowId = window.Id;
        HeaderService.selWindowNo = window.WindowNumber;
        await DialogService.OpenAsync<WindowMeasurementList>(
            $"窓 {window.WindowNumber} 確認 / 編集",
            new Dictionary<string, object> { ["windowId"] = window.Id },
            BuildLargeDialogOptions("1200px", "100vh"));

        await LoadAsync();
    }

    private async Task OnClickPhoto(WindowNumberViewModel window)
    {
        HeaderService.selWindowId = window.Id;
        HeaderService.selWindowNo = window.WindowNumber;
        await DialogService.OpenAsync<PhotoIndex>(
            $"窓番:{window.WindowNumber} 符号:{window.ModelNumber}",
            new Dictionary<string, object> { ["WindowNumberId"] = window.Id, ["IsDialog"] = true },
            BuildLargeDialogOptions("1080px", "88vh"));
    }

    private string GetStatusText(WindowNumberViewModel window)
        => window.CompleteFlag ? "完了" : "未完了";

    private string GetStatusBadgeClass(WindowNumberViewModel window)
        => window.CompleteFlag ? "status-badge status-complete"
                               : "status-badge status-incomplete";

    private string GetCompleteActionText(WindowNumberViewModel window)
        => window.CompleteFlag ? "未完に戻す" : "完了にする";

    private string GetCompleteActionIcon(WindowNumberViewModel window)
        => window.CompleteFlag ? "undo" : "check_circle";

    private ButtonStyle GetCompleteActionButtonStyle(WindowNumberViewModel window)
        => window.CompleteFlag ? ButtonStyle.Danger : ButtonStyle.Success;

    private string GetCompleteActionButtonClass(WindowNumberViewModel window)
        => window.CompleteFlag ? string.Empty : "complete-action-accent";

    private void OnRowRender(RowRenderEventArgs<WindowNumberViewModel> args)
    {
        var classes = new List<string>();

        classes.Add(args.Data.CompleteFlag ? "row-complete" : "row-incomplete");

        if (selectedWindowId == args.Data.Id)
        {
            classes.Add("focused-row");
        }

        var newClass = string.Join(" ", classes);

        if (args.Attributes.ContainsKey("class"))
        {
            args.Attributes["class"] = $"{args.Attributes["class"]} {newClass}";
        }
        else
        {
            args.Attributes.Add("class", newClass);
        }
    }

    private async Task ToggleComplete(WindowNumberViewModel window)
    {
        var oldValue = window.CompleteFlag;
        var newValue = !oldValue;

        if (oldValue && !newValue)
        {
            var confirm = await DialogService.Confirm(
                "計測完了を解除すると未完了扱いになります。よろしいですか？",
                "確認",
                new ConfirmOptions
                {
                    OkButtonText = "OK",
                    CancelButtonText = "キャンセル"
                });

            if (confirm != true)
            {
                return;
            }
        }

        var windowNumber = await WindowNumberService.GetWindowNumber(window.Id);
        if (windowNumber is null)
        {
            await DialogService.Alert("更新対象の窓情報が取得できません。", "エラー");
            return;
        }

        windowNumber.CompleteFlag = newValue;

        var res = await WindowNumberService.EditWindowNumber(new List<WindowNumberViewModel> { windowNumber });
        if (res is null || !res.IsSuccessStatusCode)
        {
            await DialogService.Alert("窓情報の更新に失敗しました。", "エラー");
            return;
        }

        window.CompleteFlag = newValue;
        await InvokeAsync(StateHasChanged);
    }

    private async Task EditClick()
    {
        var result = await DialogService.OpenAsync<WindowLayoutEdit>(
            $"部屋 {roomNumber} キープラン図を編集",
            new Dictionary<string, object> { ["roomId"] = roomId },
            BuildLargeDialogOptions("500px", "600px"));

        if (result is bool b && b)
        {
            await LoadAsync();
        }
    }

    private static DialogOptions BuildLargeDialogOptions(string width, string height)
        => new DialogOptions
        {
            Width = width,
            Height = height,
            Resizable = true,
            Draggable = true,
            CloseDialogOnOverlayClick = false,
            // Style = "max-width: calc(100vw - 48px); max-height: calc(100vh - 48px);"
        };

    private RenderFragment DrawWindow(WindowNumberViewModel window) => builder =>
    {
        WindowItemViewModel.NormalizePlacement(window);
        var pos = GetWindowPosition(window.CellRow, window.CellCol, window.EdgeType);
        var isHorizontal = IsHorizontalEdge(window.EdgeType);
        var modelNumber = windowDetails.FirstOrDefault(x => x.WindowNumberId == window.Id)?.ModelNumber ?? window.ModelNumber;
        var seq = 0;

        builder.OpenElement(seq++, "rect");
        builder.AddAttribute(seq++, "x", pos.X);
        builder.AddAttribute(seq++, "y", pos.Y);
        builder.AddAttribute(seq++, "width", isHorizontal ? horizontalWindowWidth : verticalWindowWidth);
        builder.AddAttribute(seq++, "height", isHorizontal ? horizontalWindowHeight : verticalWindowHeight);
        builder.AddAttribute(seq++, "fill", "skyblue");
        builder.AddAttribute(seq++, "stroke", "black");
        builder.AddAttribute(seq++, "onclick", EventCallback.Factory.Create(this, () => OnClickWindowMap(window)));
        builder.CloseElement();

        builder.OpenElement(seq++, "text");
        builder.AddAttribute(seq++, "x", pos.X + (isHorizontal ? horizontalWindowWidth / 2 : 20));
        builder.AddAttribute(seq++, "y", pos.Y + (isHorizontal ? 22 : 10));
        builder.AddAttribute(seq++, "font-size", "12");
        builder.AddAttribute(seq++, "text-anchor", "middle");
        builder.AddAttribute(seq++, "fill", "black");
        builder.AddContent(seq++, $"{window.WindowNumber}:");
        builder.CloseElement();

        if (!string.IsNullOrWhiteSpace(modelNumber))
        {
            builder.OpenElement(seq++, "text");
            builder.AddAttribute(seq++, "x", pos.X + (isHorizontal ? horizontalWindowWidth / 2 : 30));
            builder.AddAttribute(seq++, "y", pos.Y + (isHorizontal ? 34 : 22));
            builder.AddAttribute(seq++, "font-size", "12");
            builder.AddAttribute(seq++, "text-anchor", "middle");
            builder.AddAttribute(seq++, "fill", "black");
            builder.AddContent(seq++, modelNumber);
            builder.CloseElement();
        }
    };

    private const int gridCount = 5;
    private WindowLayoutSvgGeometry Geometry => new(
        gridCount, canvasX, canvasY, wallWidth,
        horizontalWindowWidth, horizontalWindowHeight,
        verticalWindowWidth, verticalWindowHeight, entranceR);

    private int cellSize => Geometry.CellSize;
    private static bool IsHorizontalEdge(int edgeType) => WindowLayoutSvgGeometry.IsHorizontalEdge(edgeType);
    private int CellX(int col) => Geometry.CellX(col);
    private int CellY(int row) => Geometry.CellY(row);
    private bool HasDisabledCells() => floorPlans?.DisabledCells?.Any(x => !x.DeleteFlag) == true;
    private bool IsDisabledCell(int row, int col) => WindowLayoutSvgGeometry.IsDisabledCell(floorPlans?.DisabledCells, row, col);
    private IEnumerable<(int Row, int Col, int EdgeType)> GetExteriorEdges() => Geometry.GetExteriorEdges(floorPlans?.DisabledCells);

    private (int Row, int Col, int EdgeType) GetEntranceEdge()
        => floorPlans is null ? (1, 1, 1) : Geometry.GetEntranceEdge(floorPlans.DisabledCells, floorPlans.WallNumber, floorPlans.EntrancePositionNumber);

    private (int X, int Y) GetEdgeCenter(int row, int col, int edgeType) => Geometry.GetEdgeCenter(row, col, edgeType);
    private (int X1, int Y1, int X2, int Y2) GetEdgeLine(int row, int col, int edgeType) => Geometry.GetEdgeLine(row, col, edgeType);
    private (int X, int Y) GetWindowPosition(int row, int col, int edgeType) => Geometry.GetWindowPosition(row, col, edgeType);
    private string GetEntrancePath(int cx, int cy, int wallNumber) => Geometry.GetEntrancePath(cx, cy, wallNumber);
}

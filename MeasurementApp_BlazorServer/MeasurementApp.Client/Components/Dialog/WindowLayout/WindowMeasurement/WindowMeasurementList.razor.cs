using System.Net;
using System.Reflection;
using MeasurementApp.Components.Dialog;
using MeasurementApp.Components.Dialog._Common;
using MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement.InputHelper;
using MeasurementApp.Features.WindowMeasurement;
using MeasurementApp.Models;
using MeasurementApp.Models.Dto;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;

namespace MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement;

public partial class WindowMeasurementList
{

    // ※ SVG内の data-measure-id と一致させてください
    private List<MeasureBoard.MeasureItem> items = new();

    string _pageTitle = string.Empty;

    private MeasureBoard? _boardRef;

    // 現在選択中の図
    private string _currentDiagram = "front";

    [Parameter]
    public int windowId { get; set; }

    enum MeasDeviceType
    {
        Laser = 0,
        Caliper
    };

    private List<RowDef> rows = new();

    private bool isChange = false;
    private bool isExpandSheet = false;

    public int floorNumber;
    public int roomNumber;

    WindowDetailDto? windowDetail = new WindowDetailDto();

    private string searchText = string.Empty;

    bool bProcessing = false;
    bool bOnFucus = false;
    bool bDispLegend = false;
    bool bOnCloseLegend = true;
    bool kbOpen;

    string selectedRowId = string.Empty;
    string helpDispRowId = string.Empty;
    string legendSvgName = string.Empty;

    [CascadingParameter(Name = "PageName")] protected EventCallback<string> SetPageTitle { get; set; }
    [CascadingParameter(Name = "FooterDisp")] protected EventCallback<bool> SetFooterDisp { get; set; }

    private IJSObjectReference? _scrollMod;
    private IJSObjectReference? _sheetMod;

    // ドロップダウン用データ
    List<string> ManufacturerItems = new()
    {
        "三協",
        "YKK",
        "LIXIL"
    };

    private string _sheetButtonLabel = "最大化";
    private static double _expandSheetMin = 0.25;
    private static double _expandSheetMax = 0.78;
    private List<double>? _snaps; // シート画面高比率


    protected static string? BuildInputStyle(string? width)
        => WindowDetailFieldAccessor.BuildInputStyle(width);

    protected override async void OnInitialized()
    {
        FooterService.SetFooterType(FooterService.FooterType.WindowDetail);
        floorNumber = HeaderService.selFloorNumber;
        roomNumber = HeaderService.selRoomViewModel.RoomNumber;

        _pageTitle = $"顧客：{HeaderService.selCustomerName}\n" +
        $"現場：{HeaderService.selSiteName}\n" +
        $"棟：No.{HeaderService.selBuildingNo} － {HeaderService.selBuildingName}\n" +
        $"{floorNumber}階　　部屋番：{roomNumber}　　" +
        $"窓番：{HeaderService.selWindowNo}";
        await SetPageTitle.InvokeAsync(_pageTitle);
        await SetFooterDisp.InvokeAsync(true);

        windowDetail = await WindowDetailService.GetWindowDetail(windowId);

        // 行定義から MeasureBoard の項目へ変換
        items = rows
            .Select(r =>
            {
                var id = ExtractMeasureId(r.Id);    // ex. "W1", "H2", "WM" など
                var diagram = r.Diagram;            // "top"/"front"/"side"
                return new MeasureBoard.MeasureItem
                {
                    Diagram = diagram,
                    MeasureId = id,
                    Label = r.Label,
                    Value = GetValue(r) // 既存値があれば流し込む
                };
            })
            .ToList();

        _calcCompleteH = items.Where(
                i => i.Diagram == "front" &&
                (i.MeasureId == "H1" || i.MeasureId == "H2" || i.MeasureId == "H3") &&
                i.Value > 0
            ).Any();

        _calcCompleteNH = items.Where(
                i => i.Diagram == "side" &&
                (i.MeasureId == "NH1" || i.MeasureId == "NH2" || i.MeasureId == "NH3") &&
                i.Value > 0
            ).Any();

        _calcCompleteGH = items.Where(
                i => i.Diagram == "side" &&
                (i.MeasureId == "GH1" || i.MeasureId == "GH2" || i.MeasureId == "GH3") &&
                i.Value > 0
            ).Any();

        StateHasChanged();
    }

    // ページが変更された時の処理
    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        Dispose();
    }

    // 破棄処理
    private void Dispose()
    {
    }

    protected override void OnParametersSet()
    {
        // items が変更されるたびに反映したい場合はここで生成
        rows = RowDefinitions.Create(windowDetail);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            //await JS.InvokeVoidAsync("kb.init");
            _scrollMod = await JS.InvokeAsync<IJSObjectReference>("import", "./js/scroll-helper.js");
            _sheetMod = await JS.InvokeAsync<IJSObjectReference>("import", "./js/dock-sheet.js");
        }
    }

    protected override async Task OnInitializedAsync()
    {
    }

    // SVGタップ → 対応する行へスクロール
    private async Task OnFocusRequestFromBoard(MeasureBoard.MeasureResult m)
    {
        if (_boardRef is not null && _boardRef._scrollStop)
        {
            return;
        }

        var row = rows.FirstOrDefault(r => r.Id == m.MeasureId && r.Diagram == m.Diagram);
        if (row is null)
        {
            return;
        }

        selectedRowId = row.RowId;
        StateHasChanged();

        if (_scrollMod is not null)
        {
            await _scrollMod.InvokeVoidAsync("ScrollId", "item-list", row.RowId);
        }

        await Task.Delay(80);

        await JS.InvokeVoidAsync("focusHelper.focusAndSelectFirstInputInRow", row.RowId);
    }

    // SVGでOK確定→フォームへ反映
    private async Task OnMeasuredFromBoard(MeasureBoard.MeasureResult m)
    {
        // MeasureId から該当 Row を引く
        var row = rows.FirstOrDefault(r => ExtractMeasureId(r.Label) == m.MeasureId && r.Diagram == m.Diagram);
        if (row is null) return;

        SetValue(row, m.Value); // ViewModel へ値を格納（既存の実装に合わせて）

        // 行の見た目更新（グレーアウト）
        StateHasChanged();

        // 自動計算ダイアログ判定
        // H1～3が確定したら、NH、GHの自動計算ダイアログを表示
        if (m.Diagram == "front" &&
            (m.MeasureId == "H1" ||
             m.MeasureId == "H2" ||
             m.MeasureId == "H3"))
        {
            var item_h1 = items.Where(x => x.MeasureId == "H1").FirstOrDefault();
            var item_h2 = items.Where(x => x.MeasureId == "H2").FirstOrDefault();
            var item_h3 = items.Where(x => x.MeasureId == "H3").FirstOrDefault();

            if (item_h1!.ChangedValue ||
                item_h2!.ChangedValue ||
                item_h3!.ChangedValue)
            {
                item_h1!.ChangedValue = false;
                item_h2!.ChangedValue = false;
                item_h3!.ChangedValue = false;
                await TryPromptComputeNHfromH();
                await TryPromptComputeGHfromH();
            }
        }
        else if (m.Diagram == "side" &&
            (m.MeasureId == "NH1" ||
             m.MeasureId == "NH2" ||
             m.MeasureId == "NH3"))
        {
            var item_nh1 = items.Where(x => x.MeasureId == "NH1").FirstOrDefault();
            var item_nh2 = items.Where(x => x.MeasureId == "NH2").FirstOrDefault();
            var item_nh3 = items.Where(x => x.MeasureId == "NH3").FirstOrDefault();
            var item_nc1 = items.Where(x => x.MeasureId == "NC1").FirstOrDefault();
            var item_nc2 = items.Where(x => x.MeasureId == "NC2").FirstOrDefault();

            if (item_nh1!.ChangedValue ||
                item_nh2!.ChangedValue ||
                item_nh3!.ChangedValue ||
                item_nc1!.ChangedValue ||
                item_nc2!.ChangedValue)
            {
                item_nh1!.ChangedValue = false;
                item_nh2!.ChangedValue = false;
                item_nh3!.ChangedValue = false;
                item_nc1!.ChangedValue = false;
                item_nc2!.ChangedValue = false;
                await TryPromptComputeHfromNH();
                await TryPromptComputeNCfromNH();
            }
        }

        else if (m.Diagram == "side" &&
            (m.MeasureId == "GH1" ||
             m.MeasureId == "GH2" ||
             m.MeasureId == "GH3"))
        {
            var item_gh1 = items.Where(x => x.MeasureId == "GH1").FirstOrDefault();
            var item_gh2 = items.Where(x => x.MeasureId == "GH2").FirstOrDefault();
            var item_gh3 = items.Where(x => x.MeasureId == "GH3").FirstOrDefault();

            if (item_gh1!.ChangedValue ||
                item_gh2!.ChangedValue ||
                item_gh3!.ChangedValue)
            {
                item_gh1!.ChangedValue = false;
                item_gh2!.ChangedValue = false;
                item_gh3!.ChangedValue = false;
                await TryPromptComputeHfromNH();
            }
        }
        else if (m.Diagram == "side" &&
            (m.MeasureId == "NC1" ||
             m.MeasureId == "NC2"))
        {
            await TryPromptComputeHfromNC();
            await TryPromptComputeNCfromNH();
        }
        else if (m.Diagram == "side" &&
            (m.MeasureId == "GC1" ||
             m.MeasureId == "GC2"))
        {
            await TryPromptComputeHfromGC();
        }
    }

    // 計測値の取得
    private double? GetValue(RowDef row)
    {
        var prop = typeof(WindowDetailDto).GetProperty(row.Property);
        if (prop == null) return null;
        var val = prop.GetValue(windowDetail);
        return val as double? ?? (val is double d ? d : (double?)null);
    }

    // 計測値の設定(リスト項目と図面項目の数値を設定)
    private void SetValue(RowDef row, double? value)
    {
        var prop = typeof(WindowDetailDto).GetProperty(row.Property);
        if (prop == null)
        {
            return;
        }
        prop.SetValue(windowDetail, value);

        var item = items.Where(x => x.MeasureId == row.Id).FirstOrDefault();
        if (item == null)
        {
            return;
        }

        item.Value = value;
    }

    // 二方向バインドのヘルパ（数値/テキスト）
    private double? BindNumber(RowDef row)
    {
        return GetValue(row);
    }
    private void BindNumber(RowDef row, double? v)
    {
        SetValue(row, v);
    }
    private string? BindText(RowDef row)
    {
        var p = typeof(WindowDetailDto).GetProperty(row.Property);
        return p?.GetValue(windowDetail) as string;
    }
    private void BindText(RowDef row, string? v)
    {
        var p = typeof(WindowDetailDto).GetProperty(row.Property);
        p?.SetValue(windowDetail, v);
    }

    private static string ExtractMeasureId(string label)
        => WindowDetailFieldAccessor.ExtractMeasureId(label);

    /// <summary>
    /// 測定器入力
    /// </summary>
    /// <param name="propertyName"></param>
    /// <param name="currentValue"></param>
    /// <returns></returns>
    async Task MeasDeviceInput(string propertyName, double? currentValue, MeasDeviceType deviceType)
    {
        double? retValue = null;
        double dialogValue = 0.0;

        if (currentValue != null)
        {
            if (deviceType == MeasDeviceType.Laser)
            {   // レーザ測定器の場合メートル単位にしてダイアログに渡す
                dialogValue = (double)currentValue / 1000;
            }
            else
            {
                dialogValue = (double)currentValue;
            }
        }

        retValue = await InputDialog(propertyName, dialogValue);

        if (retValue != null)
        {
            if (deviceType == MeasDeviceType.Laser)
            {
                // レーザー距離計はm単位なので、mm単位に変換
                retValue *= 1000;
            }
        }
        else
        {
            return;
        }

        // プロパティ名でViewModelに値を動的に設定
        var prop = typeof(WindowDetailDto).GetProperty(propertyName);
        prop?.SetValue(windowDetail, retValue);
    }

    /// <summary>
    /// 入力用ダイアログ表示
    /// </summary>
    /// <param name="propertyName"></param>
    /// <param name="currentValue"></param>
    /// <returns></returns>
    async Task<double?> InputDialog(string propertyName, double? currentValue)
    {
        var parameters = new Dictionary<string, object>
    {
    { "CurrentValue", currentValue }
    };

        var result = await DialogService.OpenAsync<NumberInputDialog>(
        "数値入力",
        parameters,
        new DialogOptions() { Width = "400px", Height = "200px" }
        );

        if (result == null)
        {
            return null;
        }

        return (double)result;
    }

    private void OnChange()
    {
        if (!isChange)
        {
            isChange = true;
        }
    }

    /// <summary>
    /// ダイアログ起動（共通）
    /// </summary>
    /// <param name="picker"></param>
    /// <param name="propertyName"></param>
    /// <returns></returns>
    protected async Task OpenPickerAsync(PickerType picker, string propertyName)
    {
        DialogOptions options = picker switch
        {
            PickerType.Direction => new DialogOptions { Width = "420px", Resizable = false, Draggable = true, CloseDialogOnOverlayClick = true },
            _ => new DialogOptions { Width = "50vw", Resizable = true, Draggable = true, CloseDialogOnOverlayClick = true }
        };

        object? result = null;

        switch (picker)
        {
            case PickerType.Manufacturer:
                // メーカー選択ダイアログ（既存の ManufacturerSelectDialog を使用）
                result = await DialogService.OpenAsync<ManufacturerSelectDialog>("メーカーを選択", null, options);
                break;

            case PickerType.WindowType:
                // メーカー選択ダイアログ（既存の ManufacturerSelectDialog を使用）
                result = await DialogService.OpenAsync<WindowTypeSelectDialog>("窓種類を選択", null, options);
                break;

            case PickerType.Direction:
                // 開き勝手選択ダイアログ（本回答の Components/DirectionSelectDialog を使用）
                result = await DialogService.OpenAsync<DirectionSelectDialog>("開き勝手を選択", null, options);
                break;

            default:
                return;
        }

        if (result is string selected && !string.IsNullOrWhiteSpace(selected))
        {
            // そのままプロパティに反映
            SetString(propertyName, selected); // "R"/"L" やメーカー名をセット
            OnChange();
        }
    }

    async Task OnHelp(string propertyName, string? paramName, string id)
    {
        string title = string.Empty;
        string message = string.Empty;

        selectedRowId = id;
        helpDispRowId = id;

        var parameters = new Dictionary<string, object>
    {
    { "Message", message }
    };

        switch (propertyName)
        {
            case "WindowType1":
                title = "窓種類";
                message = "H:引き違い\nSP:すべり出し\nF:FIX\nD:ドア\nWD:親子ドア/両開きドア";
                parameters["Message"] = message;
                await DialogService.OpenAsync<MeasGuideDialog>(
                title,
                parameters,
                new DialogOptions() { Width = "450px", Height = "250px", CloseDialogOnOverlayClick = true }
                );

                break;

            case "Direction":
                title = "開き勝手";
                message = "右吊元（R）\n左吊元（L）\n\n開き勝手は、外観から見た丁番位置";
                parameters["Message"] = message;
                await DialogService.OpenAsync<MeasGuideDialog>(
                title,
                parameters,
                new DialogOptions() { Width = "450px", Height = "250px", CloseDialogOnOverlayClick = true }
                );

                break;

            default:
                if (string.IsNullOrEmpty(paramName))
                {
                    break;
                }

                legendSvgName = paramName;
                if (!bDispLegend)
                {
                    bOnCloseLegend = false;
                    bDispLegend = true;
                    StateHasChanged();
                    if (_scrollMod != null)
                    {
                        await _scrollMod.InvokeVoidAsync("ScrollId", "item-list", id);
                    }
                }

                break;
        }

    }

    void OnItemTitleClick(string name, string id)
    {
        legendSvgName = name;
        bDispLegend = true;
    }

    void OnCloseLegend()
    {
        bOnCloseLegend = true;
        bDispLegend = false;
    }

    // 登録ボタン押下
    private async void OnClickSave()
    {
        if (windowDetail == null || bProcessing)
        {
            return;
        }

        try
        {
            bProcessing = true;
            StateHasChanged();

            await WindowDetailService.EditWindowDetail(windowDetail);

            isChange = false;

#if !_SAVE_AND_CONFIRM
            await DialogService.Alert($"保存しました。", "");
#else
    var ok = await DialogService.OpenAsync<ConfirmDialog>(
    "完了確認",
    new Dictionary<string, object>
    {
    ["Message"] =
    (RenderFragment)(b => b.AddMarkupContent(
    0,
    $"計測情報を保存しました。<br>" +
    $"計測を完了しますか？<br>"
    )
    ),
    ["OkText"] = "OK",
    ["OkBtnStyle"] = ButtonStyle.Success,
    },
    new DialogOptions { Icon = "", Width = "440px", Height = "auto", CloseDialogOnOverlayClick = true }
    );

    if (ok)
    {
    WindowNumberViewModel? windowNumber = await WindowNumberService.GetWindowNumber(windowDetail.WindowNumberId);
    if (windowNumber == null)
    {
    var errMsg = "更新対象の窓情報が取得できません。";
    await DialogService.Alert(errMsg, "エラー");
    throw (new Exception(errMsg));
    }
    else
    {
    windowNumber.CompleteFlag = true;
    List<WindowNumberViewModel> list = new List<WindowNumberViewModel>();
    list.Add(windowNumber);
    var res = await WindowNumberService.EditWindowNumber(list);
    if (res == null || !res.IsSuccessStatusCode)
    {   // エラー
    var errMsg = "窓情報の更新に失敗しました。";
    await DialogService.Alert(errMsg, "エラー");
    throw (new Exception(errMsg));
    }

    GoBack();
    }
    }
#endif
        }
        catch (Exception ex)
        {

        }
        finally
        {
            bProcessing = false;
            StateHasChanged();
            DialogService.Close(true);
        }
    }

    protected string GetString(string propertyName)
        => WindowDetailFieldAccessor.GetString(windowDetail, propertyName);

    protected void SetString(string propertyName, string value)
    {
        if (WindowDetailFieldAccessor.SetString(windowDetail, propertyName, value))
        {
            StateHasChanged();
        }
    }

    protected decimal? GetDecimal(string propertyName)
        => WindowDetailFieldAccessor.GetDecimal(windowDetail, propertyName);

    protected async Task SetDecimal(string propertyName, decimal? value)
    {
        if (!WindowDetailFieldAccessor.SetDecimal(windowDetail, propertyName, value))
        {
            return;
        }

        // MeasureBoard 側へ反映依頼（入力済み＝true）
        if (_boardRef is not null)
            await _boardRef.SetDoneAsync(_currentDiagram, propertyName, value.HasValue);

        StateHasChanged();
    }

    protected static bool EqualsIgnoreCase(string? a, string? b)
    => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    protected bool IsActiveRow(RowDef row)
    {
        if (selectedRowId == row.RowId)
        {
            return true;
        }
        return false;

        /*
        // Param が空ならハイライトしない
        if (string.IsNullOrWhiteSpace(row.Param)) return false;
        // 例: 大文字小文字を無視して比較
        return EqualsIgnoreCase(legendSvgName, row.Param);
        */
    }

    protected async Task OnFocus(string wrapName, string paramName, string rowId)
    {
        selectedRowId = rowId;

        if (helpDispRowId != rowId)
        {
            if (!bOnCloseLegend && !string.IsNullOrEmpty(paramName))
            {
                helpDispRowId = rowId;
                legendSvgName = paramName;
                bDispLegend = true;
            }
            else
            {
                legendSvgName = string.Empty;
                bDispLegend = false;
            }
            StateHasChanged();
            // if (_scrollMod != null)
            // {
            //     await _scrollMod.InvokeVoidAsync("ScrollId", "item-list", rowId);
            // }
        }
        kbOpen = true;
        StateHasChanged();
        //await JS.InvokeVoidAsync("sel.selectByName", wrapName);
    }

    protected async Task OnBlur()
    {
        //selectedRowId = string.Empty;
        kbOpen = false;
        // bDispLegend = false;            // 凡例を消す
        // legendSvgName = string.Empty;   // 項目名のハイライトを消すため
        StateHasChanged();
        // 他の入力をタップしたときにOnFocusがすぐ走ってしまうため少しWaitを設ける
        await Task.Delay(100);
    }

    // シート最大化
    async Task ExpandSheet()
    {
        if (_sheetMod != null)
        {
            await _sheetMod.InvokeVoidAsync("snapDockSheet", "dockSheet", _expandSheetMax);
            isExpandSheet = true;
        }
    }

    // シート最小化
    async Task CollapseSheet()
    {
        if (_sheetMod != null)
        {
            await _sheetMod.InvokeVoidAsync("snapDockSheet", "dockSheet", _expandSheetMin);
        }
    }

    async Task ToggleSheet()
    {
        if (_sheetMod is null) return;

        // 現在の開度を取得 (0〜1)
        double frac = await _sheetMod.InvokeAsync<double>("getDockSheetState", "dockSheet");

        if (frac >= _expandSheetMax)
        {
            // 現在ほぼ最大 → 最小化へ
            await CollapseSheet();
            _sheetButtonLabel = "最大化";
        }
        else
        {
            // 現在ほぼ最小 → 最大化へ
            await ExpandSheet();
            _sheetButtonLabel = "最小化";
        }

        StateHasChanged();
    }

    // MeasureBoard からの図変更通知を受ける
    private void OnDiagramChangedFromBoard(string diagramKey)
    {
        _currentDiagram = diagramKey;
        StateHasChanged();
    }

    // 描画用：現在図 or 共通の行だけに絞る
    private IEnumerable<RowDef> FilteredRows()
        => WindowDetailFieldAccessor.FilterRows(rows, _currentDiagram);

}

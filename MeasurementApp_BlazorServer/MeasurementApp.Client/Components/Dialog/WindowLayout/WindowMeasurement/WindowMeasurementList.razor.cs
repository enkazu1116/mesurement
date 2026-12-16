using System.Net;
using System.Reflection;
using MeasurementApp.Components.Dialog;
using MeasurementApp.Components.Dialog._Common;
using MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement.InputHelper;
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
    => string.IsNullOrWhiteSpace(width) ? null : $"width:{width}";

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

    // ---- ラベルから計測IDを抽出（"W1", "H2", "WM" など）----
    private static string ExtractMeasureId(string label)
    {
        // 例: "内部腰高さ:NK" -> "NK", "W1" -> "W1"
        var s = label.Trim();
        var idx = s.IndexOfAny(new[] { '：', ':', ' ' });
        var head = idx > 0 ? s.Substring(0, idx) : s;

        // "内部腰高さ:NK" のように末尾がIDなら ":" の右側を採用
        if (s.Contains(':') || s.Contains('：'))
        {
            var parts = s.Split(new[] { ':', '：' }, 2);
            return parts.Length == 2 ? parts[1].Trim() : head;
        }
        return head;
    }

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

    private PropertyInfo? GetProp(string propertyName)
    {
        if (windowDetail is null) return null;
        return windowDetail.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
    }

    protected string GetString(string propertyName)
    {
        var p = GetProp(propertyName);
        var v = p?.GetValue(windowDetail);
        return v?.ToString() ?? string.Empty;
    }

    protected void SetString(string propertyName, string value)
    {
        var p = GetProp(propertyName);
        if (p is null || windowDetail is null) return;

        var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        object? converted = value;

        if (t != typeof(string))
        {
            try
            {
                converted = string.IsNullOrWhiteSpace(value) ? null : Convert.ChangeType(value, t);
            }
            catch
            {
                converted = null;
            }
        }

        p.SetValue(windowDetail, converted);
        StateHasChanged();
    }

    protected decimal? GetDecimal(string propertyName)
    {
        var p = GetProp(propertyName);
        var v = p?.GetValue(windowDetail);
        if (v is null) return null;

        try { return Convert.ToDecimal(v); }
        catch { return null; }
    }

    protected async Task SetDecimal(string propertyName, decimal? value)
    {
        var p = GetProp(propertyName);
        if (p is null || windowDetail is null) return;

        var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        object? converted = value is null ? null : Convert.ChangeType(value, t);
        p.SetValue(windowDetail, converted);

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

    // 共通項目（常に表示するID）
    private static readonly HashSet<string> CommonIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "W1","W2","W3","H1","H2","H3","WM"
    };

    // MeasureBoard からの図変更通知を受ける
    private void OnDiagramChangedFromBoard(string diagramKey)
    {
        _currentDiagram = diagramKey;
        StateHasChanged();
    }

    // 既存のヘルパを利用（例）
    //   ExtractMeasureId: ラベル等から "W1" などの計測IDを抽出
    //   MapDiagramFromParam: row.Param を "top" | "front" | "side" に変換
    private bool IsCommon(RowDef row)
    {
        var id = ExtractMeasureId(row.Label);
        return id != null && CommonIds.Contains(id);
    }

    // 描画用：現在図 or 共通の行だけに絞る
    private IEnumerable<RowDef> FilteredRows()
        => rows.Where(r => IsCommon(r) || r.Diagram == _currentDiagram);

    #region 自動計算関連処理
    // 計算に使うID
    private static readonly string[] NH_IDS = { "NH1", "NH2", "NH3" };
    private static readonly string[] GH_IDS = { "GH1", "GH2", "GH3" };
    private const string NC1_ID = "NC1";
    private const string NC2_ID = "NC2";
    private const string GC1_ID = "GC1";
    private const string GC2_ID = "GC2";
    private static readonly string[] H_IDS = { "H1", "H2", "H3" };

    bool _calcCompleteH = false;
    bool _calcCompleteNH = false;
    bool _calcCompleteGH = false;

    // 二重起動防止フラグ
    private bool _calcPromptBusy = false;

    private RowDef? FindRowById(string id)
        => rows.FirstOrDefault(r => string.Equals(ExtractMeasureId(r.Label), id, StringComparison.OrdinalIgnoreCase));

    private double? GetValueById(string id)
    {
        var row = FindRowById(id);
        return GetValue(row);
    }

    private async Task SetValueByIdAsync(string id, double? value)
    {
        var row = FindRowById(id);
        if (row == null) return;

        SetValue(row, value);
    }

    /// <summary>
    /// 内部高さから枠高さを計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeHfromNH()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var nhVals = NH_IDS.Select(GetValueById).ToArray();      // NH1..3
        var nc1 = GetValueById(NC1_ID);
        var nc2 = GetValueById(NC2_ID);

        bool hasAll =
            nhVals.All(v => v.HasValue) &&
            nc1.HasValue && nc2.HasValue;

        if (!hasAll) return;

        // 既にH1〜H3が埋まっていても上書きするかはダイアログで確認するのでOK
        _calcPromptBusy = true;

        try
        {
            var msg =
                "内部高(NH1～3) と 内部チリ(NC1,2) をもとに<br>" +
                "枠高(H1～3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "枠高(H1～3)の自動計算",
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteH = true;

                var h1 = nhVals[0]!.Value - nc1!.Value - nc2!.Value;
                var h2 = nhVals[1]!.Value - nc1!.Value - nc2!.Value;
                var h3 = nhVals[2]!.Value - nc1!.Value - nc2!.Value;

                await SetValueByIdAsync("H1", h1);
                await SetValueByIdAsync("H2", h2);
                await SetValueByIdAsync("H3", h3);

                StateHasChanged();

                // 仕上げに H1 行へスクロールしたい場合（任意）
                if (_scrollMod != null)
                {
                    var row = FindRowById(H_IDS[0]);
                    await _scrollMod.InvokeVoidAsync("ScrollId", "item-list", row.RowId);
                    //await OnFocusRequestFromBoard(new MeasureBoard.MeasureResult("front", H_IDS[0], null));
                }
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    /// <summary>
    /// 外部高さから枠高さを計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeHfromGH()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var ghVals = GH_IDS.Select(GetValueById).ToArray();
        var gc1 = GetValueById(GC1_ID);
        var gc2 = GetValueById(GC2_ID);

        bool hasAll =
            ghVals.All(v => v.HasValue) &&
            gc1.HasValue && gc2.HasValue;

        if (!hasAll) return;

        // 既にH1〜H3が埋まっていても上書きするかはダイアログで確認するのでOK
        _calcPromptBusy = true;

        try
        {
            var msg =
                "外部高(GH1～3) と 外部チリ(GC1,2) をもとに<br>" +
                "枠高(H1～H3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "H1～H3の自動計算",
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteH = true;

                var h1 = ghVals[0]!.Value - gc1!.Value - gc2!.Value;
                var h2 = ghVals[1]!.Value - gc1!.Value - gc2!.Value;
                var h3 = ghVals[2]!.Value - gc1!.Value - gc2!.Value;

                await SetValueByIdAsync("H1", h1);
                await SetValueByIdAsync("H2", h2);
                await SetValueByIdAsync("H3", h3);

                StateHasChanged();

                // 仕上げに H1 行へスクロールしたい場合（任意）
                if (_scrollMod != null)
                {
                    var row = FindRowById(H_IDS[0]);
                    await _scrollMod.InvokeVoidAsync("ScrollId", "item-list", row.RowId);
                    //await OnFocusRequestFromBoard(new MeasureBoard.MeasureResult("front", H_IDS[0], null));
                }
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    /// <summary>
    /// 内部チリ変更時、内部高さ/枠高さを計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeHfromNC()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var hVals = H_IDS.Select(GetValueById).ToArray();
        var nhVals = NH_IDS.Select(GetValueById).ToArray();
        var nc1 = GetValueById(NC1_ID);
        var nc2 = GetValueById(NC2_ID);

        // H、NHのいずれかが確定 かつ NC1,2 が確定していれば計算可能
        bool hasAll =
            (hVals.All(v => v.HasValue) ||
             nhVals.All(v => v.HasValue)
            ) &&
            nc1.HasValue && nc2.HasValue;

        if (!hasAll) return;

        _calcPromptBusy = true;

        try
        {
            string msg = "内部チリ(NC1,2)が変更されました。<br>";
            string title = "";
            if (_calcCompleteH && _calcCompleteNH)
            {   // H確定 & NH確定
                // 再計算
                msg += ("枠高(H1～3) と 内部チリ(NC1,2) をもとに<br>" +
                        "内部高(NH1～3) を再計算しますか？");
                title = "内部高(NH1～3) の再計算";
            }
            else if (_calcCompleteH && !_calcCompleteNH)
            {   // H確定 & NH未確定
                msg += ("枠高(H1～3) と 内部チリ(NC1,2) をもとに<br>" +
                        "内部高(NH1～3) を計算しますか？");
                title = "内部高(NH1～3) の計算";
            }
            else if (!_calcCompleteH && _calcCompleteNH)
            {   // H未確定 & NH確定
                msg += ("内部高(NH1～3) と 内部チリ(NC1,2) をもとに<br>" +
                        "枠高(H1～3) を計算しますか？");
                title = "枠高(H1～3) の計算";
            }
            else if (!_calcCompleteH && !_calcCompleteNH)
            {   // H未確定 & NH未確定
                // 計算不可
                return;
            }
            else
            {
                return;
            }

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                title,
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                if ((_calcCompleteH && _calcCompleteNH) ||
                    (_calcCompleteH && !_calcCompleteNH))
                {   // H確定 & NH確定 or H確定 & NH未確定
                    // NH1～3を計算
                    _calcCompleteNH = true;
                    var nh1 = hVals[0]!.Value + nc1!.Value + nc2!.Value;
                    var nh2 = hVals[1]!.Value + nc1!.Value + nc2!.Value;
                    var nh3 = hVals[2]!.Value + nc1!.Value + nc2!.Value;
                    await SetValueByIdAsync("NH1", nh1);
                    await SetValueByIdAsync("NH2", nh2);
                    await SetValueByIdAsync("NH3", nh3);

                    await _boardRef!.UpdateDoneFromForm("side", "NH1", true);
                }
                else if (!_calcCompleteH && _calcCompleteNH)
                {   // H未確定 & NH確定
                    // H1～3を計算
                    _calcCompleteH = true;
                    var h1 = nhVals[0]!.Value - nc1!.Value - nc2!.Value;
                    var h2 = nhVals[1]!.Value - nc1!.Value - nc2!.Value;
                    var h3 = nhVals[2]!.Value - nc1!.Value - nc2!.Value;
                    await SetValueByIdAsync("H1", h1);
                    await SetValueByIdAsync("H2", h2);
                    await SetValueByIdAsync("H3", h3);

                    await _boardRef!.UpdateDoneFromForm("side", "H1", true);
                }

                StateHasChanged();
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    /// <summary>
    /// 外部チリ変更時、外部高さ/枠高さを計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeHfromGC()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var hVals = H_IDS.Select(GetValueById).ToArray();
        var ghVals = GH_IDS.Select(GetValueById).ToArray();
        var gc1 = GetValueById(GC1_ID);
        var gc2 = GetValueById(GC2_ID);

        // H、NHのいずれかが確定 かつ NC1,2 が確定していれば計算可能
        bool hasAll =
            (hVals.All(v => v.HasValue) ||
             ghVals.All(v => v.HasValue)
            ) &&
            gc1.HasValue && gc2.HasValue;

        if (!hasAll) return;

        // 既にH1〜H3が埋まっていても上書きするかはダイアログで確認するのでOK
        _calcPromptBusy = true;

        try
        {
            string msg = "外部チリ(GC1,2)が変更されました。<br>";
            string title = "";
            if (_calcCompleteH && _calcCompleteGH)
            {   // H確定 & GH確定
                // 再計算
                msg += ("枠高(H1～3) と 外部チリ(GC1,2) をもとに<br>" +
                        "外部高(GH1～3) を再計算しますか？");
                title = "外部高(GH1～3) の再計算";
            }
            else if (_calcCompleteH && !_calcCompleteGH)
            {   // H確定 & GH未確定
                msg += ("枠高(H1～3) と 外部チリ(GC1,2) をもとに<br>" +
                        "外部高(GH1～3) を計算しますか？");
                title = "外部高(GH1～3) の計算";
            }
            else if (!_calcCompleteH && _calcCompleteGH)
            {   // H未確定 & GH確定
                msg += ("外部高(GH1～3) と 外部チリ(GC1,2) をもとに<br>" +
                        "枠高(H1～3) を計算しますか？");
                title = "枠高(H1～3) の計算";
            }
            else if (!_calcCompleteH && !_calcCompleteGH)
            {   // H未確定 & GH未確定
                // 計算不可
                return;
            }
            else
            {
                return;
            }

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                title,
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                if ((_calcCompleteH && _calcCompleteNH) ||
                    (_calcCompleteH && !_calcCompleteNH))
                {   // H確定 & GH確定 or H確定 & NH未確定
                    // NH1～3を計算
                    _calcCompleteNH = true;
                    var gh1 = hVals[0]!.Value + gc1!.Value + gc2!.Value;
                    var gh2 = hVals[1]!.Value + gc1!.Value + gc2!.Value;
                    var gh3 = hVals[2]!.Value + gc1!.Value + gc2!.Value;
                    await SetValueByIdAsync("GH1", gh1);
                    await SetValueByIdAsync("GH2", gh2);
                    await SetValueByIdAsync("GH3", gh3);

                    await _boardRef!.UpdateDoneFromForm("side", "GH1", true);
                }
                else if (!_calcCompleteH && _calcCompleteNH)
                {   // H未確定 & NH確定
                    // H1～3を計算
                    _calcCompleteH = true;
                    var h1 = ghVals[0]!.Value - gc1!.Value - gc2!.Value;
                    var h2 = ghVals[1]!.Value - gc1!.Value - gc2!.Value;
                    var h3 = ghVals[2]!.Value - gc1!.Value - gc2!.Value;
                    await SetValueByIdAsync("H1", h1);
                    await SetValueByIdAsync("H2", h2);
                    await SetValueByIdAsync("H3", h3);

                    await _boardRef!.UpdateDoneFromForm("side", "H1", true);
                }

                StateHasChanged();
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    /// <summary>
    /// 枠高(H1～3)から内部高(NH1～3)を計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeNHfromH()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var hVals = H_IDS.Select(GetValueById).ToArray();
        var nc1 = GetValueById(NC1_ID);
        var nc2 = GetValueById(NC2_ID);

        bool hasAll =
            hVals.All(v => v.HasValue) &&
            nc1.HasValue && nc2.HasValue;

        if (!hasAll) return;

        _calcPromptBusy = true;

        try
        {
            var msg =
                "枠高(H1～3) と 内部チリ(NC1、NC2) をもとに<br>" +
                "内部高(NH1～3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "内部高(NH1～3) の計算",
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteNH = true;

                var nh1 = hVals[0]!.Value + nc1!.Value + nc2!.Value;
                var nh2 = hVals[1]!.Value + nc1!.Value + nc2!.Value;
                var nh3 = hVals[2]!.Value + nc1!.Value + nc2!.Value;

                await SetValueByIdAsync("NH1", nh1);
                await SetValueByIdAsync("NH2", nh2);
                await SetValueByIdAsync("NH3", nh3);

                StateHasChanged();

                await _boardRef!.UpdateDoneFromForm("side", "NH1", true);
                await _boardRef!.UpdateDoneFromForm("side", "NH2", true);
                await _boardRef!.UpdateDoneFromForm("side", "NH3", true);
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    /// <summary>
    /// 枠高(H1～3)から外部高(GH1～3)を計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeGHfromH()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var hVals = H_IDS.Select(GetValueById).ToArray();
        var gc1 = GetValueById(GC1_ID);
        var gc2 = GetValueById(GC2_ID);

        bool hasAll =
            hVals.All(v => v.HasValue) &&
            gc1.HasValue && gc2.HasValue;

        if (!hasAll) return;

        // 既にH1〜H3が埋まっていても上書きするかはダイアログで確認するのでOK
        _calcPromptBusy = true;

        try
        {
            var msg =
                "枠高(H1～3) と 外部チリ(GC1,2) をもとに<br>" +
                "外部高(GH1～3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "外部高(GH1～3) の計算",
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteNH = true;

                var gh1 = hVals[0]!.Value + gc1!.Value + gc2!.Value;
                var gh2 = hVals[1]!.Value + gc1!.Value + gc2!.Value;
                var gh3 = hVals[2]!.Value + gc1!.Value + gc2!.Value;

                await SetValueByIdAsync("GH1", gh1);
                await SetValueByIdAsync("GH2", gh2);
                await SetValueByIdAsync("GH3", gh3);

                StateHasChanged();

                await _boardRef!.UpdateDoneFromForm("side", "GH1", true);
                await _boardRef!.UpdateDoneFromForm("side", "GH2", true);
                await _boardRef!.UpdateDoneFromForm("side", "GH3", true);
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }


    /// <summary>
    /// 内部高(NH1～3)から内部チリ(NC1,2)を計算
    /// </summary>
    /// <returns></returns>
    private async Task TryPromptComputeNCfromNH()
    {
        if (_calcPromptBusy) return;

        // 入力が揃っているかチェック
        var hVals = H_IDS.Select(GetValueById).ToArray();
        var nhVals = NH_IDS.Select(GetValueById).ToArray();
        var nc1 = GetValueById(NC1_ID);
        var nc2 = GetValueById(NC2_ID);

        // 枠高(H1～3) と 内部高(NH1～3) と NC1、NC2のいずれかがあれば片方のチリが計算可能
        bool hasAll =
            hVals.All(v => v.HasValue) &&
            nhVals.All(v => v.HasValue) &&
            (nc1.HasValue || nc2.HasValue);

        if (!hasAll) return;

        _calcPromptBusy = true;

        try
        {
            string msg = "";
            string title = "";
            if ((nc1.HasValue && nc1 >= 0) &&
                (!nc2.HasValue || nc2 == 0))
            {   // NC1確定 & NC2未確定
                msg += ("内部高(NH1～3) - 枠高(H1～3) - 内部チリ上(NC1)<br>" +
                        "で 内部チリ下(NC2) を計算しますか？");
                title = "内部チリ下(NC2) の計算";
            }
            else if ((!nc1.HasValue && nc1 == 0) &&
                     (nc2.HasValue || nc2 >= 0))
            {   // NC1未確定 & NC2確定
                msg += ("内部高(NH1～3) - 枠高(H1～3) - 内部チリ上(NC2)<br>" +
                        "で 内部チリ下(NC1) を計算しますか？");
                title = "内部チリ上(NC1) の計算";
            }
            else
            {
                return;
            }

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                title,
                new ConfirmOptions() { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                if ((nc1.HasValue && nc1 >= 0) &&
                    (!nc2.HasValue || nc2 == 0))
                {   // NC1確定 & NC2未確定
                    // NC2を計算
                    var nc2_1 = nhVals[0]!.Value - hVals[0]!.Value - nc1!.Value;
                    var nc2_2 = nhVals[1]!.Value - hVals[1]!.Value - nc1!.Value;
                    var nc2_3 = nhVals[2]!.Value - hVals[2]!.Value - nc1!.Value;

                    // 内部高(NH1～3) - 枠高(H1～3) - 内部チリ上(NC1) で求められる値は
                    // 3つとも同じ値であるべき
                    if (nc2_1 != nc2_2 || nc2_1 != nc2_3)
                    {
                        msg = ($@"NH1[{nhVals[0]}] - H1[{hVals[0]}] - NC1[{nc1!.Value}] = <span style=""color:red"">{nc2_1}</span><br>" +
                               @$"NH2[{nhVals[1]}] - H2[{hVals[1]}] - NC1[{nc1!.Value}] = <span style=""color:red"">{nc2_2}</span><br>" +
                               @$"NH3[{nhVals[2]}] - H2[{hVals[2]}] - NC1[{nc1!.Value}] = <span style=""color:red"">{nc2_3}</span><br>" +
                               "3ヶ所の高さから求めた値が異なるため<br>" +
                               "高さの値を修正するか、<br>内部チリ下(NC2) に<br>実測値を入力してください。"
                        );
                        title = "計算結果エラー";

                        await DialogService.OpenAsync<AlertDialog>(
                            title,
                            new Dictionary<string, object>
                            {
                                ["Message"] = (RenderFragment)(b => b.AddMarkupContent(0, msg))
                            },
                            new DialogOptions { Icon = "", Width = "400px", Height = "auto", CloseDialogOnOverlayClick = false });

                        await _boardRef!.UpdateAlertFromForm("side", NC2_ID, true);
                        return;
                    }

                    await SetValueByIdAsync("NC2", nc2);
                    await _boardRef!.UpdateDoneFromForm("side", "NC2", true);
                }
                else if ((!nc1.HasValue && nc1 == 0) &&
                         (nc2.HasValue || nc2 >= 0))
                {   // NC1未確定 & NC2確定
                    // NC1を計算
                    nc1 = nhVals[0]!.Value - hVals[0]!.Value - nc2!.Value;
                    await SetValueByIdAsync("NC1", nc1);
                    await _boardRef!.UpdateDoneFromForm("side", "NC1", true);
                }

                StateHasChanged();
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    // 入力値の検証
    private async void ValidateInputValues()
    {
        // 枠高(H1～3) 、内部高(NH1～3)、内部チリ(NC1,2) の関係性が正しいかチェック
        var hVals = H_IDS.Select(GetValueById).ToArray();
        var nhVals = NH_IDS.Select(GetValueById).ToArray();
        var nc1 = GetValueById(NC1_ID);
        var nc2 = GetValueById(NC2_ID);

        bool hasAll =
            hVals.All(v => v.HasValue) &&
            nhVals.All(v => v.HasValue) &&
            nc1.HasValue &&
            nc2.HasValue;

        if (!hasAll) return;

        // H1 + NC1 + NC2 = NH1
        // H2 + NC1 + NC2 = NH2
        // H3 + NC1 + NC2 = NH3
        var calcNH1 = hVals[0]!.Value + nc1 + nc2;
        var calcNH2 = hVals[1]!.Value + nc1 + nc2;
        var calcNH3 = hVals[2]!.Value + nc1 + nc2;

        var mismatchNH1 = (calcNH1 != nhVals[0]!.Value);
        var mismatchNH2 = (calcNH1 != nhVals[1]!.Value);
        var mismatchNH3 = (calcNH1 != nhVals[2]!.Value);

        if (mismatchNH1 || mismatchNH2 || mismatchNH3)
        {   // 不一致あり
            await _boardRef!.UpdateAlertFromForm("side", NH_IDS[0], true);
        }
    }
    #endregion
}

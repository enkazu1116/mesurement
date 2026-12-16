using System.Net;
using System.Reflection;
using MeasurementApp.Components.Dialog;
using MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement.InputHelper;
using MeasurementApp.Models;
using MeasurementApp.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Radzen;

namespace MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement;

public partial class MeasureBoard
{

    // 図キーは "top" / "front" / "side"/
    [Parameter] public string TopSvgPath { get; set; } = "./assets/top.svg";
    [Parameter] public string FrontSvgPath { get; set; } = "./assets/front.svg";
    [Parameter] public string SideSvgPath { get; set; } = "./assets/side.svg";

    // 計測点のマスタ（SVG内の data-measure-id と一致させる）
    [Parameter] public List<MeasureItem> Items { get; set; } = new();

    // 項目行定義情報
    [Parameter] public List<RowDef> RowDefs { get; set; } = new();

    // 現在の図キーを親に通知（"top" | "front" | "side"）
    [Parameter] public EventCallback<string> OnDiagramChanged { get; set; }

    // 親へ通知（OK確定時）
    [Parameter] public EventCallback<MeasureResult> OnMeasured { get; set; }

    // 親に「この項目へフォーカス（スクロール）してね」を通知
    [Parameter] public EventCallback<MeasureResult> OnFocusRequest { get; set; }

    // ダイアログを閉じてからスクロールするための待ち時間（キーボード閉じアニメ対策）
    [Parameter] public int AfterDialogScrollDelayMs { get; set; } = 100;

    public record MeasureResult(string Diagram, string MeasureId, double? Value);

    private ElementReference _hostTop, _hostFront, _hostSide;
    private bool _topInited, _frontInited, _sideInited;
    private string? _pendingInit; // 次の OnAfterRender で初期化するタブキー

    private IJSObjectReference? _mod;
    private DotNetObjectReference<MeasureBoard>? _selfRef;

    private bool _svgReady = false;
    private List<(string diagram, string measureId, bool done)> _pendingMarks = new();

    public bool _scrollStop = false;

    // 親から呼び出せる公開メソッド
    public async Task SetDoneAsync(string diagram, string measureId, bool done)
    {
        if (!_svgReady)
        {
            _pendingMarks.Add((diagram, measureId, done));
            return;
        }
        await MarkDoneAsync(diagram, measureId, done);

        _svgReady = true;

        // ★ 溜めていた指示をここで反映
        if (_pendingMarks.Count > 0)
        {
            foreach (var m in _pendingMarks.ToList())
                await MarkDoneAsync(m.diagram, m.measureId, m.done);
            _pendingMarks.Clear();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _selfRef = DotNetObjectReference.Create(this);
            _mod = await JS.InvokeAsync<IJSObjectReference>("import", "./js/measure-board.js");

            await InitTabAsync("front"); // 先に初期化

            // 初期図を親へ一度通知しておく
            if (OnDiagramChanged.HasDelegate) await OnDiagramChanged.InvokeAsync("front");
        }

        // タブ切替後の遅延初期化
        if (_pendingInit is not null)
        {
            await InitTabAsync(_pendingInit);
            _pendingInit = null;
        }
    }

    private async Task InitTabAsync(string key)
    {
        if (_mod is null) return;

        switch (key)
        {
            case "front":
                await _mod.InvokeVoidAsync("ensureSvg", _hostFront, FrontSvgPath, _selfRef, "front");
                await ApplyDoneMarksAsync("front");
                break;

            case "top":
                await _mod.InvokeVoidAsync("ensureSvg", _hostTop, TopSvgPath, _selfRef, "top");
                await ApplyDoneMarksAsync("top");
                break;

            case "side":
                await _mod.InvokeVoidAsync("ensureSvg", _hostSide, SideSvgPath, _selfRef, "side");
                await ApplyDoneMarksAsync("side");
                break;
        }
    }

    private async Task ApplyDoneMarksAsync(string diagram)
    {
        foreach (var it in Items.Where(i => i.Diagram == diagram && (i.Value.HasValue && i.Value > 0)))
        {
            await MarkDoneAsync(it.Diagram, it.MeasureId, true);
        }

        if (diagram == "top")
        {   // W1～3 が入力済みの場合、グレーアウトする
            var w1to3Entered = Items.Where(
                    i => i.Diagram == "front" &&
                    (i.MeasureId == "W1" || i.MeasureId == "W2" || i.MeasureId == "W3") &&
                    i.Value > 0
                ).Any();

            if (w1to3Entered)
            {
                await MarkDoneAsync("top", "W1", true);
            }

            // WM が入力済みの場合、グレーアウトする
            var wmEntered = Items.Where(
                    i => i.Diagram == "side" &&
                    i.MeasureId == "WM" && i.Value > 0
                ).Any();

            if (wmEntered)
            {
                await MarkDoneAsync("top", "WM", true);
            }
        }
        else if (diagram == "side")
        {
            // H1～3 が入力済みの場合、グレーアウトする
            var h1to3Entered = Items.Where(
                    i => i.Diagram == "front" &&
                    (i.MeasureId == "H1" || i.MeasureId == "H2" || i.MeasureId == "H3") &&
                    i.Value > 0
                ).Any();

            if (h1to3Entered)
            {
                await MarkDoneAsync("side", "H1", true);
            }

            // NH1～3 が入力済みの場合、グレーアウトする
            var nh1to3Entered = Items.Where(
                    i => i.Diagram == "side" &&
                    (i.MeasureId == "NH1" || i.MeasureId == "NH2" || i.MeasureId == "NH3") &&
                    i.Value > 0
                ).Any();

            if (nh1to3Entered)
            {
                await MarkDoneAsync("side", "NH1", true);
            }

            // GH1～3 が入力済みの場合、グレーアウトする
            var gh1to3Entered = Items.Where(
                    i => i.Diagram == "side" &&
                    (i.MeasureId == "GH1" || i.MeasureId == "GH2" || i.MeasureId == "GH3") &&
                    i.Value > 0
                ).Any();

            if (nh1to3Entered)
            {
                await MarkDoneAsync("side", "GH1", true);
            }

        }
    }

    [JSInvokable]
    public async Task OnSvgItemClicked(string diagramKey, string measureId)
    {
        _scrollStop = false;

        try
        {
            string? diagramKeyBak = null;

#if SHOW_INPUT_DIALOG
            // 上面図の GW 系だけ「3つまとめて入力」ダイアログに切り替え
            if (diagramKey == "top" && measureId.StartsWith("GW"))
            {
                await ShowTopGwDialogAsync();
                return;
            }
            // 上面図の NW 系だけ「3つまとめて入力」ダイアログに切り替え
            else if (diagramKey == "top" && measureId.StartsWith("NW"))
            {
                await ShowTopNwDialogAsync();
                return;
            }
            // 上面図の W 系だけ「3つまとめて入力」ダイアログに切り替え
            else if (diagramKey == "top" && measureId.StartsWith("W1"))
            {
                await ShowTopWDialogAsync();
                diagramKey = "front";   // スクロールするため diagramKey を front にしておく
                return;
            }
            // 縦断面の NH 系だけ「3つまとめて入力」ダイアログに切り替え
            else if (diagramKey == "side" && measureId.StartsWith("NH"))
            {
                await ShowTopNhDialogAsync();
                return;
            }
            // 縦断面の GH 系だけ「3つまとめて入力」ダイアログに切り替え
            else if (diagramKey == "side" && measureId.StartsWith("GH"))
            {
                await ShowTopGhDialogAsync();
                diagramKey = "front";   // スクロールするため diagramKey を front にしておく
                diagramKeyBak = diagramKey;
                return;
            }
            // 縦断面の H 系だけ「3つまとめて入力」ダイアログに切り替え
            else if (diagramKey == "side" && measureId.StartsWith("H1"))
            {
                await ShowSideHDialogAsync();
                diagramKeyBak = diagramKey;
                diagramKey = "front";   // スクロールするため diagramKey を front にしておく
                return;
            }
            else if (diagramKey == "top" && measureId.StartsWith("WM"))
            {
                diagramKey = "side";
            }

            bool IsLaserMeas = false;

            var rowDef = RowDefs.Where(x => x.Id == measureId).FirstOrDefault();
            if (rowDef != null)
            {
                IsLaserMeas = rowDef.HasMeasure;
            }

            // 対象アイテムを取得
            var item = Items.FirstOrDefault(x => x.Diagram == diagramKey && x.MeasureId == measureId);
            if (item is null) return;

            var parameters = new Dictionary<string, object> {
                { "ItemLabel", item.Label },
                { "InitialValue", item.Value },
                {"IsLaserMeas", IsLaserMeas },
            };

            // ダイアログ表示（ここではスクロールしない）
            var result = await DialogService.OpenAsync<MeasureInputDialog>(
                $"{item.Label} の入力",
                parameters,
                new DialogOptions { Width = "400px", Height = "250px", CloseDialogOnEsc = true, Draggable = true });

            double? decided = null;
            if (result is double v)
            {   // OKの場合は値を反映
                item.ChangedValue = (item.Value != v);
                item.Value = v;
                decided = v;
                await MarkDoneAsync(diagramKey, measureId, true);
                if (string.IsNullOrEmpty(diagramKeyBak))
                {
                    await MarkDoneAsync(diagramKeyBak, measureId, true);
                }

                if (OnMeasured.HasDelegate)
                    await OnMeasured.InvokeAsync(new MeasureResult(diagramKey, measureId, v));
            }
#endif

        }
        finally
        {
            StateHasChanged();

            // ダイアログを閉じてから少し待ち、対応行へスクロール要求を出す
            if (AfterDialogScrollDelayMs > 0)
            {
                await Task.Delay(AfterDialogScrollDelayMs);
            }

            if (OnFocusRequest.HasDelegate)
            {
                await OnFocusRequest.InvokeAsync(new MeasureResult(diagramKey, measureId, null));
            }
        }
    }

    private async Task ShowTopGwDialogAsync()
    {
        // Items から top / GW1～3 を探す
        var gw1 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GW1");
        var gw2 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GW2");
        var gw3 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GW3");

        // 念のため存在確認（無ければ何もしない）
        if (gw1 is null && gw2 is null && gw3 is null)
            return;

        var parameters = new Dictionary<string, object>
        {
            { "InitialGW1", gw1?.Value },
            { "InitialGW2", gw2?.Value },
            { "InitialGW3", gw3?.Value }
        };

        var result = await DialogService.OpenAsync<MeasureInputGwDialog>(
            PdfProxyController.MeasureInputGwDialog_Title,
            parameters,
            new DialogOptions { Width = PdfProxyController.MeasureInputGwDialog_W, Height = PdfProxyController.MeasureInputGwDialog_H, CloseDialogOnEsc = true });

        // キャンセル or 閉じるだけ → 何もしない
        if (result is not double?[] values || values.Length < 3)
            return;

        // 返ってきた値で Items を更新
        if (gw1 is not null)
        {
            gw1.Value = values[0];
            await MarkDoneAsync("top", "GW1", gw1.Value.HasValue);
            if (gw1.Value is double v1 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("top", "GW1", v1));
        }
        if (gw2 is not null)
        {
            gw2.Value = values[1];
            await MarkDoneAsync("top", "GW1", gw2.Value.HasValue);
            if (gw2.Value is double v2 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("top", "GW2", v2));
        }
        if (gw3 is not null)
        {
            gw3.Value = values[2];
            await MarkDoneAsync("top", "GW1", gw3.Value.HasValue);
            if (gw3.Value is double v3 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("top", "GW3", v3));
        }

        StateHasChanged();
    }

    private async Task ShowTopGhDialogAsync()
    {
        // Items から top / GW1～3 を探す
        var gh1 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GH1");
        var gh2 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GH2");
        var gh3 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GH3");

        // 念のため存在確認（無ければ何もしない）
        if (gh1 is null && gh2 is null && gh3 is null)
            return;

        var parameters = new Dictionary<string, object>
        {
            { "InitialGH1", gh1?.Value },
            { "InitialGH2", gh2?.Value },
            { "InitialGH3", gh3?.Value }
        };

        var result = await DialogService.OpenAsync<MeasureInputGhDialog>(
            PdfProxyController.MeasureInputGhDialog_Title,
            parameters,
            new DialogOptions { Width = PdfProxyController.MeasureInputGhDialog_W, Height = PdfProxyController.MeasureInputGhDialog_H, CloseDialogOnEsc = true });

        // キャンセル or 閉じるだけ → 何もしない
        if (result is not double?[] values || values.Length < 3)
            return;

        // 返ってきた値で Items を更新
        if (gh1 is not null)
        {
            gh1.Value = values[0];
            await MarkDoneAsync("side", "GH1", gh1.Value.HasValue);
            if (gh1.Value is double v1 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("side", "GH1", v1));
        }
        if (gh2 is not null)
        {
            gh2.Value = values[1];
            await MarkDoneAsync("side", "GH1", gh2.Value.HasValue);
            if (gh2.Value is double v2 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("side", "GH2", v2));
        }
        if (gh3 is not null)
        {
            gh3.Value = values[2];
            await MarkDoneAsync("side", "GH1", gh3.Value.HasValue);
            if (gh3.Value is double v3 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("side", "GH3", v3));
        }

        if ((gh1 is not null && gh2 is not null && gh3 is not null) &&
            (gh1.Value > 0 && gh2.Value > 0 && gh3.Value > 0))
        {   // GH1～3 の入力が確定した場合は、自動計算後にスクロールするため、スクロール停止状態にする
            _scrollStop = true;
        }


        StateHasChanged();
    }

    private async Task ShowTopNwDialogAsync()
    {
        // Items から top / NW1～3 を探す
        var nw1 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NW1");
        var nw2 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NW2");
        var nw3 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NW3");

        // 念のため存在確認（無ければ何もしない）
        if (nw1 is null && nw2 is null && nw3 is null)
            return;

        var parameters = new Dictionary<string, object>
        {
            { "InitialNW1", nw1?.Value },
            { "InitialNW2", nw2?.Value },
            { "InitialNW3", nw3?.Value }
        };

        var result = await DialogService.OpenAsync<MeasureInputNwDialog>(
            PdfProxyController.MeasureInputNwDialog_Title,
            parameters,
            new DialogOptions { Width = PdfProxyController.MeasureInputNwDialog_W, Height = PdfProxyController.MeasureInputNwDialog_H, CloseDialogOnEsc = true });

        // キャンセル or 閉じるだけ → 何もしない
        if (result is not double?[] values || values.Length < 3)
            return;

        // 返ってきた値で Items を更新
        if (nw1 is not null)
        {
            nw1.Value = values[0];
            await MarkDoneAsync("top", "NW1", nw1.Value.HasValue);
            if (nw1.Value is double v1 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("top", "NW1", v1));
        }
        if (nw2 is not null)
        {
            nw2.Value = values[1];
            await MarkDoneAsync("top", "NW2", nw2.Value.HasValue);
            if (nw2.Value is double v2 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("top", "NW2", v2));
        }
        if (nw3 is not null)
        {
            nw3.Value = values[2];
            await MarkDoneAsync("top", "NW3", nw3.Value.HasValue);
            if (nw3.Value is double v3 && OnMeasured.HasDelegate)
                await OnMeasured.InvokeAsync(new MeasureResult("top", "NW3", v3));
        }

        StateHasChanged();
    }

    private async Task ShowTopNhDialogAsync()
    {
        // Items から side / NH1～3 を探す
        var nh1 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NH1");
        var nh2 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NH2");
        var nh3 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NH3");

        // 念のため存在確認（無ければ何もしない）
        if (nh1 is null && nh2 is null && nh3 is null)
            return;

        var parameters = new Dictionary<string, object>
        {
            { "InitialNH1", nh1?.Value },
            { "InitialNH2", nh2?.Value },
            { "InitialNH3", nh3?.Value }
        };

        try
        {
            var result = await DialogService.OpenAsync<MeasureInputNhDialog>(
                PdfProxyController.MeasureInputNhDialog_Title,
                parameters,
                new DialogOptions { Width = PdfProxyController.MeasureInputNhDialog_W, Height = PdfProxyController.MeasureInputNhDialog_H, CloseDialogOnEsc = true });

            // キャンセル or 閉じるだけ → 何もしない
            if (result is not double?[] values || values.Length < 3)
                return;

            // 返ってきた値で Items を更新
            if (nh1 is not null)
            {
                nh1.Value = values[0];
                await MarkDoneAsync("side", "NH1", nh1.Value.HasValue);
                if (nh1.Value is double v1 && OnMeasured.HasDelegate)
                    await OnMeasured.InvokeAsync(new MeasureResult("side", "NH1", v1));
            }
            if (nh2 is not null)
            {
                nh2.Value = values[1];
                await MarkDoneAsync("side", "NH1", nh2.Value.HasValue);
                if (nh2.Value is double v2 && OnMeasured.HasDelegate)
                    await OnMeasured.InvokeAsync(new MeasureResult("side", "NH2", v2));
            }
            if (nh3 is not null)
            {
                nh3.Value = values[2];
                await MarkDoneAsync("side", "NH1", nh3.Value.HasValue);
                if (nh3.Value is double v3 && OnMeasured.HasDelegate)
                    await OnMeasured.InvokeAsync(new MeasureResult("side", "NH3", v3));
            }

            if ((nh1 is not null && nh2 is not null && nh3 is not null) &&
                (nh1.Value > 0 && nh2.Value > 0 && nh3.Value > 0))
            {   // NH1～3 の入力が確定した場合は、自動計算後にスクロールするため、スクロール停止状態にする
                _scrollStop = true;
            }

            StateHasChanged();
        }
        catch
        {

        }
    }

    private async Task SetValue(string diagram, string id, double? value)
    {
        var item = Items.FirstOrDefault(i => i.Diagram == diagram && i.MeasureId == id);
        if (item == null)
        {
            return;
        }

        if (value == null)
        {
            item.Value = null;
            await MarkDoneAsync(diagram, id, false);
            return;
        }

        item.ChangedValue = (item.Value != value);
        item.Value = value;
        if (item.Value is double v1 && OnMeasured.HasDelegate)
        {
            await OnMeasured.InvokeAsync(new MeasureResult(diagram, id, value));
        }

        await MarkDoneAsync(diagram, id, true);
    }

    private async Task ShowTopWDialogAsync()
    {
        // Items から top / GW1～3 を探す
        var w1 = Items.FirstOrDefault(i => i.Diagram == "front" && i.MeasureId == "W1");
        var w2 = Items.FirstOrDefault(i => i.Diagram == "front" && i.MeasureId == "W2");
        var w3 = Items.FirstOrDefault(i => i.Diagram == "front" && i.MeasureId == "W3");

        // Items から top / GW1～3, GC3, GC4 を探す
        var gw1 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GW1");
        var gw2 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GW2");
        var gw3 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GW3");
        var gc3 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GC3");
        var gc4 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "GC4");

        // Items から top / NW1～3, NC3, NC4 を探す
        var nw1 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NW1");
        var nw2 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NW2");
        var nw3 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NW3");
        var nc3 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NC3");
        var nc4 = Items.FirstOrDefault(i => i.Diagram == "top" && i.MeasureId == "NC4");

        // 念のため存在確認（無ければ何もしない）
        if (w1 is null && w2 is null && w3 is null)
            return;

        var parameters = new Dictionary<string, object>
        {
            { "InitialW1", w1?.Value },
            { "InitialW2", w2?.Value },
            { "InitialW3", w3?.Value },
            { "GW1", gw1?.Value },
            { "GW2", gw2?.Value },
            { "GW3", gw3?.Value },
            { "GC3", gc3?.Value },
            { "GC4", gc4?.Value },
            { "NW1", nw1?.Value },
            { "NW2", nw2?.Value },
            { "NW3", nw3?.Value },
            { "NC3", nc3?.Value },
            { "NC4", nc4?.Value },
        };

        var result = await DialogService.OpenAsync<MeasureInputWDialog>(
            PdfProxyController.MeasureInputWDialog_Title,
            parameters,
            new DialogOptions { Width = PdfProxyController.MeasureInputWDialog_W, Height = PdfProxyController.MeasureInputWDialog_H, CloseDialogOnEsc = true });

        // キャンセル or 閉じるだけ → 何もしない
        if (result is not double?[] values || values.Length < 3)
            return;

        // 返ってきた値で Items を更新
        string diagram = "front";
        await SetValue(diagram, "W1", values[0]);
        await SetValue(diagram, "W2", values[1]);
        await SetValue(diagram, "W3", values[2]);
        await MarkDoneAsync("top", "W1", (w1.Value.HasValue && w2.Value.HasValue && w3.Value.HasValue));

        StateHasChanged();
    }

    private async Task ShowSideHDialogAsync()
    {
        // Items から front / H1～3 を探す
        var h1 = Items.FirstOrDefault(i => i.Diagram == "front" && i.MeasureId == "H1");
        var h2 = Items.FirstOrDefault(i => i.Diagram == "front" && i.MeasureId == "H2");
        var h3 = Items.FirstOrDefault(i => i.Diagram == "front" && i.MeasureId == "H3");

        // Items から side / GH1～3, GC1, GC2 を探す
        var gh1 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GH1");
        var gh2 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GH2");
        var gh3 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GH3");
        var gc1 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GC1");
        var gc2 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "GC2");

        // Items から top / NW1～3, NC1, NC2 を探す
        var nh1 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NH1");
        var nh2 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NH2");
        var nh3 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NH3");
        var nc1 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NC1");
        var nc2 = Items.FirstOrDefault(i => i.Diagram == "side" && i.MeasureId == "NC2");

        // 念のため存在確認（無ければ何もしない）
        if (h1 is null && h2 is null && h3 is null)
            return;

        var parameters = new Dictionary<string, object>
        {
            { "InitialH1", h1?.Value },
            { "InitialH2", h2?.Value },
            { "InitialH3", h3?.Value },
            { "GH1", gh1?.Value },
            { "GH2", gh2?.Value },
            { "GH3", gh3?.Value },
            { "GC1", gc1?.Value },
            { "GC2", gc2?.Value },
            { "NH1", nh1?.Value },
            { "NH2", nh2?.Value },
            { "NH3", nh3?.Value },
            { "NC1", nc1?.Value },
            { "NC2", nc2?.Value },
        };

        var result = await DialogService.OpenAsync<MeasureInputHDialog>(
            PdfProxyController.MeasureInputWDialog_Title,
            parameters,
            new DialogOptions { Width = PdfProxyController.MeasureInputWDialog_W, Height = PdfProxyController.MeasureInputWDialog_H, CloseDialogOnEsc = true });

        // キャンセル or 閉じるだけ → 何もしない
        if (result is not double?[] values || values.Length < 3)
            return;

        // 返ってきた値で Items を更新
        h1.ChangedValue = (h1.Value != values[0]);
        h1.Value = values[0];
        if (h1.Value is double v1 && OnMeasured.HasDelegate)
        {
            await OnMeasured.InvokeAsync(new MeasureResult("front", "H1", v1));
        }
        await MarkDoneAsync("front", "H1", h1.Value.HasValue);

        h2.ChangedValue = (h2.Value != values[1]);
        h2.Value = values[1];
        if (h2.Value is double v2 && OnMeasured.HasDelegate)
        {
            await OnMeasured.InvokeAsync(new MeasureResult("front", "H2", v2));
        }
        await MarkDoneAsync("front", "H2", h2.Value.HasValue);

        h3.ChangedValue = (h3.Value != values[2]);
        h3.Value = values[2];
        if (h3.Value is double v3 && OnMeasured.HasDelegate)
        {
            await OnMeasured.InvokeAsync(new MeasureResult("front", "H3", v3));
        }
        await MarkDoneAsync("front", "H3", h3.Value.HasValue);

        await MarkDoneAsync("side", "H1", (h1.Value.HasValue && h2.Value.HasValue && h3.Value.HasValue));

        StateHasChanged();
    }

    // 入力済み設定：公開関数
    public async Task UpdateDoneFromForm(string diagram, string measureId, bool done)
    {
        // var item = Items.FirstOrDefault(x => x.Diagram == diagram && x.MeasureId == measureId);
        // if (item != null)
        // {
        //     item.Value = value;
        // }

        await MarkDoneAsync(diagram, measureId, done);
        StateHasChanged();
    }

    // 入力済み設定：内部関数
    private async Task MarkDoneAsync(string diagramKey, string measureId, bool done)
    {
        if (_mod != null)
        {
            var host = diagramKey switch
            {
                "top" => _hostTop,
                "front" => _hostFront,
                "side" => _hostSide,
                _ => _hostTop
            };

            try
            {
                await _mod.InvokeVoidAsync("markDone", host, measureId, done);
            }
            catch
            {

            }
        }
    }

    // 警告設定：公開関数
    public async Task UpdateAlertFromForm(string diagram, string measureId, bool alert)
    {
        await SetAlert(diagram, measureId, alert);
        StateHasChanged();
    }

    // 警告設定：内部関数
    private async Task SetAlert(string diagramKey, string measureId, bool alert)
    {
        if (_mod != null)
        {
            var host = diagramKey switch
            {
                "top" => _hostTop,
                "front" => _hostFront,
                "side" => _hostSide,
                _ => _hostTop
            };

            try
            {
                await _mod.InvokeVoidAsync("setAlert", host, measureId, alert);
            }
            catch
            {

            }
        }
    }

    void OnTabChanged(int index)
    {
        _pendingInit = index switch { 0 => "front", 1 => "top", 2 => "side", _ => "front" };
        if (OnDiagramChanged.HasDelegate)
        {
            OnDiagramChanged.InvokeAsync(_pendingInit);
        }
        StateHasChanged(); // 次の OnAfterRender を発火
    }

    public class MeasureItem
    {
        public string Diagram { get; set; } = "front";  // "front" / "top" / "side"
        public string MeasureId { get; set; } = "";     // SVG上 data-measure-id と一致
        public string Label { get; set; } = "";         // 画面表示名
        public double? Value { get; set; }              // 入力値
        public bool ChangedValue { get; set; } = false; // 値変更フラグ(値が変更されたときTrue)
    }

    public async ValueTask DisposeAsync()
    {
        _selfRef?.Dispose();
        if (_mod is not null)
        {
            try
            {
                await _mod.DisposeAsync();
            }
            catch
            {

            }
        }
    }
}

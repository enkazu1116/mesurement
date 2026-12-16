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

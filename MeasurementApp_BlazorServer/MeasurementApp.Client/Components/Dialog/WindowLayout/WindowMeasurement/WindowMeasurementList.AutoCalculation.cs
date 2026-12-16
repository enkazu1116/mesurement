using MeasurementApp.Components.Dialog._Common;
using MeasurementApp.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Radzen;

namespace MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement;

public partial class WindowMeasurementList
{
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

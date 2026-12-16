using MeasurementApp.Components.Dialog._Common;
using MeasurementApp.Models;
using MeasurementSystem.Domain.Measurement;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Radzen;

namespace MeasurementApp.Components.Dialog.WindowLayout.WindowMeasurement;

/// <summary>
/// 自動計算の UI アダプタ。
/// 計算式・整合性判定はすべて独立した計測ドメイン (<see cref="HeightMeasurementCalculator"/>) へ委譲する。
/// </summary>
public partial class WindowMeasurementList
{
    #region 自動計算関連処理
    private static readonly string[] NH_IDS = ["NH1", "NH2", "NH3"];
    private static readonly string[] GH_IDS = ["GH1", "GH2", "GH3"];
    private const string NC1_ID = "NC1";
    private const string NC2_ID = "NC2";
    private const string GC1_ID = "GC1";
    private const string GC2_ID = "GC2";
    private static readonly string[] H_IDS = ["H1", "H2", "H3"];

    private bool _calcCompleteH;
    private bool _calcCompleteNH;
    private bool _calcCompleteGH;
    private bool _calcPromptBusy;

    private RowDef? FindRowById(string id)
        => rows.FirstOrDefault(r => string.Equals(ExtractMeasureId(r.Label), id, StringComparison.OrdinalIgnoreCase));

    private double? GetValueById(string id)
    {
        var row = FindRowById(id);
        return row is null ? null : GetValue(row);
    }

    private Task SetValueByIdAsync(string id, double? value)
    {
        var row = FindRowById(id);
        if (row is not null)
        {
            SetValue(row, value);
        }

        return Task.CompletedTask;
    }

    private bool TryGetTriplet(string[] ids, out DimensionTriplet? triplet)
    {
        var values = ids.Select(GetValueById).ToArray();
        if (values.Length == 3 &&
            values[0].HasValue && values[1].HasValue && values[2].HasValue &&
            Millimeters.TryCreate(values[0]!.Value, out var m1, out _) &&
            Millimeters.TryCreate(values[1]!.Value, out var m2, out _) &&
            Millimeters.TryCreate(values[2]!.Value, out var m3, out _))
        {
            triplet = DimensionTriplet.Create(m1!, m2!, m3!);
            return true;
        }

        triplet = null;
        return false;
    }

    private bool TryGetClearance(string topId, string bottomId, out FrameClearance? clearance)
    {
        var top = GetValueById(topId);
        var bottom = GetValueById(bottomId);
        if (top.HasValue && bottom.HasValue &&
            Millimeters.TryCreate(top.Value, out _, out _) &&
            Millimeters.TryCreate(bottom.Value, out _, out _))
        {
            clearance = FrameClearance.Create(top.Value, bottom.Value);
            return true;
        }

        clearance = null;
        return false;
    }

    private async Task ApplyTripletAsync(string[] ids, DimensionTriplet triplet)
    {
        var values = triplet.ToValues();
        for (var i = 0; i < ids.Length && i < values.Count; i++)
        {
            await SetValueByIdAsync(ids[i], values[i]);
        }
    }

    /// <summary>
    /// 内部高さから枠高さを計算
    /// </summary>
    private async Task TryPromptComputeHfromNH()
    {
        if (_calcPromptBusy)
        {
            return;
        }

        if (!TryGetTriplet(NH_IDS, out var nh) || !TryGetClearance(NC1_ID, NC2_ID, out var nc))
        {
            return;
        }

        _calcPromptBusy = true;
        try
        {
            const string msg =
                "内部高(NH1～3) と 内部チリ(NC1,2) をもとに<br>" +
                "枠高(H1～3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "枠高(H1～3)の自動計算",
                new ConfirmOptions { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteH = true;
                var computed = HeightMeasurementCalculator.ComputeFrameHeightFromInterior(nh!, nc!);
                await ApplyTripletAsync(H_IDS, computed);
                StateHasChanged();

                if (_scrollMod is not null)
                {
                    var row = FindRowById(H_IDS[0]);
                    if (row is not null)
                    {
                        await _scrollMod.InvokeVoidAsync("ScrollId", "item-list", row.RowId);
                    }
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
    private async Task TryPromptComputeHfromNC()
    {
        if (_calcPromptBusy || !TryGetClearance(NC1_ID, NC2_ID, out var nc))
        {
            return;
        }

        var hasH = TryGetTriplet(H_IDS, out var h);
        var hasNh = TryGetTriplet(NH_IDS, out var nh);
        if (!hasH && !hasNh)
        {
            return;
        }

        _calcPromptBusy = true;
        try
        {
            string msg = "内部チリ(NC1,2)が変更されました。<br>";
            string title;
            bool computeNh;

            if (_calcCompleteH && hasH)
            {
                computeNh = true;
                msg += _calcCompleteNH
                    ? "枠高(H1～3) と 内部チリ(NC1,2) をもとに<br>内部高(NH1～3) を再計算しますか？"
                    : "枠高(H1～3) と 内部チリ(NC1,2) をもとに<br>内部高(NH1～3) を計算しますか？";
                title = _calcCompleteNH ? "内部高(NH1～3) の再計算" : "内部高(NH1～3) の計算";
            }
            else if (_calcCompleteNH && hasNh)
            {
                computeNh = false;
                msg += "内部高(NH1～3) と 内部チリ(NC1,2) をもとに<br>枠高(H1～3) を計算しますか？";
                title = "枠高(H1～3) の計算";
            }
            else
            {
                return;
            }

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                title,
                new ConfirmOptions { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                if (computeNh)
                {
                    _calcCompleteNH = true;
                    await ApplyTripletAsync(NH_IDS, HeightMeasurementCalculator.ComputeInteriorHeightFromFrame(h!, nc!));
                    if (_boardRef is not null)
                    {
                        await _boardRef.UpdateDoneFromForm("side", "NH1", true);
                    }
                }
                else
                {
                    _calcCompleteH = true;
                    await ApplyTripletAsync(H_IDS, HeightMeasurementCalculator.ComputeFrameHeightFromInterior(nh!, nc!));
                    if (_boardRef is not null)
                    {
                        await _boardRef.UpdateDoneFromForm("side", "H1", true);
                    }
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
    private async Task TryPromptComputeHfromGC()
    {
        if (_calcPromptBusy || !TryGetClearance(GC1_ID, GC2_ID, out var gc))
        {
            return;
        }

        var hasH = TryGetTriplet(H_IDS, out var h);
        var hasGh = TryGetTriplet(GH_IDS, out var gh);
        if (!hasH && !hasGh)
        {
            return;
        }

        _calcPromptBusy = true;
        try
        {
            string msg = "外部チリ(GC1,2)が変更されました。<br>";
            string title;
            bool computeGh;

            if (_calcCompleteH && hasH)
            {
                computeGh = true;
                msg += _calcCompleteGH
                    ? "枠高(H1～3) と 外部チリ(GC1,2) をもとに<br>外部高(GH1～3) を再計算しますか？"
                    : "枠高(H1～3) と 外部チリ(GC1,2) をもとに<br>外部高(GH1～3) を計算しますか？";
                title = _calcCompleteGH ? "外部高(GH1～3) の再計算" : "外部高(GH1～3) の計算";
            }
            else if (_calcCompleteGH && hasGh)
            {
                computeGh = false;
                msg += "外部高(GH1～3) と 外部チリ(GC1,2) をもとに<br>枠高(H1～3) を計算しますか？";
                title = "枠高(H1～3) の計算";
            }
            else
            {
                return;
            }

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                title,
                new ConfirmOptions { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                if (computeGh)
                {
                    _calcCompleteGH = true;
                    await ApplyTripletAsync(GH_IDS, HeightMeasurementCalculator.ComputeExteriorHeightFromFrame(h!, gc!));
                    if (_boardRef is not null)
                    {
                        await _boardRef.UpdateDoneFromForm("side", "GH1", true);
                    }
                }
                else
                {
                    _calcCompleteH = true;
                    await ApplyTripletAsync(H_IDS, HeightMeasurementCalculator.ComputeFrameHeightFromExterior(gh!, gc!));
                    if (_boardRef is not null)
                    {
                        await _boardRef.UpdateDoneFromForm("side", "H1", true);
                    }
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
    private async Task TryPromptComputeNHfromH()
    {
        if (_calcPromptBusy || !TryGetTriplet(H_IDS, out var h) || !TryGetClearance(NC1_ID, NC2_ID, out var nc))
        {
            return;
        }

        _calcPromptBusy = true;
        try
        {
            const string msg =
                "枠高(H1～3) と 内部チリ(NC1、NC2) をもとに<br>" +
                "内部高(NH1～3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "内部高(NH1～3) の計算",
                new ConfirmOptions { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteNH = true;
                await ApplyTripletAsync(NH_IDS, HeightMeasurementCalculator.ComputeInteriorHeightFromFrame(h!, nc!));
                StateHasChanged();

                if (_boardRef is not null)
                {
                    await _boardRef.UpdateDoneFromForm("side", "NH1", true);
                    await _boardRef.UpdateDoneFromForm("side", "NH2", true);
                    await _boardRef.UpdateDoneFromForm("side", "NH3", true);
                }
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
    private async Task TryPromptComputeGHfromH()
    {
        if (_calcPromptBusy || !TryGetTriplet(H_IDS, out var h) || !TryGetClearance(GC1_ID, GC2_ID, out var gc))
        {
            return;
        }

        _calcPromptBusy = true;
        try
        {
            const string msg =
                "枠高(H1～3) と 外部チリ(GC1,2) をもとに<br>" +
                "外部高(GH1～3) を計算しますか？";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                "外部高(GH1～3) の計算",
                new ConfirmOptions { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok == true)
            {
                _calcCompleteGH = true;
                await ApplyTripletAsync(GH_IDS, HeightMeasurementCalculator.ComputeExteriorHeightFromFrame(h!, gc!));
                StateHasChanged();

                if (_boardRef is not null)
                {
                    await _boardRef.UpdateDoneFromForm("side", "GH1", true);
                    await _boardRef.UpdateDoneFromForm("side", "GH2", true);
                    await _boardRef.UpdateDoneFromForm("side", "GH3", true);
                }
            }
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }

    /// <summary>
    /// 内部高(NH1～3)から内部チリ(NC1,2)を逆算
    /// </summary>
    private async Task TryPromptComputeNCfromNH()
    {
        if (_calcPromptBusy || !TryGetTriplet(H_IDS, out var h) || !TryGetTriplet(NH_IDS, out var nh))
        {
            return;
        }

        var nc1 = GetValueById(NC1_ID);
        var nc2 = GetValueById(NC2_ID);

        var computeNc2 = nc1.HasValue && nc1.Value >= 0 && (!nc2.HasValue || nc2.Value == 0);
        var computeNc1 = (!nc1.HasValue || nc1.Value == 0) && nc2.HasValue && nc2.Value >= 0;

        if (!computeNc2 && !computeNc1)
        {
            return;
        }

        _calcPromptBusy = true;
        try
        {
            var targetId = computeNc2 ? NC2_ID : NC1_ID;
            var knownId = computeNc2 ? NC1_ID : NC2_ID;
            var knownVal = computeNc2 ? nc1!.Value : nc2!.Value;

            var msg = computeNc2
                ? "内部高(NH1～3) - 枠高(H1～3) - 内部チリ上(NC1)<br>で 内部チリ下(NC2) を計算しますか？"
                : "内部高(NH1～3) - 枠高(H1～3) - 内部チリ下(NC2)<br>で 内部チリ上(NC1) を計算しますか？";
            var title = computeNc2 ? "内部チリ下(NC2) の計算" : "内部チリ上(NC1) の計算";

            var ok = await DialogService.Confirm(
                b => b.AddMarkupContent(0, msg),
                title,
                new ConfirmOptions { OkButtonText = "OK", CancelButtonText = "キャンセル" });

            if (ok != true)
            {
                return;
            }

            var result = HeightMeasurementCalculator.ComputeMissingClearance(nh!, h!, Millimeters.Create(knownVal));
            if (!result.IsConsistent || !result.ComputedValue.HasValue)
            {
                var nhVals = nh!.ToValues();
                var hVals = h!.ToValues();
                var c = result.PointCandidates;
                var errMsg =
                    $@"NH1[{nhVals[0]}] - H1[{hVals[0]}] - {knownId}[{knownVal}] = <span style=""color:red"">{c[0]}</span><br>" +
                    $@"NH2[{nhVals[1]}] - H2[{hVals[1]}] - {knownId}[{knownVal}] = <span style=""color:red"">{c[1]}</span><br>" +
                    $@"NH3[{nhVals[2]}] - H3[{hVals[2]}] - {knownId}[{knownVal}] = <span style=""color:red"">{c[2]}</span><br>" +
                    $"3ヶ所の高さから求めた値が異なるため<br>高さの値を修正するか、<br>{targetId} に実測値を入力してください。";

                await DialogService.OpenAsync<AlertDialog>(
                    "計算結果エラー",
                    new Dictionary<string, object>
                    {
                        ["Message"] = (RenderFragment)(b => b.AddMarkupContent(0, errMsg)),
                    },
                    new DialogOptions { Icon = "", Width = "400px", Height = "auto", CloseDialogOnOverlayClick = false });

                if (_boardRef is not null)
                {
                    await _boardRef.UpdateAlertFromForm("side", targetId, true);
                }

                return;
            }

            await SetValueByIdAsync(targetId, result.ComputedValue.Value);
            if (_boardRef is not null)
            {
                await _boardRef.UpdateDoneFromForm("side", targetId, true);
            }

            StateHasChanged();
        }
        finally
        {
            _calcPromptBusy = false;
        }
    }
    #endregion
}

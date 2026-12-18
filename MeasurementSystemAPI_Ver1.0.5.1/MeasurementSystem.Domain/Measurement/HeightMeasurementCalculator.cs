namespace MeasurementSystem.Domain.Measurement;

/// <summary>
/// 欠損チリ（NC1 または NC2）の逆算結果。
/// </summary>
public sealed record ClearanceCalculationResult(
    bool IsConsistent,
    double? ComputedValue,
    IReadOnlyList<double> PointCandidates);

/// <summary>
/// 枠高(H)・内部高(NH)・内部チリ(NC1, NC2) の3点整合性チェック結果。
/// </summary>
public sealed record HeightConsistencyResult(
    bool IsConsistent,
    IReadOnlyList<int> MismatchedPointIndices,
    IReadOnlyList<double> ExpectedInteriorHeights);

/// <summary>
/// 建築サッシ採寸における枠高(H)・内部高(NH)・外部高(GH)・チリ(NC/GC)の自動計算および整合性検証を行う純粋ドメインサービス。
/// UI（Blazor）から完全に独立しており、API・WASM クライアント双方から同一の業務ルールを実行できる。
/// </summary>
public static class HeightMeasurementCalculator
{
    public const double DefaultEqualityToleranceMm = 0.001;

    /// <summary>
    /// 内部高(NH1〜3) と 内部チリ(NC1, NC2) から 枠高(H1〜3) を算出する。
    /// 式: H_i = NH_i - NC1 - NC2
    /// </summary>
    public static DimensionTriplet ComputeFrameHeightFromInterior(
        DimensionTriplet interiorHeight,
        FrameClearance interiorClearance)
    {
        ArgumentNullException.ThrowIfNull(interiorHeight);
        ArgumentNullException.ThrowIfNull(interiorClearance);

        var totalClearance = interiorClearance.Total;
        return DimensionTriplet.Create(
            interiorHeight.First.Value - totalClearance,
            interiorHeight.Second.Value - totalClearance,
            interiorHeight.Third.Value - totalClearance);
    }

    /// <summary>
    /// 外部高(GH1〜3) と 外部チリ(GC1, GC2) から 枠高(H1〜3) を算出する。
    /// 式: H_i = GH_i - GC1 - GC2
    /// </summary>
    public static DimensionTriplet ComputeFrameHeightFromExterior(
        DimensionTriplet exteriorHeight,
        FrameClearance exteriorClearance)
    {
        ArgumentNullException.ThrowIfNull(exteriorHeight);
        ArgumentNullException.ThrowIfNull(exteriorClearance);

        var totalClearance = exteriorClearance.Total;
        return DimensionTriplet.Create(
            exteriorHeight.First.Value - totalClearance,
            exteriorHeight.Second.Value - totalClearance,
            exteriorHeight.Third.Value - totalClearance);
    }

    /// <summary>
    /// 枠高(H1〜3) と 内部チリ(NC1, NC2) から 内部高(NH1〜3) を算出する。
    /// 式: NH_i = H_i + NC1 + NC2
    /// </summary>
    public static DimensionTriplet ComputeInteriorHeightFromFrame(
        DimensionTriplet frameHeight,
        FrameClearance interiorClearance)
    {
        ArgumentNullException.ThrowIfNull(frameHeight);
        ArgumentNullException.ThrowIfNull(interiorClearance);

        var totalClearance = interiorClearance.Total;
        return DimensionTriplet.Create(
            frameHeight.First.Value + totalClearance,
            frameHeight.Second.Value + totalClearance,
            frameHeight.Third.Value + totalClearance);
    }

    /// <summary>
    /// 枠高(H1〜3) と 外部チリ(GC1, GC2) から 外部高(GH1〜3) を算出する。
    /// 式: GH_i = H_i + GC1 + GC2
    /// </summary>
    public static DimensionTriplet ComputeExteriorHeightFromFrame(
        DimensionTriplet frameHeight,
        FrameClearance exteriorClearance)
    {
        ArgumentNullException.ThrowIfNull(frameHeight);
        ArgumentNullException.ThrowIfNull(exteriorClearance);

        var totalClearance = exteriorClearance.Total;
        return DimensionTriplet.Create(
            frameHeight.First.Value + totalClearance,
            frameHeight.Second.Value + totalClearance,
            frameHeight.Third.Value + totalClearance);
    }

    /// <summary>
    /// 内部高(NH1〜3)・枠高(H1〜3)・既知の片側チリから、もう片側のチリを3点すべてについて逆算し一致を検証する。
    /// 式: missing_i = NH_i - H_i - known
    /// </summary>
    public static ClearanceCalculationResult ComputeMissingClearance(
        DimensionTriplet interiorHeight,
        DimensionTriplet frameHeight,
        Millimeters knownClearance,
        double toleranceMm = DefaultEqualityToleranceMm)
    {
        ArgumentNullException.ThrowIfNull(interiorHeight);
        ArgumentNullException.ThrowIfNull(frameHeight);
        ArgumentNullException.ThrowIfNull(knownClearance);

        var c1 = Math.Round(interiorHeight.First.Value - frameHeight.First.Value - knownClearance.Value, 2, MidpointRounding.AwayFromZero);
        var c2 = Math.Round(interiorHeight.Second.Value - frameHeight.Second.Value - knownClearance.Value, 2, MidpointRounding.AwayFromZero);
        var c3 = Math.Round(interiorHeight.Third.Value - frameHeight.Third.Value - knownClearance.Value, 2, MidpointRounding.AwayFromZero);

        var candidates = new[] { c1, c2, c3 };
        var consistent =
            Math.Abs(c1 - c2) <= toleranceMm &&
            Math.Abs(c1 - c3) <= toleranceMm &&
            c1 >= 0.0;

        return new ClearanceCalculationResult(
            IsConsistent: consistent,
            ComputedValue: consistent ? c1 : null,
            PointCandidates: candidates);
    }

    /// <summary>
    /// 枠高(H1〜3)・内部高(NH1〜3)・内部チリ(NC1, NC2) の3点すべてについて整合性を検証する。
    /// </summary>
    public static HeightConsistencyResult ValidateHeightConsistency(
        DimensionTriplet frameHeight,
        DimensionTriplet interiorHeight,
        FrameClearance interiorClearance,
        double toleranceMm = DefaultEqualityToleranceMm)
    {
        ArgumentNullException.ThrowIfNull(frameHeight);
        ArgumentNullException.ThrowIfNull(interiorHeight);
        ArgumentNullException.ThrowIfNull(interiorClearance);

        var expected = ComputeInteriorHeightFromFrame(frameHeight, interiorClearance);
        var actualValues = interiorHeight.ToValues();
        var expectedValues = expected.ToValues();
        var mismatched = new List<int>();

        for (var i = 0; i < 3; i++)
        {
            if (Math.Abs(expectedValues[i] - actualValues[i]) > toleranceMm)
            {
                mismatched.Add(i + 1);
            }
        }

        return new HeightConsistencyResult(
            IsConsistent: mismatched.Count == 0,
            MismatchedPointIndices: mismatched,
            ExpectedInteriorHeights: expectedValues);
    }
}

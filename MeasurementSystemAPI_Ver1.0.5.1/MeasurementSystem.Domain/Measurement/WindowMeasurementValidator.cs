namespace MeasurementSystem.Domain.Measurement;

/// <summary>
/// 窓採寸値のドメイン検証結果。
/// </summary>
public sealed record MeasurementValidationIssue(string Code, string Field, string Message, bool IsWarning);

/// <summary>
/// 窓採寸の業務ルール検証を集約する純粋ドメインバリデータ。
/// 一般的な建築サッシ採寸の概念（負値禁止・上限範囲・3点歪み許容差・枠高と内部/外部高の整合性）を適用する。
/// </summary>
public static class WindowMeasurementValidator
{
    public static IReadOnlyList<MeasurementValidationIssue> Validate(
        double?[]? widths = null,
        double?[]? heights = null,
        double?[]? interiorHeights = null,
        double?[]? exteriorHeights = null,
        double? nc1 = null,
        double? nc2 = null,
        double? gc1 = null,
        double? gc2 = null,
        double maxSpreadToleranceMm = DimensionTriplet.DefaultToleranceMm)
    {
        var issues = new List<MeasurementValidationIssue>();

        ValidateGroup("W", widths, maxSpreadToleranceMm, issues);
        ValidateGroup("H", heights, maxSpreadToleranceMm, issues);
        ValidateGroup("NH", interiorHeights, maxSpreadToleranceMm, issues);
        ValidateGroup("GH", exteriorHeights, maxSpreadToleranceMm, issues);

        ValidateSingle("NC1", nc1, issues);
        ValidateSingle("NC2", nc2, issues);
        ValidateSingle("GC1", gc1, issues);
        ValidateSingle("GC2", gc2, issues);

        if (TryBuildTriplet(heights, out var hTriplet) &&
            TryBuildTriplet(interiorHeights, out var nhTriplet) &&
            nc1.HasValue && nc2.HasValue &&
            Millimeters.TryCreate(nc1.Value, out _, out _) &&
            Millimeters.TryCreate(nc2.Value, out _, out _))
        {
            var clearance = FrameClearance.Create(nc1.Value, nc2.Value);
            var consistency = HeightMeasurementCalculator.ValidateHeightConsistency(hTriplet!, nhTriplet!, clearance);
            if (!consistency.IsConsistent)
            {
                issues.Add(new MeasurementValidationIssue(
                    Code: "HEIGHT_INTERIOR_MISMATCH",
                    Field: "NH",
                    Message: $"枠高(H) + 内部チリ(NC1+NC2) と 内部高(NH) が一致しません（不一致箇所: {string.Join(", ", consistency.MismatchedPointIndices)}）。",
                    IsWarning: true));
            }
        }

        if (TryBuildTriplet(heights, out var hTripletExt) &&
            TryBuildTriplet(exteriorHeights, out var ghTriplet) &&
            gc1.HasValue && gc2.HasValue &&
            Millimeters.TryCreate(gc1.Value, out _, out _) &&
            Millimeters.TryCreate(gc2.Value, out _, out _))
        {
            var clearance = FrameClearance.Create(gc1.Value, gc2.Value);
            var expected = HeightMeasurementCalculator.ComputeExteriorHeightFromFrame(hTripletExt!, clearance).ToValues();
            var actual = ghTriplet!.ToValues();
            var mismatches = new List<int>();
            for (var i = 0; i < 3; i++)
            {
                if (Math.Abs(expected[i] - actual[i]) > HeightMeasurementCalculator.DefaultEqualityToleranceMm)
                {
                    mismatches.Add(i + 1);
                }
            }

            if (mismatches.Count > 0)
            {
                issues.Add(new MeasurementValidationIssue(
                    Code: "HEIGHT_EXTERIOR_MISMATCH",
                    Field: "GH",
                    Message: $"枠高(H) + 外部チリ(GC1+GC2) と 外部高(GH) が一致しません（不一致箇所: {string.Join(", ", mismatches)}）。",
                    IsWarning: true));
            }
        }

        return issues;
    }

    private static void ValidateSingle(string field, double? value, List<MeasurementValidationIssue> issues)
    {
        if (!value.HasValue)
        {
            return;
        }

        if (!Millimeters.TryCreate(value.Value, out _, out var error))
        {
            issues.Add(new MeasurementValidationIssue("DIMENSION_OUT_OF_RANGE", field, error!, IsWarning: false));
        }
    }

    private static void ValidateGroup(
        string prefix,
        double?[]? values,
        double maxSpreadToleranceMm,
        List<MeasurementValidationIssue> issues)
    {
        if (values is null)
        {
            return;
        }

        for (var i = 0; i < values.Length; i++)
        {
            ValidateSingle($"{prefix}{i + 1}", values[i], issues);
        }

        if (TryBuildTriplet(values, out var triplet) && !triplet!.IsWithinTolerance(maxSpreadToleranceMm))
        {
            issues.Add(new MeasurementValidationIssue(
                Code: "TRIPLET_SPREAD_EXCEEDED",
                Field: prefix,
                Message: $"{prefix}1〜3 の最大差が {triplet.Spread:0.##}mm あります（許容目安: {maxSpreadToleranceMm:0.##}mm）。枠の歪みまたは入力ミスを確認してください。",
                IsWarning: true));
        }
    }

    private static bool TryBuildTriplet(double?[]? values, out DimensionTriplet? triplet)
    {
        if (values is { Length: >= 3 } &&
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
}

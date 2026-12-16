using System.Globalization;
using MeasurementSystem.Domain.Common;

namespace MeasurementSystem.Domain.Measurement;

/// <summary>
/// 建築開口部・サッシ採寸で扱うミリメートル寸法（0 〜 50,000 mm）を表すドメインプリミティブ。
/// </summary>
public sealed record Millimeters : IComparable<Millimeters>
{
    public const double MinValue = 0.0;
    public const double MaxValue = 50_000.0;

    public double Value { get; }

    private Millimeters(double value) => Value = value;

    public static Millimeters Create(double value) =>
        TryCreate(value, out var result, out var error)
            ? result!
            : throw new DomainValidationException("DIMENSION_INVALID", error!);

    public static bool TryCreate(double value, out Millimeters? result, out string? error)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            result = null;
            error = "寸法は有効な数値で指定してください。";
            return false;
        }

        if (value < MinValue || value > MaxValue)
        {
            result = null;
            error = $"寸法は {MinValue:0}mm 以上 {MaxValue:0}mm 以下で指定してください。（指定値: {value.ToString(CultureInfo.InvariantCulture)}）";
            return false;
        }

        result = new Millimeters(Math.Round(value, 2, MidpointRounding.AwayFromZero));
        error = null;
        return true;
    }

    public static Millimeters FromMeters(double meters) => Create(meters * 1000.0);

    public int CompareTo(Millimeters? other) => other is null ? 1 : Value.CompareTo(other.Value);

    public static bool operator <(Millimeters? left, Millimeters? right) => Comparer<Millimeters>.Default.Compare(left, right) < 0;
    public static bool operator <=(Millimeters? left, Millimeters? right) => Comparer<Millimeters>.Default.Compare(left, right) <= 0;
    public static bool operator >(Millimeters? left, Millimeters? right) => Comparer<Millimeters>.Default.Compare(left, right) > 0;
    public static bool operator >=(Millimeters? left, Millimeters? right) => Comparer<Millimeters>.Default.Compare(left, right) >= 0;

    public override string ToString() => $"{Value.ToString("0.##", CultureInfo.InvariantCulture)}mm";
}

/// <summary>
/// レーザー距離計の計測値（メートル単位）を表す値オブジェクト。
/// </summary>
public sealed record LaserDistance
{
    public const double MinMeters = 0.0;
    public const double MaxMeters = 50.0;

    public double Meters { get; }

    private LaserDistance(double meters) => Meters = meters;

    public static LaserDistance Create(double meters) =>
        TryCreate(meters, out var result, out var error)
            ? result!
            : throw new DomainValidationException("LASER_DISTANCE_INVALID", error!);

    public static bool TryCreate(double meters, out LaserDistance? result, out string? error)
    {
        if (double.IsNaN(meters) || double.IsInfinity(meters) || meters < MinMeters || meters > MaxMeters)
        {
            result = null;
            error = $"レーザー距離は {MinMeters:0}m 以上 {MaxMeters:0}m 以下で指定してください。";
            return false;
        }

        result = new LaserDistance(meters);
        error = null;
        return true;
    }

    public Millimeters ToMillimeters() => Millimeters.FromMeters(Meters);

    public override string ToString() => $"{Meters.ToString("0.###", CultureInfo.InvariantCulture)}m";
}

/// <summary>
/// 開口部の3点採寸値（左/中/右 または 上/中/下）を表す値オブジェクト。
/// 最小値・最大値・平均値・歪み幅（最大-最小）を提供する。
/// </summary>
public sealed record DimensionTriplet
{
    public const double DefaultToleranceMm = 5.0;

    public Millimeters First { get; }
    public Millimeters Second { get; }
    public Millimeters Third { get; }

    private DimensionTriplet(Millimeters first, Millimeters second, Millimeters third)
    {
        First = first;
        Second = second;
        Third = third;
    }

    public static DimensionTriplet Create(double m1, double m2, double m3) =>
        new(Millimeters.Create(m1), Millimeters.Create(m2), Millimeters.Create(m3));

    public static DimensionTriplet Create(Millimeters first, Millimeters second, Millimeters third)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(third);
        return new DimensionTriplet(first, second, third);
    }

    public double Min => Math.Min(First.Value, Math.Min(Second.Value, Third.Value));

    public double Max => Math.Max(First.Value, Math.Max(Second.Value, Third.Value));

    public double Average => Math.Round((First.Value + Second.Value + Third.Value) / 3.0, 2, MidpointRounding.AwayFromZero);

    public double Spread => Math.Round(Max - Min, 2, MidpointRounding.AwayFromZero);

    public bool IsWithinTolerance(double maxSpreadMm = DefaultToleranceMm) => Spread <= maxSpreadMm;

    public IReadOnlyList<double> ToValues() => [First.Value, Second.Value, Third.Value];
}

/// <summary>
/// 枠と内部/外部仕上げ面とのチリ（上下クリアランス: NC1/NC2 または GC1/GC2）を表す値オブジェクト。
/// </summary>
public sealed record FrameClearance
{
    public Millimeters Top { get; }
    public Millimeters Bottom { get; }

    private FrameClearance(Millimeters top, Millimeters bottom)
    {
        Top = top;
        Bottom = bottom;
    }

    public static FrameClearance Create(double top, double bottom) =>
        new(Millimeters.Create(top), Millimeters.Create(bottom));

    public double Total => Math.Round(Top.Value + Bottom.Value, 2, MidpointRounding.AwayFromZero);
}

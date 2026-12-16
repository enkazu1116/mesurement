using System.Text;
using MeasurementSystem.Domain.Common;

namespace MeasurementSystem.Domain.SiteManagement;

/// <summary>
/// 日本の郵便番号（正規化済み 7 桁数字）を表すドメインプリミティブ。
/// 全角数字・ハイフン・前後空白を吸収する。
/// </summary>
public sealed record PostalCode
{
    public string Value { get; }

    private PostalCode(string value) => Value = value;

    public static PostalCode Create(string? raw) =>
        TryCreate(raw, out var value, out var error)
            ? value!
            : throw new DomainValidationException("POSTAL_CODE_INVALID", error!);

    public static bool TryCreate(string? raw, out PostalCode? value, out string? error)
    {
        var digits = Normalize(raw);
        if (digits.Length != 7 || !digits.All(char.IsAsciiDigit))
        {
            value = null;
            error = "郵便番号は 7 桁の数字で入力してください。";
            return false;
        }

        value = new PostalCode(digits);
        error = null;
        return true;
    }

    public string ToDisplay() => $"{Value[..3]}-{Value[3..]}";

    public override string ToString() => ToDisplay();

    private static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw.Trim())
        {
            if (ch is '-' or 'ー' or '－' or '―' or '‐' or ' ' or '\u3000')
            {
                continue;
            }

            if (ch is >= '０' and <= '９')
            {
                sb.Append((char)(ch - '０' + '0'));
            }
            else
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }
}

/// <summary>
/// 棟・階・部屋・窓など階層内の並び順番号（1 以上）。
/// 挿入時の後続シフト操作を型に閉じ込める。
/// </summary>
public sealed record HierarchyNumber : IComparable<HierarchyNumber>
{
    public int Value { get; }

    private HierarchyNumber(int value) => Value = value;

    public static HierarchyNumber Create(int value)
    {
        if (value < 1)
        {
            throw new DomainValidationException("HIERARCHY_NUMBER_INVALID", $"階層番号は 1 以上である必要があります。（指定値: {value}）");
        }

        return new HierarchyNumber(value);
    }

    public HierarchyNumber Next() => new(Value + 1);

    public HierarchyNumber Shift(int delta) => Create(Value + delta);

    public int CompareTo(HierarchyNumber? other) => other is null ? 1 : Value.CompareTo(other.Value);

    public static bool operator <(HierarchyNumber? left, HierarchyNumber? right) => Comparer<HierarchyNumber>.Default.Compare(left, right) < 0;
    public static bool operator <=(HierarchyNumber? left, HierarchyNumber? right) => Comparer<HierarchyNumber>.Default.Compare(left, right) <= 0;
    public static bool operator >(HierarchyNumber? left, HierarchyNumber? right) => Comparer<HierarchyNumber>.Default.Compare(left, right) > 0;
    public static bool operator >=(HierarchyNumber? left, HierarchyNumber? right) => Comparer<HierarchyNumber>.Default.Compare(left, right) >= 0;

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

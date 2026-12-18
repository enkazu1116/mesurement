using System.Reflection;
using MeasurementApp.Models;

namespace MeasurementApp.Features.WindowMeasurement;

/// <summary>
/// WindowMeasurement 機能スライスのフィールド値読み書き・計測ID抽出・行フィルタリング（純粋関数・単体テスト可能）。
/// </summary>
public static class WindowDetailFieldAccessor
{
    private static readonly HashSet<string> CommonIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "W1", "W2", "W3", "H1", "H2", "H3", "WM"
    };

    public static string? BuildInputStyle(string? width)
        => string.IsNullOrWhiteSpace(width) ? null : $"width:{width}";

    public static string ExtractMeasureId(string label)
    {
        var s = label.Trim();
        var idx = s.IndexOfAny(new[] { '：', ':', ' ' });
        var head = idx > 0 ? s.Substring(0, idx) : s;

        if (s.Contains(':') || s.Contains('：'))
        {
            var parts = s.Split(new[] { ':', '：' }, 2);
            return parts.Length == 2 ? parts[1].Trim() : head;
        }

        return head;
    }

    public static bool IsCommonRow(RowDef row)
    {
        var id = ExtractMeasureId(row.Label);
        return !string.IsNullOrEmpty(id) && CommonIds.Contains(id);
    }

    public static IEnumerable<RowDef> FilterRows(IEnumerable<RowDef> rows, string currentDiagram)
        => rows.Where(r => IsCommonRow(r) || r.Diagram == currentDiagram);

    public static PropertyInfo? GetProperty(object? target, string propertyName)
        => target?.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);

    public static string GetString(object? target, string propertyName)
    {
        var p = GetProperty(target, propertyName);
        var v = p?.GetValue(target);
        return v?.ToString() ?? string.Empty;
    }

    public static bool SetString(object? target, string propertyName, string value)
    {
        var p = GetProperty(target, propertyName);
        if (p is null || target is null) return false;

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

        p.SetValue(target, converted);
        return true;
    }

    public static decimal? GetDecimal(object? target, string propertyName)
    {
        var p = GetProperty(target, propertyName);
        var v = p?.GetValue(target);
        if (v is null) return null;

        try { return Convert.ToDecimal(v); }
        catch { return null; }
    }

    public static bool SetDecimal(object? target, string propertyName, decimal? value)
    {
        var p = GetProperty(target, propertyName);
        if (p is null || target is null) return false;

        var t = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
        object? converted = value is null ? null : Convert.ChangeType(value, t);
        p.SetValue(target, converted);
        return true;
    }
}

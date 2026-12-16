using MeasurementApp.Models;

namespace MeasurementApp.Features.Navigator;

/// <summary>
/// Navigator 機能スライスの検索・フィルタリングロジック（純粋関数・単体テスト可能）。
/// </summary>
public static class NavigatorSearchFilter
{
    public static string[] GetKeywords(string? text)
    {
        var normalized = (text ?? string.Empty).Trim().Replace('　', ' ');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return Array.Empty<string>();
        }

        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static bool ContainsKeywords(string? target, string[] keywords)
    {
        if (keywords.Length == 0)
        {
            return true;
        }

        var value = target ?? string.Empty;
        return keywords.All(k => value.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    public static List<SiteViewModel> FilterSites(
        IEnumerable<SiteViewModel>? sites,
        string[] siteKeywords,
        bool showInProgress,
        bool showCompleted)
    {
        if (sites is null)
        {
            return new List<SiteViewModel>();
        }

        var query = sites.Where(site => (showInProgress && !site.Complete) || (showCompleted && site.Complete));

        if (siteKeywords.Length > 0)
        {
            query = query.Where(site =>
                ContainsKeywords(site.Code, siteKeywords) ||
                ContainsKeywords(site.Name, siteKeywords));
        }

        return query.OrderBy(x => x.Code).ThenBy(x => x.Name).ToList();
    }
}

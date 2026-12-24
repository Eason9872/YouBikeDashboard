using YouBikeDashboard.Models;

namespace YouBikeDashboard.Services;

internal enum StationFilter
{
    All,
    Rentable,
    LowStock,
    Empty,
    Suspended
}

internal static class StationQuery
{
    public static IEnumerable<Station> Filter(IEnumerable<Station> rows,
        string? district, string keyword, StationFilter filter)
    {
        return rows.Where(row =>
            (district is null || row.District == district)
            && (row.DisplayName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                || row.Address.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            && MatchesStatus(row, filter));
    }

    private static bool MatchesStatus(Station row, StationFilter filter) => filter switch
    {
        StationFilter.Rentable => row.IsOperating && row.Rentable > 0,
        StationFilter.LowStock => row.IsOperating && row.Rentable is >= 1 and <= 3,
        StationFilter.Empty => row.IsOperating && row.Rentable == 0,
        StationFilter.Suspended => !row.IsOperating,
        _ => true
    };

    public static Station[] ChartRows(IEnumerable<Station> rows)
    {
        return rows.Where(row => row.IsOperating)
            .OrderByDescending(row => row.Rentable)
            .ThenBy(row => row.Id, StringComparer.Ordinal)
            .Take(5).ToArray();
    }
}

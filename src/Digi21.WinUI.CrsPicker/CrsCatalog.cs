using Digi21.CrsKit.Interop;

namespace Digi21.WinUI.CrsPicker;

// One coordinate reference system (CRS) row of the picker lists; DisplayName formats the European Petroleum Survey Group (EPSG) code and the CRS name when accessed.
internal sealed record CrsRow(int Code, string Name, string Kind)
{
    public string DisplayName => $"EPSG:{Code} — {Name}";
}

// Read-only descriptive metadata of a CRS, mapped off the WinRT CrsDetails so the
// view model stays free of the interop types.
internal sealed record CrsDetails(
    int Code, string Name, string Kind, int AxisCount, string AreaOfUse,
    string DatumName, string DatumOrigin, string PrimeMeridianName, string EllipsoidName);

// Axis order used by the view model; CrsCatalog converts it to Digi21.CrsKit.Interop.AxisOrder.
internal enum CrsAxisOrder { Default, EastNorth, NorthEast }

// The picker's access to the process-wide CrsEngine. Caches the list of each requested kind for the lifetime of the
// process; later requests for the same kind return the cached list.
internal static class CrsCatalog
{
    private static readonly Dictionary<string, IReadOnlyList<CrsRow>> EnumerationCache = new();

    public static IReadOnlyList<CrsRow> Enumerate(string kind)
    {
        if (EnumerationCache.TryGetValue(kind, out var cached)) return cached;

        var list = new List<CrsRow>();
        try
        {
            foreach (var c in CrsEngine.EnumerateCoordinateSystems(kind))
                list.Add(new CrsRow(c.Code, c.Name, c.Kind));
        }
        catch { /* a kind may be absent in a given dataset */ }

        list.Sort((a, b) => a.Code.CompareTo(b.Code));
        EnumerationCache[kind] = list;
        return list;
    }

    public static CrsDetails GetDetails(int code)
    {
        var d = CrsEngine.GetDetails(code);
        return new CrsDetails(d.Code, d.Name, d.Kind, d.AxisCount, d.AreaOfUse,
            d.DatumName, d.DatumOrigin, d.PrimeMeridianName, d.EllipsoidName);
    }

    public static string GetWktWithAxisOrder(int code, CrsAxisOrder order) =>
        CrsEngine.GetWktWithAxisOrder(code, ConvertToInteropAxisOrder(order));

    public static string GetCompoundWkt(int horizontalCode, int verticalCode) =>
        CrsEngine.GetCompoundWkt(horizontalCode, verticalCode);

    public static string GetCrsNameFromWkt(string wkt) => CrsEngine.GetCrsNameFromWkt(wkt);

    public static string GetCatalogueAxisNamesLabel(int code) => CrsEngine.GetCatalogueAxisNamesLabel(code);

    public static string DescribeAxes(string wkt) => CrsEngine.DescribeAxes(wkt);

    public static string GetHorizontalWkt(string wkt) => CrsEngine.GetHorizontalWkt(wkt);

    public static string GetVerticalWkt(string wkt) => CrsEngine.GetVerticalWkt(wkt);

    public static bool IsHorizontalComponentLocal(string wkt) => CrsEngine.IsHorizontalComponentLocal(wkt);

    public static string GetUnknownLocalWkt() => CrsEngine.GetUnknownLocalWkt();

    public static int GetEpsgCode(string wkt) => CrsEngine.GetEpsgCode(wkt);

    private static AxisOrder ConvertToInteropAxisOrder(CrsAxisOrder order) => order switch
    {
        CrsAxisOrder.EastNorth => AxisOrder.EastNorth,
        CrsAxisOrder.NorthEast => AxisOrder.NorthEast,
        _ => AxisOrder.Default,
    };
}

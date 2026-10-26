using Digi21.CrsKit.Interop;

namespace Digi21.WinUI.CrsPicker;

// One CRS row in the picker list/search (code + name); the display caption is precomputed.
internal sealed record CrsRow(int Code, string Name, string Kind)
{
    public string Display => $"EPSG:{Code} — {Name}";
}

// Read-only descriptive metadata of a CRS, mapped off the WinRT CrsDetails so the
// view model stays free of the interop types.
internal sealed record CrsDetail(
    int Code, string Name, string Kind, int AxisCount, string AreaOfUse,
    string DatumName, string DatumOrigin, string PrimeMeridian, string Ellipsoid);

// Picker-side mirror of Digi21.CrsKit.Interop.AxisOrder (keeps the interop enum out of the view model).
internal enum CrsAxisOrder { Default, EastNorth, NorthEast }

// The picker's access to the process-wide CrsEngine. Memoizes the (slow) per-kind enumeration for the
// lifetime of the process, so reopening the picker does not enumerate the EPSG catalogue again.
internal static class CrsCatalog
{
    private static readonly Dictionary<string, IReadOnlyList<CrsRow>> EnumerationCache = new();

    public static IReadOnlyList<CrsRow> Enumerate(string kind)
    {
        if (EnumerationCache.TryGetValue(kind, out var cached)) return cached;

        var list = new List<CrsRow>();
        try
        {
            foreach (var c in CrsEngine.Enumerate(kind))
                list.Add(new CrsRow(c.Code, c.Name, c.Kind));
        }
        catch { /* a kind may be absent in a given dataset */ }

        list.Sort((a, b) => a.Code.CompareTo(b.Code));
        EnumerationCache[kind] = list;
        return list;
    }

    public static CrsDetail GetDetails(int code)
    {
        var d = CrsEngine.GetDetails(code);
        return new CrsDetail(d.Code, d.Name, d.Kind, d.AxisCount, d.AreaOfUse,
            d.DatumName, d.DatumOrigin, d.PrimeMeridian, d.Ellipsoid);
    }

    public static string GetWktWithAxisOrder(int code, CrsAxisOrder order) =>
        CrsEngine.GetWktWithAxisOrder(code, Map(order));

    public static string GetCompoundWkt(int horizontalCode, int verticalCode) =>
        CrsEngine.GetCompoundWkt(horizontalCode, verticalCode);

    public static string GetNameOfWkt(string wkt) => CrsEngine.GetNameOfWkt(wkt);

    public static string GetStandardAxisLabel(int code) => CrsEngine.GetStandardAxisLabel(code);

    private static AxisOrder Map(CrsAxisOrder order) => order switch
    {
        CrsAxisOrder.EastNorth => AxisOrder.EastNorth,
        CrsAxisOrder.NorthEast => AxisOrder.NorthEast,
        _ => AxisOrder.Default,
    };
}

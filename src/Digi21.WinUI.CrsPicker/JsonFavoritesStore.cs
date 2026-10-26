using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Digi21.WinUI.CrsPicker;

// The favorite coordinate reference systems (name -> Well-Known Text definition), stored as JavaScript Object Notation (JSON)
// in the file specified by CrsPickerOptions.FavoritesFilePath.
internal sealed class JsonFavoritesStore(string filePath)
{

    public IReadOnlyList<CrsSelection> Load()
    {
        var map = LoadFavoriteWktsByDisplayName();
        return map.Select(kv => new CrsSelection(kv.Key, kv.Value))
                  .OrderBy(s => s.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                  .ToList();
    }

    public void Add(CrsSelection selection)
    {
        var map = LoadFavoriteWktsByDisplayName();
        // The display name is the JSON key: saving a favorite with an existing name replaces its WKT.
        map[selection.DisplayName] = selection.Wkt;
        Save(map);
    }

    public void Remove(string displayName)
    {
        var map = LoadFavoriteWktsByDisplayName();
        if (map.Remove(displayName)) Save(map);
    }

    private Dictionary<string, string> LoadFavoriteWktsByDisplayName()
    {
        try
        {
            if (File.Exists(filePath))
                return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(filePath))
                       ?? new Dictionary<string, string>();
        }
        catch { /* fall through to empty */ }
        return new Dictionary<string, string>();
    }

    private void Save(Dictionary<string, string> map)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true }));
    }
}

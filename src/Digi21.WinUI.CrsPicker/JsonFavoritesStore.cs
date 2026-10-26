using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Digi21.WinUI.CrsPicker;

// The memorized systems (name -> WKT), stored as JSON in the file that CrsPickerOptions.FavoritesFilePath names.
internal sealed class JsonFavoritesStore(string filePath)
{

    public IReadOnlyList<CrsSelection> Load()
    {
        var map = LoadMap();
        return map.Select(kv => new CrsSelection(kv.Key, kv.Value))
                  .OrderBy(s => s.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                  .ToList();
    }

    public void Add(CrsSelection selection)
    {
        var map = LoadMap();
        map[selection.DisplayName] = selection.Wkt; // name is the key, like nativo's "memorized" entries
        Save(map);
    }

    public void Remove(string displayName)
    {
        var map = LoadMap();
        if (map.Remove(displayName)) Save(map);
    }

    private Dictionary<string, string> LoadMap()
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

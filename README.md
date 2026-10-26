# Digi21.WinUI.CrsPicker

A WinUI 3 dialog to pick a coordinate reference system (CRS) from the EPSG catalogue: EPSG lists by kind, compound
systems, manual Well-Known Text (WKT) definitions, `.prj` import and export, and favorite coordinate reference systems.

The dialog reads the EPSG catalogue through the [Digi21.CrsKit.Interop](https://github.com/digi21/Digi21.CrsKit.Interop)
package, which gives .NET access to [crskit](https://github.com/digi21/crskit). The picker was extracted from
[Reproject](https://github.com/digi21/reproject).

## Building

Requirements: Visual Studio 2026 with the .NET desktop workload. Only x64 is supported.

Restore the NuGet packages and build the solution:

```
msbuild Digi21.WinUI.CrsPicker.sln -restore -p:Configuration=Release -p:Platform=x64
```

## Using the picker

Add a reference to the `Digi21.WinUI.CrsPicker` package in the application project and set
`<RuntimeIdentifier>win-x64</RuntimeIdentifier>`. This configuration makes the build copy the native dynamic-link
libraries (DLLs) from `Digi21.CrsKit.Interop` next to the application's executable.

The application initializes crskit once, with the path of the EPSG SQLite database and the directory where crskit
looks for grid files. The directory must end with a path separator, because crskit appends file names to it.

```csharp
using Digi21.CrsKit.Interop;
using Digi21.WinUI.CrsPicker;

CrsEngine.Initialize(@"C:\MyApp\Data\epsg-fiel.sqlite", @"C:\Users\me\AppData\Local\MyApp\Grids\");

var selection = await CrsPicker.PickAsync(window.Content.XamlRoot, new CrsPickerOptions
{
    FavoritesFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyApp", "crs-favorites.json"),
});

if (selection is not null)
    Console.WriteLine($"{selection.DisplayName}: {selection.Wkt}");
```

`CrsPicker.PickAsync` returns `null` when the user cancels. `CrsSelection.PickerState` records the category and the
choices of the selection. When `PickerState` is not null, passing the selection in `CrsPickerOptions.InitialSelection`
restores the saved category and choices.

The dialog texts are in Catalan, English, Basque, French, Galician, German, Italian and Spanish.

## License

Apache License 2.0. See [LICENSE](LICENSE).

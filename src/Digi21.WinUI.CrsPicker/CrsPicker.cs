using Digi21.CrsKit.Interop;
using Microsoft.UI.Xaml;

namespace Digi21.WinUI.CrsPicker;

/// <summary>Options of one call to <see cref="CrsPicker.PickAsync"/>.</summary>
public sealed record CrsPickerOptions
{
    /// <summary>Path of the JavaScript Object Notation (JSON) file that stores the favorite coordinate reference systems, for example
    /// %LOCALAPPDATA%\MyApp\crs-favorites.json. The picker creates the file and its directory when the user saves the first favorite.</summary>
    public required string FavoritesFilePath { get; init; }

    /// <summary>Dialog title, already translated; null shows the library's title.</summary>
    public string? Title { get; init; }

    /// <summary>Text shown under the title, already translated, for example the names of the point clouds whose coordinate
    /// reference system the user selects; null or an empty string shows none.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Selection whose <see cref="CrsSelection.PickerState"/> the dialog restores when it opens: the category and the
    /// choices within it. When InitialSelection is not null but InitialSelection.PickerState is null, the dialog restores
    /// InitialSelection.Wkt as it restores <see cref="InitialWkt"/>, unless InitialWkt is set.</summary>
    public CrsSelection? InitialSelection { get; init; }

    /// <summary>Well-Known Text (WKT) definition of the system that the dialog selects when it opens and InitialSelection has no
    /// PickerState. The dialog selects the unknown-system check box when OffersUnknownCrs is true and the horizontal component
    /// of the WKT is local; otherwise it selects the catalogue row, or the horizontal and vertical rows of the compound
    /// category, whose catalogue WKT equals the WKT without its leading and trailing white space in one of the axis orders,
    /// and opens the manual category with that trimmed WKT when no catalogue WKT equals it. When neither InitialWkt nor
    /// InitialSelection is set, the dialog opens the first category with nothing selected.</summary>
    public string? InitialWkt { get; init; }

    /// <summary>Shows a check box that selects the unknown coordinate reference system. When the check box is checked, the Wkt of
    /// the confirmed selection contains the value that <see cref="CrsEngine.GetUnknownLocalWkt"/> returns.</summary>
    public bool OffersUnknownCrs { get; init; }
}

/// <summary>Shows the coordinate reference system picker. Call <see cref="CrsEngine.Initialize"/> before calling PickAsync.</summary>
public static class CrsPicker
{
    /// <summary>Shows the picker over <paramref name="root"/> and returns the confirmed selection, or null when the user cancels.</summary>
    /// <exception cref="InvalidOperationException">CrsEngine.Initialize has not been called.</exception>
    public static async Task<CrsSelection?> PickAsync(XamlRoot root, CrsPickerOptions options)
    {
        if (!CrsEngine.IsInitialized)
            throw new InvalidOperationException("CrsEngine.Initialize must be called before CrsPicker.PickAsync.");

        var viewModel = new CrsPickerViewModel(new JsonFavoritesStore(options.FavoritesFilePath), new PrjFilePicker(root),
            options.OffersUnknownCrs, options.Subtitle);
        if (options.InitialSelection?.PickerState is not null)
            viewModel.Restore(options.InitialSelection);
        else if ((options.InitialWkt ?? options.InitialSelection?.Wkt) is { Length: > 0 } initialWkt)
            viewModel.RestoreFromWkt(initialWkt);

        var dialog = new CrsPickerDialog(viewModel) { XamlRoot = root };
        if (options.Title is { } title)
            dialog.Title = title;

        // The primary button and a double-click on a row set Result; it stays null when the user cancels.
        await dialog.ShowAsync();
        return viewModel.Result;
    }
}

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

    /// <summary>Selection whose <see cref="CrsSelection.PickerState"/> the dialog restores when it opens: the category and the
    /// choices within it. null, or a selection without PickerState, opens the first category with nothing selected.</summary>
    public CrsSelection? InitialSelection { get; init; }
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

        var viewModel = new CrsPickerViewModel(new JsonFavoritesStore(options.FavoritesFilePath), new PrjFilePicker(root));
        viewModel.Restore(options.InitialSelection);

        var dialog = new CrsPickerDialog(viewModel) { XamlRoot = root };
        if (options.Title is { } title)
            dialog.Title = title;

        // The primary button and a double-click on a row set Result; it stays null when the user cancels.
        await dialog.ShowAsync();
        return viewModel.Result;
    }
}

using System.Globalization;
using Microsoft.Windows.ApplicationModel.Resources;

namespace Digi21.WinUI.CrsPicker;

// Localizes code-side strings from this library's Resources.resw, the same catalogue x:Uid uses in the dialog.
// The build merges those strings into the application's resources.pri under the map Digi21.WinUI.CrsPicker/Resources.
internal static class Texts
{
    private static readonly ResourceLoader Loader =
        new(ResourceLoader.GetDefaultResourceFilePath(), "Digi21.WinUI.CrsPicker/Resources");

    public static string Get(string key)
    {
        var value = Loader.GetString(key);
        return string.IsNullOrEmpty(value) ? key : value; // fall back to the key if missing
    }

    public static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}

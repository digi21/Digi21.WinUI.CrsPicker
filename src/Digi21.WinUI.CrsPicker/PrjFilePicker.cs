using Microsoft.UI;
using Microsoft.UI.Xaml;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Digi21.WinUI.CrsPicker;

// Reads and writes the WKT of a coordinate reference system in ESRI .prj files and in .wkt files. The pickers need the HWND of the window that hosts the dialog,
// which the XamlRoot gives through its AppWindowId.
internal sealed class PrjFilePicker(XamlRoot root)
{
    private nint Hwnd => Win32Interop.GetWindowFromWindowId(root.ContentIslandEnvironment.AppWindowId);

    public async Task<string?> ImportWktFromFileAsync()
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, Hwnd);
        picker.FileTypeFilter.Add(".prj");
        picker.FileTypeFilter.Add(".wkt");
        picker.FileTypeFilter.Add(".txt");
        picker.FileTypeFilter.Add("*");

        var file = await picker.PickSingleFileAsync();
        if (file is null) return null;
        return (await FileIO.ReadTextAsync(file)).Trim();
    }

    public async Task ExportWktToFileAsync(string wkt, string suggestedName)
    {
        var picker = new FileSavePicker();
        InitializeWithWindow.Initialize(picker, Hwnd);
        picker.FileTypeChoices.Add(Texts.Get("FileTypePrj"), new List<string> { ".prj" });
        picker.FileTypeChoices.Add("WKT", new List<string> { ".wkt" });
        picker.SuggestedFileName = suggestedName;

        var file = await picker.PickSaveFileAsync();
        if (file is null) return;
        await FileIO.WriteTextAsync(file, wkt);
    }
}

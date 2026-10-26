using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Digi21.WinUI.CrsPicker;

// Public because the XAML compiler generates a public partial class; CrsPicker.PickAsync is the only way to create it.
public sealed partial class CrsPickerDialog : ContentDialog
{
    internal CrsPickerViewModel VM { get; }

    internal CrsPickerDialog(CrsPickerViewModel vm)
    {
        VM = vm;
        InitializeComponent();
        VM.PropertyChanged += OnViewModelPropertyChanged;
        Closed += (_, _) => VM.PropertyChanged -= OnViewModelPropertyChanged;
    }

    // A ComboBox does not redraw its closed box when the Content of the selected item changes. When StandardAxisLabel
    // changes and the first item is selected, this handler clears and restores the selection to redraw the item.
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CrsPickerViewModel.StandardAxisLabel)) return;
        DispatcherQueue.TryEnqueue(() =>
        {
            if (AxisOrderCombo.SelectedIndex != 0) return;
            AxisOrderCombo.SelectedIndex = -1;
            AxisOrderCombo.SelectedIndex = 0;
        });
    }

    private void OnPrimary(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (!VM.Confirm()) args.Cancel = true;
    }

    // Double-tapping a row of a list of systems calls Confirm; the dialog closes when Confirm returns true.
    private void OnItemDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (VM.Confirm()) Hide();
    }
}

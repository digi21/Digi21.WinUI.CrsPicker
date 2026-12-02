using System.ComponentModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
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

        // When the unknown-system check box is visible, ContentDialog initially gives it keyboard focus. When the categories are enabled
        // and the visible category has a text box, the Opened handler focuses that text box so that the user can enter text immediately.
        Opened += (_, _) =>
        {
            GetInitialFocusTextBox()?.Focus(FocusState.Programmatic);
            // Low dispatcher priority lets the visible lists complete their initial layout before ScrollSelectedRowsIntoView scrolls them.
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, ScrollSelectedRowsIntoView);
        };
    }

    // Requests scrolling to the selected row, with leading alignment, in each list that has a selection; collapsed lists do not scroll.
    private void ScrollSelectedRowsIntoView()
    {
        foreach (var list in new[] { ListRowsList, HorizontalRowsList, VerticalRowsList, FavoritesList })
            if (list.SelectedItem is { } selected) list.ScrollIntoView(selected, ScrollIntoViewAlignment.Leading);
    }

    // GetInitialFocusTextBox returns the text box of the visible category, or null when the unknown-system check box disables the
    // categories or when the favorites category, which has no text box, is visible.
    private TextBox? GetInitialFocusTextBox() =>
        VM.IsCrsUnknown ? null
        : VM.IsListMode ? SearchBox
        : VM.IsCompoundMode ? HorizontalSearchBox
        : VM.IsManualMode ? ManualWktBox
        : null;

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

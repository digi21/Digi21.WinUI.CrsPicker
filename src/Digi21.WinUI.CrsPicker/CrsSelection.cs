using System.Text.Json.Serialization;

namespace Digi21.WinUI.CrsPicker;

/// <summary>Contains the display name and the Well-Known Text (WKT) definition of a coordinate reference system.
/// CrsEngine.CreateTransformationFromWkt accepts this WKT.</summary>
/// <param name="PickerState">Category and choices that the picker restores when it receives this selection in
/// CrsPickerOptions.InitialSelection. PickerState is null for the favorites that JsonFavoritesStore loads and for selections
/// constructed without picker state.</param>
public sealed record CrsSelection(
    string DisplayName,
    string Wkt,
    // Serializes PickerState as the JavaScript Object Notation (JSON) property "Pick".
    [property: JsonPropertyName("Pick")] CrsPickState? PickerState = null);

/// <summary>Stores the index of the selected picker category and the values that restore that category. Only the fields
/// of the selected category are set.</summary>
/// <param name="CategoryIndex">Index of the category in the category list of the picker.</param>
/// <param name="Code">List categories: EPSG code of the selected system.</param>
/// <param name="AxisOrderIndex">List categories: index of the selected item of the axis order list.</param>
/// <param name="HorizontalCode">Compound category: EPSG code of the horizontal system.</param>
/// <param name="VerticalCode">Compound category: EPSG code of the vertical system; null when IsVerticalCrsUnknown is true or no
/// vertical system is selected.</param>
/// <param name="IsVerticalCrsUnknown">Compound category: state of the "Unknown vertical" check box.</param>
/// <param name="ManualWkt">Manual category: the WKT that the user pasted or imported.</param>
public sealed record CrsPickState(
    [property: JsonPropertyName("Category")] int CategoryIndex,
    int? Code = null,
    [property: JsonPropertyName("AxisOrder")] int AxisOrderIndex = 0,
    int? HorizontalCode = null,
    int? VerticalCode = null,
    [property: JsonPropertyName("UnknownVertical")] bool IsVerticalCrsUnknown = false,
    string ManualWkt = "");

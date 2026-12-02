using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Windows.ApplicationModel.DataTransfer;

namespace Digi21.WinUI.CrsPicker;

internal sealed partial class CrsPickerViewModel : ObservableObject
{
    // LabelKey is a Resources.resw key (localized when building Categories).
    private sealed record Category(string LabelKey, string Mode, string? Kind);

    private static readonly Category[] CategoryDefs =
    {
        new("CatGeographic2D", "list", "geographic 2D"),
        new("CatGeographic3D", "list", "geographic 3D"),
        new("CatProjected",    "list", "projected"),
        new("CatVertical",     "list", "vertical"),
        new("CatCompound",     "compound", null),
        new("CatManual",       "manual", null),
        new("CatFavorites",    "favorites", null),
    };

    private readonly JsonFavoritesStore _favoritesStore;
    private readonly PrjFilePicker _prjFilePicker;

    private string _mode = "list";
    private string? _kind;
    private List<CrsRow>? _listRows;     // every row of the current list kind (the full, unfiltered set)
    private List<CrsRow>? _horizontalRows;     // cached rows of the projected, geographic 2D and geographic 3D systems
    private List<CrsRow>? _verticalRows;       // every vertical system, for the vertical browse list
    private string _candidateName = string.Empty;
    private string _candidateWkt = string.Empty;

    public CrsPickerViewModel(JsonFavoritesStore favorites, PrjFilePicker files, bool offersUnknownCrs, string? subtitle)
    {
        _favoritesStore = favorites;
        _prjFilePicker = files;
        OffersUnknownCrs = offersUnknownCrs;
        Subtitle = subtitle ?? string.Empty;

        Categories = CategoryDefs.Select(c => Texts.Get(c.LabelKey)).ToList();

        ListSearchText = string.Empty;
        ListItems = Array.Empty<CrsRow>();
        HorizontalItems = Array.Empty<CrsRow>();
        VerticalItems = Array.Empty<CrsRow>();
        ManualWkt = string.Empty;
        WktPreview = string.Empty;
        HorizontalSearchText = string.Empty;
        VerticalSearchText = string.Empty;
        StandardAxisLabel = Texts.Get("AxisStandard");
        DetailName = Texts.Get("DetailNoSelection");
        DetailCodeKindAndAreaText = string.Empty;
        DetailDatumMeridianAndEllipsoidText = string.Empty;
        DetailErrorText = string.Empty;

        ApplyCategory(0);
    }

    // ---- bound collections / result -----------------------------------------

    public IReadOnlyList<string> Categories { get; }
    public ObservableCollection<CrsSelection> Favorites { get; } = new();

    // The chosen CRS once the user confirms, or null.
    public CrsSelection? Result { get; private set; }

    // Text shown under the title; HasSubtitle is false when Subtitle is empty.
    public string Subtitle { get; }
    public bool HasSubtitle => Subtitle.Length > 0;

    // Shows the check box that selects the unknown local system.
    public bool OffersUnknownCrs { get; }

    // While IsCrsUnknown is true, the candidate is the unknown local system and the categories and their lists are disabled.
    [ObservableProperty] public partial bool IsCrsUnknown { get; set; }
    public bool IsCategorySelectionEnabled => !IsCrsUnknown;

    partial void OnIsCrsUnknownChanged(bool value)
    {
        OnPropertyChanged(nameof(IsCategorySelectionEnabled));
        if (!value) { ApplyCategory(SelectedCategoryIndex); return; }

        AxisOrderEnabled = false;
        ResetStandardAxisLabel();
        var unknownWkt = CrsCatalog.GetUnknownLocalWkt();
        var unknownName = CrsCatalog.GetCrsNameFromWkt(unknownWkt);
        ShowNameOnly(unknownName);
        SetCandidate(unknownName, unknownWkt);
    }

    // ---- bound state ---------------------------------------------------------

    [ObservableProperty] public partial int SelectedCategoryIndex { get; set; }
    [ObservableProperty] public partial bool IsListMode { get; set; }
    [ObservableProperty] public partial bool IsCompoundMode { get; set; }
    [ObservableProperty] public partial bool IsManualMode { get; set; }
    [ObservableProperty] public partial bool IsFavoritesMode { get; set; }
    [ObservableProperty] public partial string ListSearchText { get; set; }
    // The full set of rows shown in the list, filtered live by ListSearchText, and the row selected in it.
    [ObservableProperty] public partial IReadOnlyList<CrsRow> ListItems { get; set; }
    [ObservableProperty] public partial CrsRow? SelectedListItem { get; set; }
    [ObservableProperty] public partial string DetailName { get; set; }
    [ObservableProperty] public partial string DetailCodeKindAndAreaText { get; set; }
    [ObservableProperty] public partial string DetailDatumMeridianAndEllipsoidText { get; set; }
    // Set when the selected system cannot be created; the detail pane shows DetailErrorText in a red frame.
    [ObservableProperty] public partial bool HasDetailError { get; set; }
    [ObservableProperty] public partial string DetailErrorText { get; set; }
    [ObservableProperty] public partial string StandardAxisLabel { get; set; }
    [ObservableProperty] public partial bool AxisOrderEnabled { get; set; }
    [ObservableProperty] public partial int SelectedAxisOrderIndex { get; set; }
    [ObservableProperty] public partial string ManualWkt { get; set; }
    [ObservableProperty] public partial bool IsVerticalCrsUnknown { get; set; }
    [ObservableProperty] public partial bool CompoundVerticalEnabled { get; set; }
    [ObservableProperty] public partial CrsSelection? SelectedFavorite { get; set; }
    [ObservableProperty] public partial string WktPreview { get; set; }
    [ObservableProperty] public partial bool CanSelect { get; set; }
    [ObservableProperty] public partial bool IsLoadingCoordinateSystemRows { get; set; }
    // Compound mode: each half is a live-filtered browse list (text filters, selection picks a row).
    [ObservableProperty] public partial string HorizontalSearchText { get; set; }
    [ObservableProperty] public partial IReadOnlyList<CrsRow> HorizontalItems { get; set; }
    [ObservableProperty] public partial CrsRow? SelectedHorizontal { get; set; }
    [ObservableProperty] public partial string VerticalSearchText { get; set; }
    [ObservableProperty] public partial IReadOnlyList<CrsRow> VerticalItems { get; set; }
    [ObservableProperty] public partial CrsRow? SelectedVertical { get; set; }

    // ---- category switching --------------------------------------------------

    partial void OnSelectedCategoryIndexChanged(int value) => ApplyCategory(value);

    private void ApplyCategory(int categoryIndex)
    {
        if (categoryIndex < 0 || categoryIndex >= CategoryDefs.Length) return;
        var cat = CategoryDefs[categoryIndex];
        _mode = cat.Mode;
        _kind = cat.Kind;

        IsListMode = cat.Mode == "list";
        IsCompoundMode = cat.Mode == "compound";
        IsManualMode = cat.Mode == "manual";
        IsFavoritesMode = cat.Mode == "favorites";

        ClearCandidate();
        ShowNameOnly(string.Empty);
        ResetStandardAxisLabel();

        switch (cat.Mode)
        {
            case "list": PrepareList(); break;
            case "compound": PrepareCompound(); break;
            case "manual": AxisOrderEnabled = false; break;
            case "favorites": AxisOrderEnabled = false; LoadFavorites(); break;
        }
    }

    // ---- list mode -----------------------------------------------------------

    private IReadOnlyList<CrsRow> GetRows(string kind)
    {
        IsLoadingCoordinateSystemRows = true;
        try { return CrsCatalog.Enumerate(kind); }
        finally { IsLoadingCoordinateSystemRows = false; }
    }

    // Collapse to lowercase alphanumerics so "WGS84" and "WGS 84" compare equal
    // and punctuation ("/", "-", "·") is ignored.
    private static string NormalizeSearchText(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
            if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }

    // Token search: every whitespace-separated word must appear (in any order) in the
    // normalized name or code, so "WGS84 30N" finds "WGS 84 / UTM zone 30N".
    // Rows whose code equals a token come first, because the normalized name of "Pulkovo 1942(58)" also contains "4258";
    // OrderBy is stable: it keeps the input order among the rows with an exact code match and among the other rows.
    private static IEnumerable<CrsRow> Filter(IEnumerable<CrsRow> rows, string text)
    {
        var tokens = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                         .Select(NormalizeSearchText)
                         .Where(t => t.Length > 0)
                         .ToArray();
        if (tokens.Length == 0) return rows;
        return rows.Where(r =>
        {
            var name = NormalizeSearchText(r.Name);
            var code = r.Code.ToString();
            return tokens.All(t => name.Contains(t) || code.Contains(t));
        })
        .OrderBy(r => tokens.Contains(r.Code.ToString()) ? 0 : 1);
    }

    // Load the current list kind's rows and show them all up front (mirrors PrepareCompound).
    private void PrepareList()
    {
        AxisOrderEnabled = true;
        SelectedListItem = null;
        ListSearchText = string.Empty;
        _listRows = _kind is null ? null : GetRows(_kind).ToList();
        RefilterList();
    }

    // Filters _listRows with ListSearchText and assigns the matching rows to ListItems; an empty search text keeps every row.
    private void RefilterList() =>
        ListItems = _listRows is null ? Array.Empty<CrsRow>() : Filter(_listRows, ListSearchText).ToList();

    partial void OnListSearchTextChanged(string value) => RefilterList();

    partial void OnSelectedListItemChanged(CrsRow? value) => UpdateCandidateFromListItem(value);

    private void UpdateCandidateFromListItem(CrsRow? row)
    {
        if (row is null) { ResetStandardAxisLabel(); ClearCandidate(); ShowNameOnly(string.Empty); return; }
        var isHorizontal = row.Kind.Contains("geographic") || row.Kind.Contains("projected");
        AxisOrderEnabled = isHorizontal;
        UpdateStandardAxisLabel(isHorizontal ? row.Code : null);
        LoadListCandidate(row.Code);
    }

    partial void OnSelectedAxisOrderIndexChanged(int value)
    {
        if (value < 0) return;   // the dialog clears the selection for a moment to redraw the "Standard" label
        // While IsCrsUnknown is true, the candidate stays the unknown local system: OnIsCrsUnknownChanged resets the "Standard"
        // label, and the dialog then selects the first axis order again, while the list keeps its selected row.
        if (IsCrsUnknown) return;
        if (_mode == "list" && SelectedListItem is not null) LoadListCandidate(SelectedListItem.Code);
    }

    // ResetStandardAxisLabel shows the translated "Standard" label alone; UpdateStandardAxisLabel adds in parentheses
    // the axis names of the selected system, in the order that "Standard" produces.
    private void ResetStandardAxisLabel() => StandardAxisLabel = Texts.Get("AxisStandard");

    private void UpdateStandardAxisLabel(int? code)
    {
        if (code is null) { ResetStandardAxisLabel(); return; }
        try
        {
            var label = CrsCatalog.GetCatalogueAxisNamesLabel(code.Value);
            StandardAxisLabel = string.IsNullOrEmpty(label)
                ? Texts.Get("AxisStandard")
                : $"{Texts.Get("AxisStandard")} ({label})";
        }
        catch { ResetStandardAxisLabel(); }
    }

    private void LoadListCandidate(int code)
    {
        try
        {
            var d = CrsCatalog.GetDetails(code);
            ShowDetails(d);
            var wkt = CrsCatalog.GetWktWithAxisOrder(code, GetSelectedAxisOrder());
            SetCandidate(d.Name, wkt);
        }
        catch (Exception ex) { ShowError(ErrorText.GetMessageWithoutSystemPrefix(ex), SelectedListItem?.Name); ClearCandidate(); }
    }

    private CrsAxisOrder GetSelectedAxisOrder() =>
        AxisOrderEnabled ? GetAxisOrderOfComboItem(SelectedAxisOrderIndex) : CrsAxisOrder.Default;

    // Items of the axis order list: 0 Standard, 1 East-North, 2 North-East.
    private static CrsAxisOrder GetAxisOrderOfComboItem(int axisOrderIndex) => axisOrderIndex switch
    {
        1 => CrsAxisOrder.EastNorth,
        2 => CrsAxisOrder.NorthEast,
        _ => CrsAxisOrder.Default,
    };

    // ---- compound mode -------------------------------------------------------

    private void PrepareCompound()
    {
        AxisOrderEnabled = false;
        SelectedHorizontal = null;
        SelectedVertical = null;
        HorizontalSearchText = string.Empty;
        VerticalSearchText = string.Empty;
        IsVerticalCrsUnknown = false;
        CompoundVerticalEnabled = true;
        _verticalRows = GetRows("vertical").ToList();
        RefilterHorizontal();
        RefilterVertical();
    }

    private List<CrsRow> GetHorizontalRows() =>
        _horizontalRows ??= GetRows("projected")
            .Concat(GetRows("geographic 2D"))
            .Concat(GetRows("geographic 3D"))
            .OrderBy(r => r.Code).ToList();

    private void RefilterHorizontal() =>
        HorizontalItems = Filter(GetHorizontalRows(), HorizontalSearchText).ToList();

    private void RefilterVertical() =>
        VerticalItems = _verticalRows is null ? Array.Empty<CrsRow>() : Filter(_verticalRows, VerticalSearchText).ToList();

    partial void OnHorizontalSearchTextChanged(string value) => RefilterHorizontal();
    partial void OnVerticalSearchTextChanged(string value) => RefilterVertical();
    partial void OnSelectedHorizontalChanged(CrsRow? value) => RecomputeCompound();
    partial void OnSelectedVerticalChanged(CrsRow? value) => RecomputeCompound();

    partial void OnIsVerticalCrsUnknownChanged(bool value)
    {
        CompoundVerticalEnabled = !value;
        RecomputeCompound();
    }

    private void RecomputeCompound()
    {
        if (SelectedHorizontal is null) { ClearCandidate(); ShowNameOnly(string.Empty); return; }
        try
        {
            try { ShowDetails(CrsCatalog.GetDetails(SelectedHorizontal.Code)); }
            catch { ShowNameOnly(SelectedHorizontal.Name); }   // keep going, but clear the pane of the previous system

            if (IsVerticalCrsUnknown)
            {
                var wkt = CrsCatalog.GetWktWithAxisOrder(SelectedHorizontal.Code, CrsAxisOrder.Default);
                SetCandidate(SelectedHorizontal.Name, wkt);
            }
            else if (SelectedVertical is not null)
            {
                var wkt = CrsCatalog.GetCompoundWkt(SelectedHorizontal.Code, SelectedVertical.Code);
                SetCandidate($"{SelectedHorizontal.Name} + {SelectedVertical.Name}", wkt);
            }
            else
            {
                ClearCandidate();
            }
        }
        catch (Exception ex) { ShowError(ErrorText.GetMessageWithoutSystemPrefix(ex), SelectedHorizontal?.Name); ClearCandidate(); }
    }

    // ---- manual mode ---------------------------------------------------------

    [RelayCommand]
    private void ValidateManual()
    {
        var wkt = (ManualWkt ?? string.Empty).Trim();
        if (wkt.Length == 0) { ClearCandidate(); ShowNameOnly(string.Empty); return; }
        try
        {
            var name = CrsCatalog.GetCrsNameFromWkt(wkt);
            ShowNameOnly(name);
            SetCandidate(name, wkt);
        }
        catch (Exception ex) { ShowError(ErrorText.GetMessageWithoutSystemPrefix(ex)); ClearCandidate(); }
    }

    [RelayCommand]
    private async Task ImportWktFromFileAsync()
    {
        var wkt = await _prjFilePicker.ImportWktFromFileAsync();
        if (wkt is null) return;
        ManualWkt = wkt;
        ValidateManual();
    }

    // ---- favorites mode ------------------------------------------------------

    private void LoadFavorites()
    {
        Favorites.Clear();
        foreach (var f in _favoritesStore.Load()) Favorites.Add(f);
    }

    partial void OnSelectedFavoriteChanged(CrsSelection? value)
    {
        if (value is null) return;
        ShowNameOnly(value.DisplayName);
        SetCandidate(value.DisplayName, value.Wkt);
    }

    [RelayCommand]
    private void RemoveFavorite()
    {
        if (SelectedFavorite is null) return;
        _favoritesStore.Remove(SelectedFavorite.DisplayName);
        LoadFavorites();
        ClearCandidate();
        ShowNameOnly(string.Empty);
    }

    // ---- action bar ----------------------------------------------------------

    [RelayCommand]
    private void CopyWkt()
    {
        if (_candidateWkt.Length == 0) return;
        var data = new DataPackage();
        data.SetText(_candidateWkt);
        Clipboard.SetContent(data);
    }

    [RelayCommand]
    private async Task ExportWktToFileAsync()
    {
        if (_candidateWkt.Length == 0) return;
        var suggestedFileName = new string((_candidateName.Length == 0 ? "crs" : _candidateName)
            .Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
        await _prjFilePicker.ExportWktToFileAsync(_candidateWkt, suggestedFileName);
    }

    [RelayCommand]
    private void SaveFavorite()
    {
        if (_candidateWkt.Length == 0) return;
        _favoritesStore.Add(new CrsSelection(_candidateName, _candidateWkt));
    }

    // ---- confirmation / shared state ----------------------------------------

    // Sets Result to the unknown local system and returns true while IsCrsUnknown is true. Otherwise sets Result to the selected
    // coordinate reference system and returns true when the candidate Well-Known Text (WKT) definition is not empty, or sets
    // Result to null and returns false, so the dialog stays open.
    public bool Confirm()
    {
        // The unknown local system has no category to restore.
        if (IsCrsUnknown)
        {
            var unknownWkt = CrsCatalog.GetUnknownLocalWkt();
            Result = new CrsSelection(CrsCatalog.GetCrsNameFromWkt(unknownWkt), unknownWkt);
            return true;
        }

        if (_candidateWkt.Length == 0) { Result = null; return false; }

        // Record how this selection was made so the picker can be reopened on the same option.
        var pick = _mode switch
        {
            "list" => new CrsPickState(SelectedCategoryIndex, Code: SelectedListItem?.Code, AxisOrderIndex: SelectedAxisOrderIndex),
            "compound" => new CrsPickState(SelectedCategoryIndex,
                              HorizontalCode: SelectedHorizontal?.Code,
                              VerticalCode: IsVerticalCrsUnknown ? null : SelectedVertical?.Code,
                              IsVerticalCrsUnknown: IsVerticalCrsUnknown),
            "manual" => new CrsPickState(SelectedCategoryIndex, ManualWkt: _candidateWkt),
            _ => SelectedFavorite?.PickerState,   // favorites: keep the picker state of the selected favorite
        };

        Result = new CrsSelection(_candidateName, _candidateWkt, pick);
        return true;
    }

    // Restores the category and the choices stored in the PickerState of the supplied selection.
    public void Restore(CrsSelection? current)
    {
        if (current?.PickerState is not { } pick) return;
        if (pick.CategoryIndex < 0 || pick.CategoryIndex >= CategoryDefs.Length) return;

        SelectedCategoryIndex = pick.CategoryIndex;   // switches mode (loads the list / prepares compound)

        switch (CategoryDefs[pick.CategoryIndex].Mode)
        {
            case "list":
                if (pick.Code is int code)
                {
                    var row = _listRows?.FirstOrDefault(r => r.Code == code);
                    if (row is not null)
                    {
                        SelectedListItem = row;                   // selects it in the full list (loads candidate + details)
                        SelectedAxisOrderIndex = pick.AxisOrderIndex;  // reapplies the chosen axis order
                    }
                }
                break;

            case "compound":
                IsVerticalCrsUnknown = pick.IsVerticalCrsUnknown;
                SelectedHorizontal = pick.HorizontalCode is int h
                    ? GetHorizontalRows().FirstOrDefault(r => r.Code == h) : null;
                if (!pick.IsVerticalCrsUnknown && pick.VerticalCode is int v)
                    SelectedVertical = _verticalRows?.FirstOrDefault(r => r.Code == v);
                RecomputeCompound();
                break;

            case "manual":
                ManualWkt = pick.ManualWkt;
                ValidateManual();
                break;
        }
    }

    // Restores the picker on the system that wkt defines: the unknown local system when OffersUnknownCrs is true and the
    // horizontal component defined by wkt is local; the row of a list category, or the horizontal and vertical rows of the
    // compound category, when wkt equals the catalogue WKT of the corresponding EPSG (European Petroleum Survey Group) codes;
    // and the manual category with wkt otherwise.
    // When TrySelectListRow or TrySelectCompoundRows succeeds, confirming without changes returns the trimmed wkt, with its
    // axis order and parameters.
    public void RestoreFromWkt(string wkt)
    {
        wkt = wkt.Trim();
        try
        {
            if (OffersUnknownCrs && CrsCatalog.IsHorizontalComponentLocal(wkt)) { IsCrsUnknown = true; return; }
            if (TrySelectListRow(wkt) || TrySelectCompoundRows(wkt)) return;
        }
        catch { /* when CrsEngine cannot parse wkt, the picker opens the manual category, which shows the validation error */ }

        SelectedCategoryIndex = Array.FindIndex(CategoryDefs, c => c.Mode == "manual");
        ManualWkt = wkt;
        ValidateManual();
    }

    private bool TrySelectListRow(string wkt)
    {
        var code = CrsCatalog.GetEpsgCode(wkt);
        if (code == 0) return false;

        // Index of the axis order item whose catalogue WKT is wkt; GetWktWithAxisOrder returns the same WKT for the three
        // items of a system with fewer than two axes.
        var axisOrderIndex = Array.FindIndex([0, 1, 2],
            axisOrderItemIndex => CrsCatalog.GetWktWithAxisOrder(code, GetAxisOrderOfComboItem(axisOrderItemIndex)) == wkt);
        if (axisOrderIndex < 0) return false;

        var kind = CrsCatalog.GetDetails(code).Kind;
        var categoryIndex = Array.FindIndex(CategoryDefs, c => c.Mode == "list" && c.Kind == kind);
        if (categoryIndex < 0) return false;

        SelectedCategoryIndex = categoryIndex;   // loads _listRows of that kind
        if (_listRows?.FirstOrDefault(r => r.Code == code) is not { } row) return false;
        SelectedListItem = row;
        SelectedAxisOrderIndex = axisOrderIndex;
        return true;
    }

    private bool TrySelectCompoundRows(string wkt)
    {
        var verticalWkt = CrsCatalog.GetVerticalWkt(wkt);
        if (verticalWkt.Length == 0) return false;
        var horizontalCode = CrsCatalog.GetEpsgCode(CrsCatalog.GetHorizontalWkt(wkt));
        var verticalCode = CrsCatalog.GetEpsgCode(verticalWkt);
        if (horizontalCode == 0 || verticalCode == 0) return false;
        if (CrsCatalog.GetCompoundWkt(horizontalCode, verticalCode) != wkt) return false;

        SelectedCategoryIndex = Array.FindIndex(CategoryDefs, c => c.Mode == "compound");   // loads _verticalRows
        var horizontalRow = GetHorizontalRows().FirstOrDefault(r => r.Code == horizontalCode);
        var verticalRow = _verticalRows?.FirstOrDefault(r => r.Code == verticalCode);
        if (horizontalRow is null || verticalRow is null) return false;

        SelectedHorizontal = horizontalRow;
        SelectedVertical = verticalRow;
        return true;
    }
    private void SetCandidate(string name, string wkt)
    {
        _candidateName = name ?? string.Empty;
        _candidateWkt = wkt ?? string.Empty;
        WktPreview = _candidateWkt;
        CanSelect = _candidateWkt.Length > 0;
    }

    private void ClearCandidate()
    {
        _candidateName = string.Empty;
        _candidateWkt = string.Empty;
        WktPreview = string.Empty;
        CanSelect = false;
    }

    private void ShowDetails(CrsDetails d)
    {
        DetailName = string.IsNullOrEmpty(d.Name) ? Texts.Get("DetailNoName") : d.Name;

        var meta = new List<string>();
        if (d.Code != 0) meta.Add($"EPSG:{d.Code}");
        if (!string.IsNullOrEmpty(d.Kind)) meta.Add(d.Kind);
        if (!string.IsNullOrEmpty(d.AreaOfUse)) meta.Add(d.AreaOfUse);
        DetailCodeKindAndAreaText = string.Join("  ·  ", meta);

        var datum = new[] { d.DatumName, d.PrimeMeridianName, d.EllipsoidName }
            .Where(s => !string.IsNullOrEmpty(s));
        DetailDatumMeridianAndEllipsoidText = string.Join("  ·  ", datum);
        HasDetailError = false;
    }

    private void ShowNameOnly(string name)
    {
        DetailName = name.Length > 0 ? name : Texts.Get("DetailNoSelection");
        DetailCodeKindAndAreaText = string.Empty;
        DetailDatumMeridianAndEllipsoidText = string.Empty;
        HasDetailError = false;
    }

    private void ShowError(string message, string? name = null)
    {
        DetailName = string.IsNullOrEmpty(name) ? Texts.Get("DetailError") : name;
        DetailCodeKindAndAreaText = string.Empty;
        DetailDatumMeridianAndEllipsoidText = string.Empty;
        DetailErrorText = message;
        HasDetailError = true;
    }
}

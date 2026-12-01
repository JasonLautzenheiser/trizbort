using Trizbort.Avalonia.Localisation;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Domain.Application;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>
///   Map Settings' Room properties page: the map's room properties and how each is marked on its rooms. They belong to
///   the map (spores only make sense in a game with spores), so a theme doesn't carry them; the theme gives the look the
///   samples are drawn in, the border colour a mark without its own colour takes, and the size of Dark's corner.
///   Lee, 30 Nov 2026.
/// </summary>
public partial class RoomMarksViewModel : ObservableObject
{
    /// <summary>The map's properties being edited, each keyed by its name when the page opened.</summary>
    public List<RoomProperty> Properties { get; private set; } = [];

    /// <summary>The map's look, for drawing the samples.</summary>
    public MapTheme Look { get; private set; } = MapTheme.Capture("This map");

    public void Initialize()
    {
        Look = MapTheme.Capture("This map");
        Properties = Settings.RoomProperties.Select(property =>
        {
            var copy = property.Clone();
            copy.Key = copy.Name;
            return copy;
        }).ToList();
        _selectedPropertyIndex = 0;
        Refresh();
    }

    /// <summary>Makes the list the map's: renamed properties follow on their rooms, deleted ones leave them.</summary>
    public void ApplyTo(Project project) => RoomProperties.UseList(project, Properties);

    private void Refresh() => OnPropertyChanged(string.Empty);

    /// <summary>A sample room for each property, in the map's look.</summary>
    public IReadOnlyList<PropertyTile> PropertyTiles =>
        Properties.Select((p, i) => new PropertyTile(i, p.Clone(), Look, i == SelectedPropertyIndex)).ToList();

    private int _selectedPropertyIndex;

    public int SelectedPropertyIndex
    {
        get => _selectedPropertyIndex;
        set
        {
            _selectedPropertyIndex = Math.Clamp(value, 0, Math.Max(0, Properties.Count - 1));
            PropertyNameError = string.Empty;
            Refresh();
        }
    }

    private RoomProperty? SelectedProperty =>
        SelectedPropertyIndex < Properties.Count ? Properties[SelectedPropertyIndex] : null;

    private void ChangeProperty(Action<RoomProperty> change)
    {
        if (SelectedProperty is not { } property) return;
        change(property);
        Refresh();
    }

    public bool IsDarkProperty => SelectedProperty?.IsDark == true;
    public bool CanRenameProperty => !IsDarkProperty;

    public string PropertyNameError { get; private set; } = string.Empty;
    public bool HasPropertyNameError => PropertyNameError.Length > 0;

    public string PropertyName
    {
        get => SelectedProperty?.Name ?? string.Empty;
        set
        {
            if (SelectedProperty is not { } property || property.IsDark || value == property.Name) return;
            var problem = RoomProperties.NameProblem(value,
                Properties.Where(p => !ReferenceEquals(p, property)).Select(p => p.Name));
            PropertyNameError = problem == null ? string.Empty : Strings.Format(problem);
            if (problem == null) ChangeProperty(p => p.Name = value.Trim());
            else OnPropertyChanged(nameof(PropertyNameError));
            OnPropertyChanged(nameof(HasPropertyNameError));
        }
    }

    public PropertyMark Mark => SelectedProperty?.Mark ?? PropertyMark.Badge;
    public bool IsCornerMark { get => Mark == PropertyMark.Corner; set { if (value) ChangeProperty(p => p.Mark = PropertyMark.Corner); } }
    public bool IsEdgeMark { get => Mark == PropertyMark.EdgeBand; set { if (value) ChangeProperty(p => p.Mark = PropertyMark.EdgeBand); } }
    public bool IsPatternMark { get => Mark == PropertyMark.Pattern; set { if (value) ChangeProperty(p => p.Mark = PropertyMark.Pattern); } }
    public bool IsBadgeMark { get => Mark == PropertyMark.Badge; set { if (value) ChangeProperty(p => p.Mark = PropertyMark.Badge); } }

    /// <summary>Corners matter to corner marks and badges.</summary>
    public bool ShowsCorner => Mark is PropertyMark.Corner or PropertyMark.Badge;

    /// <summary>The chosen property's corner, for the corner picker.</summary>
    public MarkCorner ChosenCorner
    {
        get => SelectedProperty?.Corner ?? MarkCorner.TopRight;
        set => ChangeProperty(p => p.Corner = value);
    }

    private MarkEdge EdgeOf => SelectedProperty?.Edge ?? MarkEdge.Bottom;
    public bool IsTopEdge { get => EdgeOf == MarkEdge.Top; set { if (value) ChangeProperty(p => p.Edge = MarkEdge.Top); } }
    public bool IsBottomEdge { get => EdgeOf == MarkEdge.Bottom; set { if (value) ChangeProperty(p => p.Edge = MarkEdge.Bottom); } }
    public bool IsLeftEdge { get => EdgeOf == MarkEdge.Left; set { if (value) ChangeProperty(p => p.Edge = MarkEdge.Left); } }
    public bool IsRightEdge { get => EdgeOf == MarkEdge.Right; set { if (value) ChangeProperty(p => p.Edge = MarkEdge.Right); } }

    private EdgeBandStyle BandOf => SelectedProperty?.Band ?? EdgeBandStyle.Waves;
    public bool IsWaves { get => BandOf == EdgeBandStyle.Waves; set { if (value) ChangeProperty(p => p.Band = EdgeBandStyle.Waves); } }
    public bool IsSolidBand { get => BandOf == EdgeBandStyle.Solid; set { if (value) ChangeProperty(p => p.Band = EdgeBandStyle.Solid); } }
    public bool IsDottedBand { get => BandOf == EdgeBandStyle.Dotted; set { if (value) ChangeProperty(p => p.Band = EdgeBandStyle.Dotted); } }

    private MarkPattern PatternOf => SelectedProperty?.Pattern ?? MarkPattern.Dots;
    public bool IsDots { get => PatternOf == MarkPattern.Dots; set { if (value) ChangeProperty(p => p.Pattern = MarkPattern.Dots); } }
    public bool IsHatch { get => PatternOf == MarkPattern.Hatch; set { if (value) ChangeProperty(p => p.Pattern = MarkPattern.Hatch); } }
    public bool IsGridPattern { get => PatternOf == MarkPattern.Grid; set { if (value) ChangeProperty(p => p.Pattern = MarkPattern.Grid); } }
    public bool IsStars { get => PatternOf == MarkPattern.Stars; set { if (value) ChangeProperty(p => p.Pattern = MarkPattern.Stars); } }

    public string BadgeText
    {
        get => SelectedProperty?.BadgeText ?? string.Empty;
        set => ChangeProperty(p => p.BadgeText = (value ?? string.Empty).Trim() is { Length: > 0 } text ? text[..Math.Min(2, text.Length)] : "?");
    }

    public bool IsRoundBadge { get => SelectedProperty?.BadgeShape != BadgeShape.Square; set { if (value) ChangeProperty(p => p.BadgeShape = BadgeShape.Circle); } }
    public bool IsSquareBadge { get => SelectedProperty?.BadgeShape == BadgeShape.Square; set { if (value) ChangeProperty(p => p.BadgeShape = BadgeShape.Square); } }

    /// <summary>What −/+ changes for this mark.</summary>
    public string SizeCaption => Mark switch
    {
        PropertyMark.EdgeBand => Strings.Text("mapSettings.markThickness", "Thickness"),
        PropertyMark.Pattern => Strings.Text("mapSettings.markSpacing", "Spacing"),
        _ => Strings.Text("mapSettings.markSize", "Size")
    };

    /// <summary>Dark's corner is the theme's dark corner, sized in Map Theme; every other mark is sized here.</summary>
    public bool IsThemeSized => IsDarkProperty && Mark == PropertyMark.Corner;

    public bool IsSizedHere => !IsThemeSized;

    public string MarkSize => $"{SelectedProperty?.Size ?? 0:0}";

    public void MarkLarger() => ChangeProperty(p => p.Size = Math.Min(40, p.Size + 2));

    public void MarkSmaller() => ChangeProperty(p => p.Size = Math.Max(4, p.Size - 2));

    /// <summary>The mark's colour; none means the theme's border colour.</summary>
    public CoreColor MarkColor
    {
        get => string.IsNullOrWhiteSpace(SelectedProperty?.Color) ? CoreColor.Transparent : SelectedProperty!.ColorOr(CoreColor.Transparent);
        set => ChangeProperty(p => p.Color = value == CoreColor.Transparent || value.A == 0 ? string.Empty : System.Drawing.ColorTranslator.ToHtml(value));
    }

    /// <summary>Adds a property, chosen and ready to name.</summary>
    public void AddProperty()
    {
        var names = Properties.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var stem = Strings.Text("mapSettings.newPropertyName", "New property");
        var name = stem;
        for (var n = 2; names.Contains(name); n++) name = $"{stem} {n}";
        Properties.Add(new RoomProperty
        {
            Name = name, Mark = PropertyMark.Badge, BadgeText = "?", Corner = MarkCorner.TopLeft, Size = 14, Color = "#5B6475"
        });
        SelectedPropertyIndex = Properties.Count - 1;
    }

    /// <summary>Deletes the chosen property (not Dark). Its rooms lose it on OK.</summary>
    public void DeleteProperty()
    {
        if (SelectedProperty is not { IsDark: false }) return;
        var index = SelectedPropertyIndex;
        Properties.RemoveAt(index);
        SelectedPropertyIndex = index - 1;
    }
}

/// <summary>One sample room on the room properties page.</summary>
public sealed record PropertyTile(int Index, RoomProperty Property, MapTheme Look, bool IsChosen);

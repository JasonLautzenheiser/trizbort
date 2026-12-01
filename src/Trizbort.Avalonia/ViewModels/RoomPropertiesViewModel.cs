using Trizbort.Avalonia.Localisation;
using System.Collections.ObjectModel;
using System.Drawing;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Domain.AppSettings;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Editor;
using Trizbort.Setup;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.ViewModels;

public record RoomReferenceItem(int Id, string Name) { public override string ToString() => Name; }

public partial class RoomPropertiesViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _subTitle = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    /// <summary>
    ///     An automapped room's name and description are how automap knows the room when the game shows it again, so
    ///     they're read-only until the user unlocks them (the padlock beside them).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnlocked))]
    private bool _isAutomapLocked;

    public bool IsUnlocked => !IsAutomapLocked;

    public static string LockTip => Strings.Text("roomProperties.lockTip",
        "This room was automapped: automap knows it again by its name and description. Changing them could stop it recognising the room. Click to unlock.");

    public static readonly UiText UnlockQuestion = new("roomProperties.unlock");

    /// <summary>The user has said they want to change the name and description anyway.</summary>
    public void Unlock() => IsAutomapLocked = false;

    partial void OnIsAutomapLockedChanged(bool value)
    {
        foreach (var other in OtherDescriptions) other.CanRemove = !value;
    }

    /// <summary>
    ///     The other ways the game has described the room (the Twopit Room once the beanstalk has grown), that automap
    ///     knows it by too. Shown below the description; removable once the room is unlocked.
    /// </summary>
    public ObservableCollection<OtherDescription> OtherDescriptions { get; } = new();

    public bool HasOtherDescriptions => OtherDescriptions.Count > 0;

    private void LoadOtherDescriptions(Room room)
    {
        OtherDescriptions.Clear();
        foreach (var text in room.Descriptions.Skip(1))
            OtherDescriptions.Add(new OtherDescription(text, Remove) { CanRemove = !IsAutomapLocked });
        OnPropertyChanged(nameof(HasOtherDescriptions));
    }

    private void Remove(OtherDescription other)
    {
        if (IsAutomapLocked) return;
        OtherDescriptions.Remove(other);
        OnPropertyChanged(nameof(HasOtherDescriptions));
    }

    /// <summary>
    ///     Whether automap made the room: it has a description from the game, or a join automap has seen the player
    ///     go along.
    /// </summary>
    public static bool WasAutomapped(Room room) =>
        room.Descriptions.Count > 0 ||
        room.GetConnections().Any(join =>
            !string.IsNullOrWhiteSpace(join.StartTravelled) || !string.IsNullOrWhiteSpace(join.EndTravelled));

    [ObservableProperty]
    private string _objects = string.Empty;

    [ObservableProperty]
    private CompassPoint _objectsPosition = CompassPoint.South;

    [ObservableProperty]
    private bool _useCustomPosition;

    [ObservableProperty]
    private int _customPositionDown;

    [ObservableProperty]
    private int _customPositionRight;

    /// <summary>
    ///   The choices for growing to fit objects inside: as Map Settings says (and what it says), yes, no. Lee, 1 Dec 2026:
    ///   "As the map" didn't say where the map's setting is or what it is.
    /// </summary>
    public IReadOnlyList<string> GrowChoices { get; } = Choices(Settings.ObjectsGrowRooms);

    /// <summary>The choices for columns inside: as Map Settings says (and what it says), yes, no.</summary>
    public IReadOnlyList<string> ColumnsChoices { get; } = Choices(Settings.ObjectsInColumns);

    private static IReadOnlyList<string> Choices(bool mapSays) =>
        [mapSays ? Strings.Text("roomProperties.asMapSettingsYes", "As Map Settings (yes)") : Strings.Text("roomProperties.asMapSettingsNo", "As Map Settings (no)"),
         Strings.Text("roomProperties.yes", "Yes"), Strings.Text("roomProperties.no", "No")];

    /// <summary>Whether this room grows to fit an object list inside it: 0 as the map, 1 yes, 2 no.</summary>
    [ObservableProperty]
    private int _objectsGrowChoice;

    /// <summary>Whether a long object list inside this room goes in columns: 0 as the map, 1 yes, 2 no.</summary>
    [ObservableProperty]
    private int _objectsColumnsChoice;

    private static int ChoiceOf(bool? value) => value switch { true => 1, false => 2, _ => 0 };
    private static bool? ValueOf(int choice) => choice switch { 1 => true, 2 => false, _ => null };

    /// <summary>The object list was put where it is by hand (dragged on the map); otherwise it's automatic.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ObjectListPositionText))]
    private bool _objectListPlaced;

    public string ObjectListPositionText => ObjectListPlaced
        ? Strings.Text("roomProperties.placedByHand", "Placed by hand (drag it on the map to move it).")
        : Strings.Text("roomProperties.placedAutomatically", "Automatic: at the map's default spot, or out of the way of joins and other rooms.");

    /// <summary>Back to automatic (on OK).</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void ResetObjectListPosition()
    {
        ObjectListPlaced = false;
        ObjectsPosition = CompassPoint.South;
        UseCustomPosition = false;
        CustomPositionDown = 0;
        CustomPositionRight = 0;
    }

    [ObservableProperty]
    private bool _isDark;

    /// <summary>The map's room properties other than Dark, each ticked if the room has it.</summary>
    public System.Collections.ObjectModel.ObservableCollection<RoomPropertyChoice> OtherProperties { get; } = [];

    /// <summary>Automap doesn't map from this room (see <see cref="Room.AutomapPause" />).</summary>
    [ObservableProperty]
    private bool _automapPause;

    /// <summary>The room moves, taking the player with it (see <see cref="Room.Moves" />).</summary>
    [ObservableProperty]
    private bool _moves;

    [ObservableProperty]
    private bool _isStartRoom;

    [ObservableProperty]
    private bool _isEndRoom;

    [ObservableProperty]
    private RoomShape _shape = RoomShape.SquareCorners;

    [ObservableProperty]
    private BorderDashStyle _borderStyle = BorderDashStyle.Solid;

    [ObservableProperty]
    private HandDrawnStyle _handDrawnStyle = HandDrawnStyle.MapDefault;

    [ObservableProperty]
    private string _selectedRegion = Region.DefaultRegion;

    /// <summary>The region list's Add New Region... (Lee, 25 Nov 2026).</summary>
    public RegionChoices Regions { get; } = new();

    partial void OnSelectedRegionChanged(string? oldValue, string newValue) =>
        Regions.Handle(newValue, oldValue, AvailableRegions, region => SelectedRegion = region ?? Region.DefaultRegion);

    [ObservableProperty]
    private bool _allCornersEqual = true;

    [ObservableProperty]
    private double _cornerTopLeft = 15.0;

    [ObservableProperty]
    private double _cornerTopRight = 15.0;

    [ObservableProperty]
    private double _cornerBottomRight = 15.0;

    [ObservableProperty]
    private double _cornerBottomLeft = 15.0;

    [ObservableProperty]
    private Color _roomFillColor = Color.Transparent;

    [ObservableProperty]
    private Color _roomBorderColor = Color.Transparent;

    [ObservableProperty]
    private Color _roomNameColor = Color.Transparent;

    [ObservableProperty]
    private Color _roomSubtitleColor = Color.Transparent;

    [ObservableProperty]
    private Color _roomObjectTextColor = Color.Transparent;

    [ObservableProperty]
    private Color _secondFillColor = Color.Transparent;

    [ObservableProperty]
    private string _secondFillLocation = "Bottom";

    [ObservableProperty]
    private RoomReferenceItem? _selectedReferenceRoom;

    /// <summary>
    ///   The room is a copy of another (a reference): everything but its name and place is the other room's, so the
    ///   dialog shows only those, and a note.
    /// </summary>
    public bool IsReferenceRoom => SelectedReferenceRoom is { Id: not -1 };

    public bool IsNotReferenceRoom => !IsReferenceRoom;

    public string ReferenceNote => IsReferenceRoom
        ? $"This room stands for '{SelectedReferenceRoom!.Name}'. Its description, objects, darkness and look are that room's: change them there. " +
          "Right-click this room to go to that room, move its joins onto that room, or make it a room of its own."
        : string.Empty;

    partial void OnSelectedReferenceRoomChanged(RoomReferenceItem? value)
    {
        OnPropertyChanged(nameof(IsReferenceRoom));
        OnPropertyChanged(nameof(IsNotReferenceRoom));
        OnPropertyChanged(nameof(ReferenceNote));
    }

    [ObservableProperty]
    private int _selectedTabIndex;

    private int _roomId = -1;

    /// <summary>Tab indexes of the Room dialog; used for remembering the last tab.</summary>
    public const int TabCount = 4;
    public const int TabRegion = 2;
    public const int TabShapes = 1;

    /// <summary>The Rounded Corners group is only shown when the rounded shape is chosen.</summary>
    public bool ShowCornerRadii => Shape == RoomShape.RoundedCorners;

    partial void OnShapeChanged(RoomShape value)
    {
        OnPropertyChanged(nameof(ShowCornerRadii));
    }

    /// <summary>Returns the validation message for the room name, or null when it is acceptable.</summary>
    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            return Strings.Text("roomProperties.nameEmpty", "The room name can't be empty");
        }

        if (!Name.Any(char.IsLetter))
        {
            return Strings.Text("roomProperties.nameNoLetter", "The room name must contain at least one letter");
        }

        return null;
    }

    /// <summary>Validation message currently shown under the Name field (null/empty when valid).</summary>
    [ObservableProperty]
    private string? _nameError;

    /// <summary>The other room that is already the start room, if any.</summary>
    public Room? FindOtherStartRoom()
    {
        return Project.Current.Elements.OfType<Room>().FirstOrDefault(r => r.IsStartRoom && r.Id != _roomId);
    }

    /// <summary>
    ///   Validates and, when needed, asks whether to take over the start-room flag. Returns true when the dialog
    ///   may close with OK. Answering No unticks only the Start Room flag and returns false (dialog stays open).
    /// </summary>
    public async Task<bool> TryAcceptAsync(IEditorPrompts prompts)
    {
        NameError = Validate();
        if (NameError != null)
        {
            return false;
        }

        if (IsStartRoom)
        {
            var other = FindOtherStartRoom();
            if (other != null)
            {
                var change = await prompts.ConfirmAsync(
                    new UiText("roomProperties.changeStartRoom", other.Name), new UiText("roomProperties.changeStartRoomTitle"));
                if (!change)
                {
                    IsStartRoom = false;
                    return false;
                }
            }
        }

        return true;
    }

    partial void OnNameChanged(string value)
    {
        if (NameError != null)
        {
            NameError = Validate();
        }
    }

    public ObservableCollection<string> AvailableRegions { get; } = [];
    public ObservableCollection<RoomReferenceItem> AvailableReferenceRooms { get; } = [];
    public IReadOnlyList<RoomShape> AvailableShapes { get; } = [
        RoomShape.SquareCorners,
        RoomShape.RoundedCorners,
        RoomShape.Ellipse,
        RoomShape.Octagonal
    ];
    public IReadOnlyList<BorderDashStyle> AvailableBorderStyles { get; } = [
        BorderDashStyle.Solid,
        BorderDashStyle.Dash,
        BorderDashStyle.DashDot,
        BorderDashStyle.DashDotDot,
        BorderDashStyle.Dot,
        BorderDashStyle.None
    ];
    public IReadOnlyList<HandDrawnStyle> AvailableHandDrawnStyles { get; } = [
        HandDrawnStyle.MapDefault,
        HandDrawnStyle.HandDrawn,
        HandDrawnStyle.Straight
    ];
    public IReadOnlyList<CompassPoint> AvailableObjectPositions { get; } = [.. ObjectListPlacement.Sides];
    public IReadOnlyList<string> AvailableSecondFillLocations { get; } = [
        "Bottom",
        "BottomRight",
        "BottomLeft",
        "Left",
        "Right",
        "TopRight",
        "TopLeft",
        "Top"
    ];

    partial void OnAllCornersEqualChanged(bool value)
    {
        if (value)
        {
            CornerTopRight = CornerTopLeft;
            CornerBottomRight = CornerTopLeft;
            CornerBottomLeft = CornerTopLeft;
        }
    }

    partial void OnCornerTopLeftChanged(double value)
    {
        if (AllCornersEqual)
        {
            CornerTopRight = value;
            CornerBottomRight = value;
            CornerBottomLeft = value;
        }
    }

    public void SaveLastTab()
    {
        ApplicationSettingsController.AppSettings.RoomDialogLastTab = SelectedTabIndex;
    }

    public void Initialize(Room room, int? startTab = null)
    {
        _roomId = room.Id;
        SelectedTabIndex = Math.Clamp(startTab ?? ApplicationSettingsController.AppSettings.RoomDialogLastTab, 0, TabCount - 1);
        Name = room.Name ?? string.Empty;
        SubTitle = room.SubTitle ?? string.Empty;
        Description = room.PrimaryDescription ?? string.Empty;
        IsAutomapLocked = WasAutomapped(room);
        LoadOtherDescriptions(room);
        Objects = room.Objects ?? string.Empty;
        ObjectsPosition = room.ObjectsPosition;
        UseCustomPosition = room.ObjectsCustomPosition;
        CustomPositionDown = room.ObjectsCustomPositionDown;
        CustomPositionRight = room.ObjectsCustomPositionRight;
        ObjectListPlaced = room.ObjectsPlaced;
        ObjectsGrowChoice = ChoiceOf(room.ObjectsGrowRoom);
        ObjectsColumnsChoice = ChoiceOf(room.ObjectsInColumns);
        IsDark = room.IsDark;
        OtherProperties.Clear();
        foreach (var property in Settings.RoomProperties.Where(p => !p.IsDark))
            OtherProperties.Add(new RoomPropertyChoice(property.Name, room.HasProperty(property.Name)));
        // a property the room has that the map's list no longer does is kept
        foreach (var name in room.Properties.Where(n => Settings.FindRoomProperty(n) == null))
            OtherProperties.Add(new RoomPropertyChoice(name, true));
        AutomapPause = room.AutomapPause;
        Moves = room.Moves;
        IsStartRoom = room.IsStartRoom;
        IsEndRoom = room.IsEndRoom;
        Shape = room.Shape;
        BorderStyle = room.BorderStyle;
        HandDrawnStyle = room.HandDrawnStyle;
        AllCornersEqual = room.AllCornersEqual;

        if (room.Corners != null)
        {
            CornerTopLeft = room.Corners.TopLeft;
            CornerTopRight = room.Corners.TopRight;
            CornerBottomRight = room.Corners.BottomRight;
            CornerBottomLeft = room.Corners.BottomLeft;
        }

        RoomFillColor = room.RoomFillColor;
        RoomBorderColor = room.RoomBorderColor;
        RoomNameColor = room.RoomNameColor;
        RoomSubtitleColor = room.RoomSubtitleColor;
        RoomObjectTextColor = room.RoomObjectTextColor;
        SecondFillColor = room.SecondFillColor;
        SecondFillLocation = string.IsNullOrEmpty(room.SecondFillLocation) ? "Bottom" : room.SecondFillLocation;

        AvailableRegions.Clear();
        foreach (var reg in Settings.Regions.OrderBy(p => p.RegionName != Region.DefaultRegion).ThenBy(p => p.RegionName))
        {
            AvailableRegions.Add(reg.RegionName);
        }

        SelectedRegion = !string.IsNullOrEmpty(room.Region) && AvailableRegions.Contains(room.Region)
            ? room.Region
            : (AvailableRegions.FirstOrDefault() ?? Region.DefaultRegion);
        Regions.Finish(AvailableRegions);

        AvailableReferenceRooms.Clear();
        AvailableReferenceRooms.Add(new RoomReferenceItem(-1, string.Empty));
        foreach (var r in Project.Current.Elements.OfType<Room>().Where(p => p.Id != room.Id).OrderBy(p => p.Name))
        {
            AvailableReferenceRooms.Add(new RoomReferenceItem(r.Id, r.Name));
        }

        SelectedReferenceRoom = AvailableReferenceRooms.FirstOrDefault(x => x.Id == room.ReferenceRoomId) 
                                ?? AvailableReferenceRooms.First();
    }

    public void ApplyTo(Room room)
    {
        room.Name = Name;
        room.SubTitle = SubTitle;
        // the box edits the room's description; the other ways the game has described it are kept
        room.SetPrimaryDescription(Description);
        room.SetOtherDescriptions(OtherDescriptions.Select(other => other.Text));
        room.Objects = Objects;
        room.ObjectsPosition = ObjectsPosition;
        room.ObjectsCustomPosition = UseCustomPosition;
        room.ObjectsCustomPositionDown = CustomPositionDown;
        room.ObjectsCustomPositionRight = CustomPositionRight;
        // anywhere but the plain default spot is a place of its own
        if (ObjectListPlaced || UseCustomPosition || ObjectsPosition != CompassPoint.South) room.ObjectsPlaced = true;
        else room.ResetObjectListPosition();
        room.ObjectsGrowRoom = ValueOf(ObjectsGrowChoice);
        room.ObjectsInColumns = ValueOf(ObjectsColumnsChoice);
        room.IsDark = IsDark;
        room.Properties = OtherProperties.Where(p => p.IsChecked).Select(p => p.Name).ToList();
        room.AutomapPause = AutomapPause;
        room.Moves = Moves;
        room.IsStartRoom = IsStartRoom;
        room.IsEndRoom = IsEndRoom;
        room.Shape = Shape;
        room.BorderStyle = BorderStyle;
        room.HandDrawnStyle = HandDrawnStyle;
        if (SelectedRegion != Trizbort.Editor.NewRegionChoice.Chosen) room.Region = SelectedRegion;
        room.AllCornersEqual = AllCornersEqual;

        room.Corners = new CornerRadii
        {
            TopLeft = CornerTopLeft,
            TopRight = AllCornersEqual ? CornerTopLeft : CornerTopRight,
            BottomRight = AllCornersEqual ? CornerTopLeft : CornerBottomRight,
            BottomLeft = AllCornersEqual ? CornerTopLeft : CornerBottomLeft
        };

        room.RoomFillColor = RoomFillColor;
        room.RoomBorderColor = RoomBorderColor;
        room.RoomNameColor = RoomNameColor;
        room.RoomSubtitleColor = RoomSubtitleColor;
        room.RoomObjectTextColor = RoomObjectTextColor;
        room.SecondFillColor = SecondFillColor;
        room.SecondFillLocation = SecondFillLocation;

        if (SelectedReferenceRoom != null && SelectedReferenceRoom.Id != -1)
        {
            room.ReferenceRoomId = SelectedReferenceRoom.Id;
        }
        else
        {
            room.ReferenceRoomId = -1;
        }
    }
}

/// <summary>Another way the game has described a room, as the room dialog lists it.</summary>
public sealed partial class OtherDescription : ObservableObject
{
    private readonly Action<OtherDescription> _remove;

    public OtherDescription(string text, Action<OtherDescription> remove)
    {
        Text = text;
        _remove = remove;
    }

    public string Text { get; }

    /// <summary>Only once the room is unlocked: automap knows the room by it.</summary>
    [ObservableProperty]
    private bool _canRemove;

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Remove() => _remove(this);
}

/// <summary>One of the map's room properties, ticked or not, in the room's dialog.</summary>
public sealed partial class RoomPropertyChoice : ObservableObject
{
    public RoomPropertyChoice(string name, bool isChecked)
    {
        Name = name;
        _isChecked = isChecked;
    }

    public string Name { get; }

    [ObservableProperty]
    private bool _isChecked;
}

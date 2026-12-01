using System;
using System.Collections.Generic;
using System.Linq;
using Trizbort.Domain.AppSettings;
using Trizbort.Domain.Enums;
using Trizbort.Editor.Input;

namespace Trizbort.Editor.Commands;

public sealed partial class CommandCatalogue
{
  private static IReadOnlyList<DynamicMenuItem> RegionMenuItems(EditorSession session)
  {
    var current = session.PrimaryRoom?.Region;
    if (string.IsNullOrEmpty(current)) current = Trizbort.Domain.Misc.Region.DefaultRegion;
    var items = session.RegionNames()
      .Select(name => new DynamicMenuItem
      {
        // No Region is named by the app; a region's own name is the user's
        Text = string.IsNullOrEmpty(name) || name == Trizbort.Domain.Misc.Region.DefaultRegion
          ? new UiText("region.none")
          : UiText.Plain(name),
        IsChecked = string.Equals(name, current, StringComparison.OrdinalIgnoreCase),
        Execute = s => s.SetSelectedRoomsRegion(name)
      })
      .ToList();
    // Lee, 24 Nov 2026: make a region for the selected rooms from here
    items.Add(new DynamicMenuItem
    {
      Text = new UiText("region.addNew"),
      IsCheckable = false,
      SeparatorBefore = true,
      ExecuteAsync = s => s.AddRegionForSelectedRoomsAsync()
    });
    return items;
  }

  /// <summary>Regions, port adjust, z-order, validation toggles and Toggle Text (tickets 024, 033, 035, 036, 054).</summary>
  private static void RegisterMoreCommands(CommandCatalogue catalogue)
  {
    var primary = ModifierKeys.Primary;
    var none = ModifierKeys.None;

    // Regions (024). The context menu has a Set Region submenu listing the regions, the current one ticked.
    catalogue.Register(new EditorCommand
    {
      Id = "room.changeRegion",
      MenuPath = "edit/rooms",
      Group = "5-region",
      Scope = CommandScope.Canvas,
      Gestures = new[] { new KeyGesture(InputKey.F2, ModifierKeys.Shift) },
      CanExecuteFunc = s => s.Selection.Rooms.Any(),
      ExecuteAsyncFunc = s => s.ChangeRegionAsync()
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.setRegion",
      Hidden = true, // context menu only
      ContextOrder = 70, ContextGroup = "7-region",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Rooms.Any(),
      DynamicChildren = RegionMenuItems
    });

    // Ports (033).
    catalogue.Register(new EditorCommand
    {
      Id = "room.adjustPorts",
      MenuPath = "edit/rooms",
      Group = "6-ports",
      Scope = CommandScope.Canvas,
      Gestures = new[] { new KeyGesture(InputKey.OemSemicolon, none), new KeyGesture(InputKey.Oem5, none) },
      CanExecuteFunc = s => s.SelectedRooms.Count == 1,
      ExecuteAsyncFunc = s => Run(() => s.AdjustPorts())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.cyclePortDetail",
      MenuPath = "edit/rooms",
      Group = "6-ports",
      Gestures = new[] { new KeyGesture(InputKey.OemSemicolon, primary), new KeyGesture(InputKey.Oem5, primary) },
      CanExecuteFunc = s => s.SelectedRooms.Count == 1,
      ExecuteAsyncFunc = s => Run(() => s.CyclePortDetail())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "room.deleteAllConnections",
      MenuPath = "edit/rooms",
      Group = "6-ports",
      Scope = CommandScope.Canvas,
      Gestures = new[] { new KeyGesture(InputKey.Delete, ModifierKeys.Alt) },
      CanExecuteFunc = s => s.SelectedRooms.Count == 1,
      ExecuteAsyncFunc = s => Run(() => s.DeleteAllConnectionsOfRoom())
    });

    // Z-order (035).
    catalogue.Register(new EditorCommand
    {
      Id = "element.sendToBack",
      ContextOrder = 71, ContextGroup = "7-arrange",
      MenuPath = "edit/arrange",
      Group = "1-zorder",
      ContextTargets = ContextTargets.Room | ContextTargets.Label | ContextTargets.Background,
      CanExecuteFunc = s => s.HasRoomOrLabelSelected,
      ExecuteAsyncFunc = s => Run(() => s.SendSelectionToBack())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "element.bringToFront",
      ContextOrder = 72, ContextGroup = "7-arrange",
      MenuPath = "edit/arrange",
      Group = "1-zorder",
      ContextTargets = ContextTargets.Room | ContextTargets.Label | ContextTargets.Background,
      CanExecuteFunc = s => s.HasRoomOrLabelSelected,
      ExecuteAsyncFunc = s => Run(() => s.BringSelectionToFront())
    });

    // Validation toggles (036).
    RegisterValidation(catalogue, "project.validate.uniqueNames", ValidationFlag.UniqueNames);
    RegisterValidation(catalogue, "project.validate.description", ValidationFlag.Description);
    RegisterValidation(catalogue, "project.validate.subtitle", ValidationFlag.Subtitle);
    RegisterValidation(catalogue, "project.validate.noDangling", ValidationFlag.NoDangling);

    // Toggle Text (054).
    catalogue.Register(new EditorCommand
    {
      Id = "view.toggleText",
      MenuPath = "view",
      Group = "9-debug",
      Gestures = new[] { new KeyGesture(InputKey.F4, primary) },
      IsCheckedFunc = s => ApplicationSettingsController.AppSettings.DebugDisableTextRendering,
      ExecuteAsyncFunc = s => Run(() => s.ToggleTextRendering())
    });
  }

  private static void RegisterValidation(CommandCatalogue catalogue, string id, ValidationFlag flag)
  {
    catalogue.Register(new EditorCommand
    {
      Id = id,
      MenuPath = "edit/validation",
      Group = "1-validation",
      IsCheckedFunc = s => s.IsValidationEnabled(flag),
      ExecuteAsyncFunc = s => Run(() => s.ToggleValidation(flag))
    });
  }
}

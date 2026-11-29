using System.Linq;
using Trizbort.Domain.Enums;
using Trizbort.Editor.Input;

namespace Trizbort.Editor.Commands;

public sealed partial class CommandCatalogue
{
  /// <summary>
  ///   Applies the macOS gesture variants of shortcut-map.md section 4 to the commands registered by
  ///   <see cref="CreateDefault" />. Idempotent. Debug and export commands choose their macOS gestures themselves.
  /// </summary>
  public static void ApplyMacVariants(CommandCatalogue catalogue)
  {
    // Cmd+Y is History in many macOS apps: Redo is Cmd+Shift+Z only.
    SetGestures(catalogue, "edit.redo", new KeyGesture(InputKey.Z, ModifierKeys.Primary | ModifierKeys.Shift));
    // Cmd+H hides the app.
    SetGestures(catalogue, "room.shape.square", new KeyGesture(InputKey.H, ModifierKeys.Control));
    // Cmd+F5 toggles VoiceOver.
    SetGestures(catalogue, "room.setStart", new KeyGesture(InputKey.F5, ModifierKeys.Primary | ModifierKeys.Shift));
    // Cmd+I is Get Info (as in the Finder); Option+Return still works too.
    SetGestures(catalogue, "edit.properties", new KeyGesture(InputKey.I, ModifierKeys.Primary),
      new KeyGesture(InputKey.Enter, ModifierKeys.Alt));
    // Cmd+9 is Zoom to Fit (as in Preview), and a Mac laptop has no Home key.
    SetGestures(catalogue, "view.fitToMap", new KeyGesture(InputKey.D9, ModifierKeys.Primary),
      new KeyGesture(InputKey.Home, ModifierKeys.Primary));
  }

  /// <summary>
  ///   Linux: Ctrl+Shift with A to F or 0 to 9 types special characters (the Unicode entry keys), so those
  ///   commands have other keys or none (Lee, 29 Nov 2026).
  /// </summary>
  public static void ApplyLinuxVariants(CommandCatalogue catalogue)
  {
    SetGestures(catalogue, "select.regions", new KeyGesture(InputKey.R, ModifierKeys.Primary | ModifierKeys.Alt));
    // (Inform 6 and 7 source files lose Ctrl+Shift+6 and 7: see ExportCommands.Register)
  }

  private static void SetGestures(CommandCatalogue catalogue, string id, params KeyGesture[] gestures)
  {
    var command = catalogue.Find(id);
    if (command == null) return;
    var updated = command with { Gestures = gestures.ToList() };
    var index = catalogue._commands.IndexOf(command);
    catalogue._commands[index] = updated;
    catalogue._byId[id] = updated;
  }
}

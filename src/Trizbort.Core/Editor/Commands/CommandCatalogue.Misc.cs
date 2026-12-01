using Trizbort.Domain.Enums;
using Trizbort.Editor.Input;

namespace Trizbort.Editor.Commands;

public sealed partial class CommandCatalogue
{
  /// <summary>Copy colour, duplicate and backup (tickets 041, 042, 043).</summary>
  private static void RegisterMiscCommands(CommandCatalogue catalogue)
  {
    var primary = ModifierKeys.Primary;

    catalogue.Register(new EditorCommand
    {
      Id = "edit.copyColor",
      MenuPath = "edit",
      Group = "2-clipboard",
      Gestures = new[] { new KeyGesture(InputKey.C, primary | ModifierKeys.Alt) },
      ContextTargets = ContextTargets.Room,
      ContextOrder = 23, ContextGroup = "2-clipboard",
      CanExecuteFunc = s => s.HasSingleSelectedRoom,
      ExecuteAsyncFunc = s => s.CopyColorAsync()
    });
    catalogue.Register(new EditorCommand
    {
      Id = "edit.copyRoomLink",
      MenuPath = "edit",
      Group = "2-clipboard",
      ContextTargets = ContextTargets.Room,
      ContextOrder = 24, ContextGroup = "2-clipboard",
      CanExecuteFunc = s => s.HasSingleSelectedRoom,
      // [[Giant Room]], or [[Maze#42]] for one of several rooms with a name: to paste into a Markdown label
      ExecuteAsyncFunc = s => Run(() =>
      {
        if (s.SelectedRooms.Count == 1)
          Trizbort.Domain.Controllers.CopyController.SetClipboardTextHandler?.Invoke(
            Trizbort.Domain.Misc.LabelMarkdown.RoomLink(s.Project, s.SelectedRooms[0]));
      })
    });
    catalogue.Register(new EditorCommand
    {
      Id = "edit.duplicate",
      MenuPath = "edit",
      Group = "2-clipboard",
      // Matched exactly: bare D is connection label Down (Canvas scope).
      Gestures = new[] { new KeyGesture(InputKey.D, primary) },
      CanExecuteFunc = s => s.CanDuplicate,
      ExecuteAsyncFunc = s => Run(() => s.DuplicateSelected())
    });
    catalogue.Register(new EditorCommand
    {
      Id = "file.backup",
      MenuPath = "file",
      Group = "1-d-backup",
      Gestures = new[] { new KeyGesture(InputKey.B, primary) },
      CanExecuteFunc = s => s.CanBackup,
      ExecuteAsyncFunc = s => s.BackupProjectAsync()
    });
    catalogue.Register(new EditorCommand
    {
      Id = "project.restoreDefaultSettings",
      MenuPath = "edit",
      Group = "4-settings",
      ExecuteAsyncFunc = s => s.RestoreDefaultMapSettingsAsync()
    });
  }
}

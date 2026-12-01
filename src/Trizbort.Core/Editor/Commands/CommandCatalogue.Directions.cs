using Trizbort.Domain.Elements;

namespace Trizbort.Editor.Commands;

public sealed partial class CommandCatalogue
{
  /// <summary>
  ///   Directions (satnav): Navigate to Here and Navigate from Here on a room's right-click menu (and the Project
  ///   menu, for the selected room), and showing the directions panel.
  /// </summary>
  private static void RegisterDirectionsCommands(CommandCatalogue catalogue)
  {
    catalogue.Register(new EditorCommand
    {
      Id = "directions.to",
      ContextTitleKey = "command.directions.to.context",
      MenuPath = "project/directions",
      Group = "1-directions",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Count == 1 && s.PrimaryRoom != null,
      // from where automap has the player, when it knows; otherwise from the room chosen with Navigate from Here
      ExecuteAsyncFunc = s => Run(() =>
        s.Directions.NavigateTo(s.PrimaryRoom, s.Automap.IsRunning ? s.Automap.CurrentRoom : null))
    });
    catalogue.Register(new EditorCommand
    {
      Id = "directions.from",
      ContextTitleKey = "command.directions.from.context",
      MenuPath = "project/directions",
      Group = "1-directions",
      ContextTargets = ContextTargets.Room,
      CanExecuteFunc = s => s.Selection.Count == 1 && s.PrimaryRoom != null,
      ExecuteAsyncFunc = s => Run(() => s.Directions.NavigateFrom(s.PrimaryRoom))
    });
    catalogue.Register(new EditorCommand
    {
      Id = "directions.show",
      MenuPath = "project/directions",
      Group = "2-panel",
      IsCheckedFunc = s => s.Directions.IsOpen,
      ExecuteAsyncFunc = s => Run(() =>
      {
        if (s.Directions.IsOpen) s.Directions.Close();
        else s.Directions.Open();
      })
    });
  }
}

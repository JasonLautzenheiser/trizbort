using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Trizbort.Editor.Commands;

/// <summary>
///   One user-invokable editor action. Menus, toolbar, context menus and key bindings are all generated from
///   these definitions.
/// </summary>
public sealed record EditorCommand
{
  public string Id { get; init; }

  private readonly string _titleKey;

  /// <summary>
  ///   The key of the command's title in the app's language (lang/en-GB.json): "command.&lt;id&gt;" unless set. A title
  ///   that differs by platform has a key for each ("command.file.exit.quit" is Quit, off Windows). Core has no
  ///   displayable text: the app looks the title up (Lee, 29 Nov 2026).
  /// </summary>
  public string TitleKey
  {
    get => _titleKey ?? "command." + Id;
    init => _titleKey = value;
  }

  /// <summary>
  ///   The key of the title on a right-click menu, when it needs more than the menu bar's (which has its submenu to
  ///   say what it's about): "Automap: I'm Here" for Project > Automap > I'm Here. Null to use the title.
  /// </summary>
  public string ContextTitleKey { get; init; }

  /// <summary>
  ///   Slash-separated menu location, by menu id, e.g. <c>edit/rooms/swap</c> (the app names each menu from
  ///   "menu.edit.rooms.swap"). Null for hidden (key-only) commands.
  /// </summary>
  public string MenuPath { get; init; }

  /// <summary>Separator group inside the menu; commands are ordered by group, then registration order.</summary>
  public string Group { get; init; }

  public IReadOnlyList<KeyGesture> Gestures { get; init; } = Array.Empty<KeyGesture>();

  public CommandScope Scope { get; init; } = CommandScope.Window;

  public ContextTargets ContextTargets { get; init; } = ContextTargets.None;

  public bool ShowInToolbar { get; init; }

  public string IconKey { get; init; }

  public bool Hidden { get; init; }

  /// <summary>
  ///   The gesture is shown next to the menu item but no key binding is generated (the OS handles it, e.g. Alt+F4).
  /// </summary>
  public bool GestureDisplayOnly { get; init; }

  /// <summary>Toolbar position (ascending). Only used when <see cref="ShowInToolbar" /> is set.</summary>
  public int ToolbarOrder { get; init; }

  /// <summary>A separator is drawn in the toolbar whenever this changes between neighbouring buttons.</summary>
  public string ToolbarGroup { get; init; }

  /// <summary>Position in the canvas context menu (ascending, then registration order).</summary>
  public int ContextOrder { get; init; }

  /// <summary>A separator is drawn in the context menu whenever this changes between neighbouring items.</summary>
  public string ContextGroup { get; init; }

  /// <summary>
  ///   The id of the right-click menu's submenu the command is in ("shape", named from "contextMenu.shape"), placed where its first command would be; null at
  ///   the top. (On empty map, where the menu is short, there are no submenus.)
  /// </summary>
  public string ContextSubmenu { get; init; }

  public Func<EditorSession, bool> CanExecuteFunc { get; init; }

  public Func<EditorSession, bool> IsCheckedFunc { get; init; }

  /// <summary>A title that changes with the map ("_Undo Move"): its key and values, worked out as the menu opens.</summary>
  public Func<EditorSession, UiText> DynamicTitle { get; init; }

  public Func<EditorSession, Task> ExecuteAsyncFunc { get; init; }

  /// <summary>
  ///   When set, the command is a submenu whose items are computed each time the menu is shown (for example the
  ///   regions). The command itself then has no action; <see cref="CanExecuteFunc" /> decides whether the submenu is enabled.
  /// </summary>
  public Func<EditorSession, IReadOnlyList<DynamicMenuItem>> DynamicChildren { get; init; }

  public bool CanExecute(EditorSession session)
  {
    return (ExecuteAsyncFunc != null || DynamicChildren != null) && (CanExecuteFunc == null || CanExecuteFunc(session));
  }

  /// <summary>Null when the command is not a toggle.</summary>
  public bool? IsChecked(EditorSession session)
  {
    return IsCheckedFunc == null ? null : IsCheckedFunc(session);
  }

  /// <summary>The title to show now: <see cref="DynamicTitle" />'s, else the one at <see cref="TitleKey" />.</summary>
  public UiText TitleFor(EditorSession session)
  {
    return DynamicTitle == null ? new UiText(TitleKey) : DynamicTitle(session);
  }

  public Task ExecuteAsync(EditorSession session)
  {
    return ExecuteAsyncFunc == null ? Task.CompletedTask : ExecuteAsyncFunc(session);
  }
}

/// <summary>One item of a dynamic submenu (see <see cref="EditorCommand.DynamicChildren" />).</summary>
public sealed class DynamicMenuItem
{
  /// <summary>What it says: a key, or the user's own words (a region's name); the menu escapes any mnemonic characters.</summary>
  public UiText Text { get; set; }

  public bool IsChecked { get; set; }

  public bool IsEnabled { get; set; } = true;

  public Action<EditorSession> Execute { get; set; }

  /// <summary>Run instead of <see cref="Execute" /> when set: for an item that opens a dialog.</summary>
  public Func<EditorSession, System.Threading.Tasks.Task> ExecuteAsync { get; set; }

  /// <summary>False for an action (Add New Region...) rather than one of a set of choices.</summary>
  public bool IsCheckable { get; set; } = true;

  /// <summary>Draw a separator above this item.</summary>
  public bool SeparatorBefore { get; set; }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Trizbort.Automap;
using Trizbort.Domain.Elements;

namespace Trizbort.Editor;

/// <summary>
///   Questions the editor core may need to ask the user. UI hosts provide an interactive implementation;
///   headless callers use <see cref="NonInteractiveEditorPrompts" />.
/// </summary>
public interface IEditorPrompts
{
  /// <summary>
  ///   A way already seen leading to <paramref name="existing" /> now leads to <paramref name="newRoomName" />. Both are
  ///   real, so the default keeps both, the new room beside the old (<see cref="AutomapSameDirectionResult.SamePlace" />).
  ///   The app asks (<see cref="ChooseSameWayAsync" />): both are right, the room left moves
  ///   (<see cref="AutomapSameDirectionResult.Moves" />), or it was another room with its name
  ///   (<see cref="AutomapSameDirectionResult.DifferentRoom" />). Tests may answer otherwise.
  /// </summary>
  Task<AutomapSameDirectionResult> ChooseSameDirectionAsync(
    Room existing,
    string newRoomName,
    CancellationToken token = default)
  {
    return Task.FromResult(AutomapSameDirectionResult.SamePlace);
  }

  /// <summary>
  ///   As <see cref="ChooseSameDirectionAsync(Room, string, CancellationToken)" />, knowing the room the player left
  ///   (<paramref name="from" />).
  /// </summary>
  Task<AutomapSameDirectionResult> ChooseSameDirectionAsync(
    Room from,
    Room existing,
    string newRoomName,
    CancellationToken token = default)
  {
    return ChooseSameDirectionAsync(existing, newRoomName, token);
  }

  /// <summary>
  ///   As <see cref="ChooseSameDirectionAsync(Room, Room, string, CancellationToken)" />, knowing the way the player went
  ///   (<paramref name="way" />: "east", or a command such as "enter closet") as well: what automap asks.
  /// </summary>
  Task<AutomapSameDirectionResult> ChooseSameWayAsync(
    Room from,
    UiText way,
    Room existing,
    string newRoomName,
    CancellationToken token = default)
  {
    return ChooseSameDirectionAsync(from, existing, newRoomName, token);
  }

  Task<RoomDisambiguation> DisambiguateRoomAsync(
    string transcriptLine,
    string roomDescription,
    IReadOnlyList<Room> candidates,
    CancellationToken token = default);

  /// <summary>
  ///   Shows an informational or error message and completes when the user dismisses it. Default implementation
  ///   shows nothing so existing implementers keep compiling.
  /// </summary>
  Task ShowMessageAsync(UiText title, UiText message, CancellationToken token = default)
  {
    return Task.CompletedTask;
  }

  /// <summary>
  ///   Asks a yes/no question. Default implementation answers "no" so existing implementers keep compiling.
  /// </summary>
  Task<bool> ConfirmAsync(UiText message, UiText title, CancellationToken token = default)
  {
    return Task.FromResult(false);
  }

  /// <summary>
  ///   Edits what several rooms share (darkness, shape, lines, region, colours), applying only what's changed to each.
  ///   Returns true when accepted. Lee, 24 Nov 2026.
  /// </summary>
  Task<bool> EditRoomsAsync(IReadOnlyList<Room> rooms, CancellationToken token = default)
  {
    return Task.FromResult(false);
  }

  /// <summary>
  ///   Opens the properties dialog for a freshly added element. Returns true when the user accepted. Default
  ///   implementation does nothing so existing implementers keep compiling.
  /// </summary>
  Task<bool> EditElementAsync(Element element, CancellationToken token = default)
  {
    return Task.FromResult(false);
  }

  /// <summary>
  ///   Asks the user to pick a region. Returns the chosen region name, or null when cancelled. Default
  ///   implementation cancels so existing implementers keep compiling.
  /// </summary>
  Task<string> ChooseRegionAsync(IReadOnlyList<string> regions, string current, CancellationToken token = default)
  {
    return Task.FromResult<string>(null);
  }

  /// <summary>
  ///   Opens Map Settings at the Regions tab with a new region, for the selected rooms. Returns null when cancelled;
  ///   otherwise the new region's name (null if it was deleted again) and the edit that applies the settings.
  /// </summary>
  Task<NewRegionChoice> AddRegionAsync(CancellationToken token = default)
  {
    return Task.FromResult<NewRegionChoice>(null);
  }

  /// <summary>
  ///   Quick Find: asks for the text to search for, offering <paramref name="suggestions" /> for completion. Returns
  ///   the entered text, or null when cancelled. Default implementation cancels.
  /// </summary>
  Task<string> QuickFindAsync(IReadOnlyList<string> suggestions, CancellationToken token = default)
  {
    return Task.FromResult<string>(null);
  }

  /// <summary>
  ///   Asks for a web address (Open Map from Web). The dialog validates that it is an http or https URL. Returns the
  ///   entered text, or null when cancelled. Default implementation cancels.
  /// </summary>
  Task<string> PromptUrlAsync(UiText title, UiText label, CancellationToken token = default)
  {
    return Task.FromResult<string>(null);
  }

  /// <summary>Shows a read-only text report in a window. Default implementation does nothing.</summary>
  Task ShowTextReportAsync(UiText title, string text, CancellationToken token = default)
  {
    return Task.CompletedTask;
  }

  /// <summary>
  ///   Asks where to save a file. <paramref name="suggestedPath" /> is a full path whose folder and file name are
  ///   offered. Returns the chosen path, or null when cancelled. Default implementation cancels.
  /// </summary>
  Task<string> PickSaveFileAsync(UiText title, string suggestedPath, string extension, CancellationToken token = default)
  {
    return Task.FromResult<string>(null);
  }

  /// <summary>Shows an informational message. Default implementation does nothing.</summary>
  Task MessageAsync(UiText message, UiText title, CancellationToken token = default)
  {
    return Task.CompletedTask;
  }

  /// <summary>
  ///   Tidy Map: asks which rooms to tidy (the whole map, or the <paramref name="selectedRooms" /> selected ones when
  ///   there's more than one) and which way. Returns the choice, or null when cancelled. Default implementation takes
  ///   <paramref name="suggested" /> without asking.
  /// </summary>
  Task<TidyChoice?> ChooseTidyAsync(TidyChoice suggested, int selectedRooms, CancellationToken token = default)
  {
    return Task.FromResult<TidyChoice?>(suggested);
  }

  /// <summary>
  ///   Runs <paramref name="work" /> off the UI thread, showing <paramref name="message" /> and a progress bar
  ///   (<paramref name="expectedMs" /> is about how long it takes at most) with a Cancel button that cancels its
  ///   token. Returns what the work returned, or default when cancelled. Default implementation just runs it.
  /// </summary>
  Task<T> RunWithProgressAsync<T>(
    UiText title, UiText message, int expectedMs, Func<CancellationToken, T> work, CancellationToken token = default)
  {
    return Task.FromResult(work(token));
  }

  /// <summary>
  ///   Opens a link in the default browser. Returns false when it could not be opened. Default implementation
  ///   returns false.
  /// </summary>
  /// <summary>
  ///   Split Room: which of <paramref name="room" />'s joins go to the new room (<paramref name="ticked" /> to start
  ///   with), and, while automapping, which room the player is in (<paramref name="where" /> to start with; null
  ///   doesn't ask). Null for cancel. Without a UI, takes the suggestion.
  /// </summary>
  Task<RoomSplitChoice> ChooseRoomSplitAsync(Room room, string newName, IReadOnlyList<Connection> joins,
    IReadOnlyCollection<Connection> ticked, RoomSplitWhere? where, CancellationToken token = default) =>
    Task.FromResult(new RoomSplitChoice(ticked?.ToList() ?? new List<Connection>(), where ?? RoomSplitWhere.Neither));

  /// <summary>
  ///   Move to a New Area (or bringing a room across a split join): which of the <paramref name="branches" /> of the
  ///   map hanging off <paramref name="moving" /> go along too. <paramref name="title" /> says what's being done
  ///   ("Move 'Foyer' to a New Area"). Null for cancel. Without a UI, takes them all.
  /// </summary>
  Task<IReadOnlyList<AreaBranch>> ChooseAreaBranchesAsync(UiText title, IReadOnlyList<Room> moving,
    IReadOnlyList<AreaBranch> branches, CancellationToken token = default) =>
    Task.FromResult(branches);

  /// <summary>
  ///   A room that moves (<paramref name="room" />) has turned up somewhere new: you came out in
  ///   <paramref name="comeOutIn" />. Which of the commands <paramref name="done" /> in it moved it
  ///   (<paramref name="suggested" /> to start with; -1 for "nothing I did"), something else, or nothing the player did.
  ///   Null for cancel (don't say). Without a UI, takes the suggestion.
  /// </summary>
  Task<WhatMovedItChoice> ChooseWhatMovedItAsync(Room room, string comeOutIn, IReadOnlyList<DoneInRoom> done,
    int suggested, CancellationToken token = default) =>
    Task.FromResult(suggested >= 0 && suggested < done.Count
      ? new WhatMovedItChoice(done[suggested].Label)
      : WhatMovedItChoice.Itself);

  Task<bool> OpenUriAsync(string uri, CancellationToken token = default)
  {
    return Task.FromResult(false);
  }
}

/// <summary>
///   The answer to "which room does the transcript mean?": a room (<see cref="Chosen" />), a new room
///   (<see cref="NewRoom" />), or neither (<see cref="Skip" />: map nothing for it). <see cref="AutoChooseRest" />: don't
///   ask again while automapping, guess instead.
/// </summary>
public readonly record struct RoomDisambiguation(Room Chosen, bool NewRoom, bool AutoChooseRest, bool Skip = false)
{
  public static RoomDisambiguation Choose(Room r) => new(r, false, false);
  public static RoomDisambiguation CreateNew() => new(null, true, false);
  public static RoomDisambiguation ChooseFirstAndStopAsking(Room first) => new(first, false, true);

  /// <summary>Cancelled: map nothing for this heading.</summary>
  public static RoomDisambiguation Nothing() => new(null, false, false, true);
}

/// <summary>A region made in Map Settings for the selected rooms (<see cref="IEditorPrompts.AddRegionAsync" />).</summary>
public sealed record NewRegionChoice(string Name, System.Action ApplySettings)
{
  /// <summary>What <see cref="IEditorPrompts.ChooseRegionAsync" /> returns for its New Region... button.</summary>
  public const string Chosen = "\u0001new region";
}

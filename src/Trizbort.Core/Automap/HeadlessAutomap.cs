using System;
using System.IO;
using System.Threading.Tasks;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Editor;

namespace Trizbort.Automap;

/// <summary>The outcome of a headless automap run: Error is null on success.</summary>
public sealed record HeadlessAutomapResult(string Transcript, UiText Error, Exception Failure = null)
{
  public bool Succeeded => Error == null;

  /// <summary>At the end, the room the player is in when it isn't on the map (the question about it was cancelled).</summary>
  public string RoomNotOnMap { get; init; }

  /// <summary>The room automap thought the player was in at the end (automap doesn't select it).</summary>
  public Room CurrentRoom { get; init; }
}

/// <summary>
///   Runs the automap engine over a whole transcript with no UI (the <c>--automap</c> command-line flag, ticket 107).
///   Questions are answered by the supplied prompts (use <see cref="NonInteractiveEditorPrompts" /> for the legacy
///   defaults: keep room 1, first match).
/// </summary>
public static class HeadlessAutomap
{
  /// <summary>
  ///   Maps <paramref name="transcriptPath" /> into <paramref name="project" /> and returns when the transcript has been
  ///   read to its end. Marks the project as not dirty afterwards, as the legacy command line did, so that exiting does
  ///   not ask about unsaved changes. Never throws for automap failures.
  /// </summary>
  /// <param name="repeatableLayout">
  ///   True (the default) for the same map every time from the same transcript, as tests need; false to lay the map
  ///   out as the app does, with a faster search that may differ from run to run.
  /// </param>
  public static async Task<HeadlessAutomapResult> RunAsync(
    Project project, string transcriptPath, AutomapSettings settings, IEditorPrompts prompts,
    bool repeatableLayout = true)
  {
    if (project == null) throw new ArgumentNullException(nameof(project));
    if (string.IsNullOrWhiteSpace(transcriptPath))
      return new HeadlessAutomapResult(transcriptPath, new UiText("cli.noTranscript"));
    if (!File.Exists(transcriptPath))
      return new HeadlessAutomapResult(transcriptPath, new UiText("cli.transcriptNotFound", transcriptPath));

    UiText error = null;
    Exception failure = null;
    var engine = new Automap((message, title) => error ??= message, prompts ?? NonInteractiveEditorPrompts.Instance);
    engine.AutomapFailed += ex =>
    {
      error ??= UiTextException.Of(ex);
      failure ??= ex;
    };

    settings.FileName = transcriptPath;
    settings.SingleStep = false;
    settings.ContinueTranscript = false;

    try
    {
      await engine.StartCl(new AutomapCanvas(project, engine) { RepeatableLayout = repeatableLayout }, settings);
    }
    catch (Exception ex)
    {
      error ??= UiTextException.Of(ex);
      failure ??= ex;
    }
    finally
    {
      project.IsDirty = false;
    }

    return new HeadlessAutomapResult(transcriptPath, error, failure) { RoomNotOnMap = engine.RoomNotOnMap, CurrentRoom = engine.CurrentRoom };
  }
}

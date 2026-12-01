using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Trizbort.Domain.Application;

namespace Trizbort.Editor;

/// <summary>Handlers for the Map Statistics and Map Statistic Export commands (ticket 087).</summary>
public static class MapStatisticsCommands
{
  public static readonly UiText StatisticsTitle = new("stats.title");

  public static readonly UiText ExportTitle = new("stats.exportTitle");

  public static readonly UiText WrittenTitle = new("stats.writtenTitle");

  /// <summary>
  ///   The suggested log path: the map's path with a <c>.log</c> extension, or <c>trizbort.log</c> in the user's
  ///   home folder for an unsaved map.
  /// </summary>
  public static string DefaultLogPath(Project project)
  {
    if (project != null && project.HasFileName) return Path.ChangeExtension(project.FileName, ".log");

    return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "trizbort.log");
  }

  public static Task ShowAsync(EditorSession session, MapDimensions dimensions)
  {
    return session.Prompts.ShowTextReportAsync(StatisticsTitle, MapStatisticsReport.Text(dimensions));
  }

  public static async Task ExportAsync(EditorSession session, MapDimensions dimensions)
  {
    var text = MapStatisticsReport.Text(dimensions);
    var path = await session.Prompts.PickSaveFileAsync(ExportTitle, DefaultLogPath(session.Project), ".log");
    if (string.IsNullOrEmpty(path)) return;

    try
    {
      File.WriteAllText(path, text, new UTF8Encoding(false));
    }
    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
    {
      await session.Prompts.MessageAsync(new UiText("stats.cantWrite", path, ex.Message), ExportTitle);
      return;
    }

    await session.Prompts.MessageAsync(new UiText("stats.written", path), WrittenTitle);
  }
}

using System;
using System.IO;
using Trizbort.Domain.Application;

namespace Trizbort.Export;

/// <summary>The <c>--quicksave</c> command-line flag (ticket 107): save the map to a named file without any UI.</summary>
public static class HeadlessSave
{
  /// <summary>
  ///   Saves <paramref name="project" /> to <paramref name="path" />, makes that its file name and marks it not dirty.
  ///   Returns null on success, otherwise the error message. The original file name is restored on failure.
  /// </summary>
  public static UiText QuickSave(Project project, string path)
  {
    if (project == null) return new UiText("cli.noMap");
    if (string.IsNullOrWhiteSpace(path)) return new UiText("cli.noFileName");

    var original = project.FileName;
    try
    {
      var full = Path.GetFullPath(path);
      if (!string.Equals(Path.GetExtension(full), ".trizbort", StringComparison.Ordinal))
        full = Path.ChangeExtension(full, ".trizbort");
      var directory = Path.GetDirectoryName(full);
      if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        throw new UiTextException(new UiText("cli.folderNotFound", directory));

      project.FileName = full;
      if (project.Save()) return null;
      project.FileName = original;
      return new UiText("cli.saveFailed", full);
    }
    catch (Exception ex)
    {
      project.FileName = original;
      return UiTextException.Of(ex);
    }
  }
}

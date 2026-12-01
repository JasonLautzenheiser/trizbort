using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Trizbort.Domain.AppSettings;

namespace Trizbort.Setup;

/// <summary>A theme the user keeps: one they imported or saved from a map, and the file it lives in.</summary>
public sealed record SavedTheme(MapTheme Theme, string FilePath);

/// <summary>
///   The user's own themes, one <c>.trizbort-theme</c> file each in a "Themes" folder beside the app settings. Imported
///   and saved themes are copied here so they stay in the theme list on every map until deleted. Lee, 29 Nov 2026.
/// </summary>
public sealed class ThemeLibrary
{
  public const string Extension = ".trizbort-theme";

  public ThemeLibrary(string folder)
  {
    Folder = folder;
  }

  /// <summary>The library in the per-user config folder.</summary>
  public static ThemeLibrary Default => new(Path.Combine(AppPaths.ConfigFolder, "Themes"));

  public string Folder { get; }

  /// <summary>Every theme in the folder that loads, in name order. A file that doesn't load is skipped.</summary>
  public IReadOnlyList<SavedTheme> LoadAll()
  {
    if (!Directory.Exists(Folder)) return Array.Empty<SavedTheme>();
    var themes = new List<SavedTheme>();
    foreach (var path in Directory.EnumerateFiles(Folder, "*" + Extension))
    {
      try
      {
        themes.Add(new SavedTheme(MapTheme.Load(path), path));
      }
      catch (Exception)
      {
        // a damaged or foreign file: leave it alone and carry on
      }
    }

    return themes.OrderBy(t => t.Theme.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
  }

  /// <summary>Copies a theme into the library under a file name of its own, and returns where it went.</summary>
  public SavedTheme Add(MapTheme theme)
  {
    Directory.CreateDirectory(Folder);
    var stem = SafeFileName(theme.Name);
    var path = Path.Combine(Folder, stem + Extension);
    for (var n = 2; File.Exists(path); n++) path = Path.Combine(Folder, $"{stem} ({n}){Extension}");
    theme.Save(path);
    return new SavedTheme(theme, path);
  }

  /// <summary>Writes a changed theme (a new name, say) back to its file.</summary>
  public static void Update(SavedTheme saved)
  {
    saved.Theme.Save(saved.FilePath);
  }

  public static void Delete(SavedTheme saved)
  {
    if (File.Exists(saved.FilePath)) File.Delete(saved.FilePath);
  }

  /// <summary>A theme name made safe as a file name on every platform.</summary>
  public static string SafeFileName(string name)
  {
    var invalid = Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }).ToHashSet();
    var cleaned = new string((name ?? string.Empty).Select(c => invalid.Contains(c) || char.IsControl(c) ? '_' : c).ToArray())
      .Trim().TrimEnd('.');
    return string.IsNullOrEmpty(cleaned) ? "Theme" : cleaned;
  }
}

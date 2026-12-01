using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Trizbort.Domain.AppSettings;

namespace Trizbort.Editor;

/// <summary>The output formats Smart Save can write next to the saved map.</summary>
public enum SmartSaveKind
{
  Pdf,
  Image
}

/// <summary>
///   Writes one Smart Save output next to the map file. Implementations for PDF and further image formats (ticket 110)
///   are added by registering them; Smart Save itself does not change.
/// </summary>
public interface ISmartSaveExporter
{
  SmartSaveKind Kind { get; }

  /// <summary>Writes the output for the map saved at <paramref name="mapFileName" /> and returns the path written. Throws on failure.</summary>
  Task<string> ExportAsync(EditorSession session, string mapFileName, CancellationToken token = default);
}

/// <summary>File &gt; Smart Save (ticket 059): save the map, then write the PDF and/or image that the settings ask for.</summary>
public static class SmartSave
{
  public static readonly UiText Title = new("smartSave.title");

  /// <summary>
  ///   Runs Smart Save. <paramref name="save" /> saves the map (its argument asks for Save As) and is only called after
  ///   the user agreed; success is judged from the project afterwards. Returns true when every enabled output was written.
  /// </summary>
  public static async Task<bool> RunAsync(
    EditorSession session, ApplicationSettings settings, IReadOnlyList<ISmartSaveExporter> exporters,
    Func<bool, Task> save, CancellationToken token = default)
  {
    var prompts = session.Prompts;
    if (!settings.SaveToPDF && !settings.SaveToImage)
    {
      await prompts.ShowMessageAsync(Title, new UiText("smartSave.nothingToSave"));
      return false;
    }

    var project = session.Project;
    var saved = true;
    if (RecentFiles.IsUrl(project.FileName ?? string.Empty) || !project.HasFileName || project.IsDirty)
    {
      saved = false;
      var yes = await prompts.ConfirmAsync(new UiText("smartSave.saveFirst"), new UiText("smartSave.saveFirstTitle"));
      if (yes)
      {
        await save(RecentFiles.IsUrl(project.FileName ?? string.Empty));
        project = session.Project;
        saved = project.HasFileName && !RecentFiles.IsUrl(project.FileName) && !project.IsDirty;
      }
    }

    if (!saved)
    {
      await prompts.ShowMessageAsync(Title, new UiText("smartSave.nothingSaved"));
      return false;
    }

    UiText said = null;
    var failed = false;
    var wanted = new List<SmartSaveKind>();
    if (settings.SaveToPDF) wanted.Add(SmartSaveKind.Pdf);
    if (settings.SaveToImage) wanted.Add(SmartSaveKind.Image);

    foreach (var kind in wanted)
    {
      var pdf = kind == SmartSaveKind.Pdf;
      var exporter = exporters == null ? null : exporters.FirstOrDefault(e => e.Kind == kind);
      if (exporter == null)
      {
        await prompts.ShowMessageAsync(Title, new UiText(pdf ? "smartSave.pdfNotAvailable" : "smartSave.imageNotAvailable"));
        failed = true;
        continue;
      }

      try
      {
        var path = await exporter.ExportAsync(session, project.FileName, token);
        var line = new UiText(pdf ? "smartSave.pdfSaved" : "smartSave.imageSaved", path);
        said = said == null ? line : new UiText("common.twoLines", said, line);
      }
      catch (Exception ex)
      {
        await prompts.ShowMessageAsync(Title, new UiText(pdf ? "smartSave.pdfFailed" : "smartSave.imageFailed", UiTextException.Of(ex)));
        failed = true;
      }
    }

    if (!failed && said != null) await prompts.ShowMessageAsync(Title, said);
    return !failed;
  }
}

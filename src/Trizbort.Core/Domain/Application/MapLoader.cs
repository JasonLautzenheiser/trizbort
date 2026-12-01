using System;
using System.IO;

namespace Trizbort.Domain.Application;

public class MapLoader
{
  private readonly MapFileEngine _loader;
  private readonly Action<UiText> _reportUnknownFile;

  public static Action<UiText> DefaultUnknownFileReporter { get; set; }

  public MapLoader(Project project) : this(
    project,
    message => DefaultUnknownFileReporter?.Invoke(message))
  {
  }

  public MapLoader(Project project, Action<UiText> reportUnknownFile, MapFileEngine loader = null)
  {
    _loader = loader ?? new LegacyMapFileEngine(project);
    _reportUnknownFile = reportUnknownFile ?? (message => DefaultUnknownFileReporter?.Invoke(message));
  }

  public bool LoadMap(string fileName)
  {
    if (Path.GetExtension(fileName) == ".trizbort") return _loader.Load(fileName);

    _reportUnknownFile(new UiText("map.unknownFile", fileName));
    return false;
  }

  public bool LoadMap(Uri url)
  {
    return LoadMap(url.AbsoluteUri);
  }
}

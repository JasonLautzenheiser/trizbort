using System;
using System.Collections.Generic;
using Trizbort.Automap;

namespace Trizbort.Domain.AppSettings;

public class ApplicationSettings
{
  private const string AppSettingsFileName = @".\appsettings.json";

  public bool ApplyStyleToNewRooms { get; set; }

  /// <summary>
  ///   The app's language, as "en-GB" (built in) or "en-US" (a downloaded pack), used from the next start (language
  ///   packs, Lee 29 Nov 2026).
  /// </summary>
  public string Language { get; set; } = "en-GB";

  /// <summary>How Recast updates itself: tell me, download and ask, or update for me.</summary>
  public UpdateMode Updates { get; set; } = UpdateMode.DownloadAndAsk;

  /// <summary>Double-clicking a .trizbort file opens it in Recast (Windows and Linux; Lee, 26 Nov 2026).</summary>
  public bool OpenTrizbortFiles { get; set; } = true;

  /// <summary>
  ///   Get test versions (betas): true, betas too; false, full releases only; null (not chosen), as the version
  ///   running: betas while on a beta, so a tester moves to the full release when it's out, then stays on those
  ///   (Lee, 26 Nov 2026).
  /// </summary>
  public bool? TestVersions { get; set; }
  public AutomapSettings Automap { get; set; } = AutomapSettings.Default;
  public int CanvasHeight { get; set; }
  public int CanvasWidth { get; set; }
  public WindowGeometry WindowState { get; set; }
  public bool DebugDisableElementRendering { get; set; }
  public bool DebugDisableGridPolyline { get; set; }
  public bool DebugDisableLineRendering { get; set; }
  public bool DebugDisableTextRendering { get; set; }
  [Newtonsoft.Json.JsonProperty("DebugShowFPS")]
  public bool DebugShowFps { get; set; }
  public bool DebugShowMouseCoordinates { get; set; }
  public string DefaultFontName { get; set; } = "Arial";
  public int DefaultImageType { get; set; }
  public Version DontCareAboutVersion { get; set; }
  public int GenHorizontalMargin { get; set; }
  public int GenVerticalMargin { get; set; }
  public bool InfiniteScrollBounds { get; set; }
  public bool InvertMouseWheel { get; set; }

  /// <summary>How the scroll wheel / trackpad scroll is interpreted (issue #21). Defaults to Automatic.</summary>
  public ScrollWheelMode ScrollWheelBehavior { get; set; } = ScrollWheelMode.Automatic;
  public string LastExportAdventuronFileName { get; set; }
  public string LastExportAlanFileName { get; set; }
  public string LastExportHugoFileName { get; set; }
  public string LastExportImageFileName { get; set; }
  public string LastExportInform6FileName { get; set; }
  public string LastExportPdfFileName { get; set; }
  public string LastExportInform7FileName { get; set; }
  public string LastExportTadsFileName { get; set; }
  public string LastExportZilFileName { get; set; }
  public string LastExportQuestFileName { get; set; }
  public string LastExportQuestRoomsFileName { get; set; }
  public string LastProjectFileName { get; set; }
  public bool LoadLastProjectOnStart { get; set; }
  public int MouseDragButton { get; set; }
  public int MapSettingsLastTab { get; set; }
  public int RoomDialogLastTab { get; set; }
  public int PortAdjustDetail { get; set; }
  public List<string> RecentProjects { get; } = new();
  public bool SaveAt100 { get; set; }

  /// <summary>
  ///   Scale chosen in the image export options prompt: 0 = 100%, 1 = current zoom, 2 = custom percent.
  ///   -1 means not chosen yet (the prompt then starts from <see cref="SaveAt100" />).
  /// </summary>
  public int ExportImageScaleMode { get; set; } = -1;

  /// <summary>Custom scale percent chosen in the image export options prompt.</summary>
  public int ExportImageCustomScalePercent { get; set; } = 100;

  /// <summary>Whether the image export options prompt last had "Selection only" ticked.</summary>
  public bool ExportImageSelectionOnly { get; set; }

  public bool SaveTadstoAdv3Lite { get; set; }
  public bool SaveToImage { get; set; }
  public bool SaveToPDF { get; set; }
  public bool ShowMiniMap { get; set; }

  /// <summary>Whether the little game monitor shows the transcript beside the automap bar while automapping.</summary>
  public bool ShowGameMonitor { get; set; } = true;
  public bool ShowObjectsInTooltips { get; set; } = true;
  public bool ShowDescriptionsInTooltips { get; set; } = true;
  public bool LimitRoomDescriptionCharactersInTooltip { get; set; } = false;
  public int ToolTipRoomDescriptionCharactersToShow { get; set; } = 50;
  public bool LimitConnectionDescriptionCharactersInTooltip { get; set; } = false;
  public int ToolTipConnectionDescriptionCharactersToShow { get; set; } = 50;
  public bool SpecifyGenMargins { get; set; }
  public bool SpecifyWrapping { get; set; }
  public bool ShowFullPathInTitleBar { get; set; }

  /// <summary>
  ///   The token on the room automap has you in, like a playing piece on a board: "wooden-disc", "brass-coin",
  ///   "you-are-here", "wooden-pawn", or "own" (<see cref="HereTokenFile" />). Lee, 22 Nov 2026.
  /// </summary>
  public string HereToken { get; set; } = "wooden-disc";

  /// <summary>Whether the token is shown; turned off, the token chosen is kept for when it's turned on again.</summary>
  public bool HereTokenShown { get; set; } = true;

  /// <summary>Your own token: a transparent PNG, or an SVG.</summary>
  public string HereTokenFile { get; set; } = string.Empty;

  /// <summary>A glow round the room automap has you in.</summary>
  public bool HereGlow { get; set; } = true;

  /// <summary>The glow's colour, as #RRGGBB: teal, unlike the yellow of the selection.</summary>
  public string HereGlowColor { get; set; } = "#14B8A6";

  /// <summary>Keep a recovery copy of unsaved changes in the config folder (ticket 135).</summary>
  public bool KeepRecoveryCopy { get; set; } = true;

  public bool ShowTooltips => ShowDescriptionsInTooltips || ShowObjectsInTooltips;
}
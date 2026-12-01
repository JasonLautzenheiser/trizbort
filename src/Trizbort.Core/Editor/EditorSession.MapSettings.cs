using System.Threading.Tasks;
using Trizbort.Setup;

namespace Trizbort.Editor;

// Restore Default Map Settings (ticket 129).
public sealed partial class EditorSession
{
  /// <summary>
  ///   Asks for confirmation (reference wording) and on Yes resets the map settings to their defaults as one undo
  ///   step. Returns true when the settings were reset.
  /// </summary>
  public async Task<bool> RestoreDefaultMapSettingsAsync()
  {
    var yes = await Prompts.ConfirmAsync(new UiText("mapSettings.restoreDefaults"), new UiText("mapSettings.restoreDefaultsTitle"));
    if (!yes) return false;

    Execute(new UiText("undo.restoreDefaultMapSettings"), () => Settings.Reset());
    return true;
  }
}

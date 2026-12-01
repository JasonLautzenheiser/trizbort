#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Trizbort.Domain.AppSettings;

namespace Trizbort.Avalonia.Localisation;

/// <summary>
///   The downloaded language packs, in the settings folder's Languages folder, and fetching them. A pack comes from
///   the release of the version running (its lang-&lt;code&gt;.json asset), so its text matches the app; a version
///   with no release (a build) gets the newest in the repository instead.
/// </summary>
public static class LanguagePacks
{
  public const string FolderName = "Languages";
  public const string Repository = "leeoades/trizbort";

  /// <summary>Where downloaded packs are kept.</summary>
  public static string Folder => Path.Combine(AppPaths.ConfigFolder, FolderName);

  public static string PathOf(string code) => Path.Combine(Folder, code + ".json");

  /// <summary>
  ///   The languages to choose from: those there are packs for (<see cref="Strings.Available" />), then any pack put
  ///   in the Languages folder by hand (a translator trying theirs).
  /// </summary>
  public static IReadOnlyList<LanguageInfo> Choices()
  {
    var list = new List<LanguageInfo>(Strings.Available);
    try
    {
      if (!Directory.Exists(Folder)) return list;
      foreach (var file in Directory.EnumerateFiles(Folder, "*.json"))
      {
        var code = Path.GetFileNameWithoutExtension(file);
        if (list.Exists(l => l.Code == code) || Installed(code) is not { } pack) continue;
        list.Add(new LanguageInfo(code, pack.Name, pack.EnglishName));
      }
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
      // the listed ones, then
    }
    return list;
  }

  /// <summary>The downloaded pack for <paramref name="code" />, or null if there isn't one (or it can't be read).</summary>
  public static LanguagePack Installed(string code)
  {
    if (string.IsNullOrEmpty(code) || code == Strings.SourceLanguage) return Strings.BuiltIn;
    try
    {
      var path = PathOf(code);
      if (!File.Exists(path)) return null;
      var pack = LanguagePack.Parse(File.ReadAllText(path, Encoding.UTF8));
      return pack.Language == code ? pack : null;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
    {
      return null;
    }
  }

  /// <summary>Keeps <paramref name="pack" /> in the Languages folder.</summary>
  public static void Save(LanguagePack pack)
  {
    Directory.CreateDirectory(Folder);
    var path = PathOf(pack.Language);
    var temporary = path + ".download";
    File.WriteAllText(temporary, pack.ToJson(), new UTF8Encoding(false));
    File.Move(temporary, path, true);
  }

  /// <summary>The addresses tried for a pack, in turn: this version's release, then the repository.</summary>
  public static IReadOnlyList<string> AddressesFor(string code, string appVersion)
  {
    var list = new List<string>();
    var version = (appVersion ?? string.Empty).Split('+')[0];
    if (version.Length > 0)
    {
      list.Add($"https://github.com/{Repository}/releases/download/recast-v{version}/lang-{code}.json");
    }
    list.Add($"https://raw.githubusercontent.com/{Repository}/master/lang/{code}.json");
    return list;
  }

  /// <summary>
  ///   Downloads the pack for <paramref name="code" />, keeps it, and returns it. Throws when none of the addresses has
  ///   it (<see cref="HttpRequestException" />) or what came isn't a pack for that language (<see cref="FormatException" />).
  /// </summary>
  public static async Task<LanguagePack> DownloadAsync(string code, string appVersion, HttpClient client,
    CancellationToken cancel = default)
  {
    Exception last = null;
    foreach (var address in AddressesFor(code, appVersion))
    {
      try
      {
        using var response = await client.GetAsync(address, cancel).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
          last = new HttpRequestException($"{(int)response.StatusCode} {response.ReasonPhrase}");
          continue;
        }
        var json = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
        var pack = LanguagePack.Parse(json);
        if (pack.Language != code) throw new FormatException($"The pack downloaded is for {pack.Language}, not {code}.");
        pack.AppVersion = (appVersion ?? string.Empty).Split('+')[0];
        Save(pack);
        return pack;
      }
      catch (HttpRequestException e)
      {
        last = e;
      }
    }
    throw last ?? new HttpRequestException("No address to download from.");
  }

  /// <summary>
  ///   At start-up: uses the chosen language's pack, if it's been downloaded. True when it was downloaded for another
  ///   version (or is missing), so is worth fetching (for the next start).
  /// </summary>
  public static bool UseChosen(string code, string appVersion, out LanguagePack pack)
  {
    pack = Installed(code);
    Strings.Use(pack);
    if (string.IsNullOrEmpty(code) || code == Strings.SourceLanguage) return false;
    // a pack with no version was put there by hand (a translator's): it's left as it is
    return pack == null || (pack.AppVersion != null && pack.AppVersion != (appVersion ?? string.Empty).Split('+')[0]);
  }
}

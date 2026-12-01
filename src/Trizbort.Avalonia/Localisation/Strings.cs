#nullable disable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using Trizbort.Editor;
using Trizbort.Editor.Commands;

namespace Trizbort.Avalonia.Localisation;

/// <summary>
///   The app's text in the chosen language (language packs, Lee 29 Nov 2026). Every piece of text has a key
///   ("command.file.save", "appSettings.general"); its English (UK) text is built in (lang/en-GB.json, embedded), and a
///   downloaded language pack (lang/&lt;code&gt;.json) replaces what it translates. Text a pack leaves out stays in
///   English. The language is chosen in App Settings and used from the next start.
/// </summary>
public static class Strings
{
  /// <summary>The language the app is written in, built in: every other language is a download.</summary>
  public const string SourceLanguage = "en-GB";

  private static readonly Lazy<LanguagePack> _builtIn = new(() => LoadEmbedded("Trizbort.lang.en-GB.json"));
  private static readonly Lazy<IReadOnlyList<LanguageInfo>> _available = new(LoadAvailable);
  private static LanguagePack _pack;

  /// <summary>The built-in English (UK) text.</summary>
  public static LanguagePack BuiltIn => _builtIn.Value;

  /// <summary>The language in use: <see cref="SourceLanguage" /> unless a pack is.</summary>
  public static string Language => _pack?.Language ?? SourceLanguage;

  /// <summary>The languages there are packs for (lang/languages.json, embedded), English (UK) first.</summary>
  public static IReadOnlyList<LanguageInfo> Available => _available.Value;

  /// <summary>Uses <paramref name="pack" /> from now on (null for English (UK)). Text already shown doesn't change.</summary>
  public static void Use(LanguagePack pack)
  {
    _pack = pack == null || pack.Language == SourceLanguage ? null : pack;
  }

  /// <summary>
  ///   The text for <paramref name="key" />: the chosen pack's, else the built-in English, else
  ///   <paramref name="fallback" /> (English the app's code gives, which the tests keep the same as the built-in), else
  ///   the key.
  /// </summary>
  public static string Get(string key, string fallback = null)
  {
    if (key == null) return fallback;
    if (_pack != null && _pack.Strings.TryGetValue(key, out var text) && !string.IsNullOrEmpty(text)) return text;
    if (BuiltIn.Strings.TryGetValue(key, out text)) return text;
    return fallback ?? key;
  }

  /// <summary>Core's own documents (a log file, the command line) are worded in the app's language.</summary>
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void WordCore()
  {
    UiText.Words = text => Format(text);
  }

  /// <summary>
  ///   Text the app's code gives, with blanks filled in: Text(key, the English, the values for its {0} blanks).
  ///   The English is the built-in text's (a test keeps them the same); the chosen pack's replaces it.
  /// </summary>
  public static string Text(string key, string english, params object[] values)
  {
    var format = Get(key, english);
    if (values == null || values.Length == 0) return format;
    try
    {
      return string.Format(CultureInfo.CurrentCulture, format, values.Select(v => v is UiText t ? Format(t) : v).ToArray());
    }
    catch (FormatException)
    {
      return string.Format(CultureInfo.CurrentCulture, english, values);
    }
  }

  /// <summary>There's text for <paramref name="key" /> (in the chosen pack or the built-in English).</summary>
  public static bool Has(string key)
  {
    return key != null && ((_pack != null && _pack.Strings.ContainsKey(key)) || BuiltIn.Strings.ContainsKey(key));
  }

  /// <summary>
  ///   What Core asked to show (<see cref="UiText" />), in the app's language: its text with the blanks filled in.
  ///   <paramref name="menu" />: it's a menu item's title, so underscores in the values (a room's name) aren't taken
  ///   as access keys.
  /// </summary>
  public static string Format(UiText text, bool menu = false)
  {
    if (text == null) return string.Empty;
    var values = (text.Args ?? Array.Empty<object>())
      .Select(value => value is UiText inner ? Format(inner) : Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty)
      .Select(value => menu ? value.Replace("_", "__") : value)
      .ToArray();
    if (text.IsPlain) return values.Length > 0 ? values[0] : string.Empty;
    var format = Get(text.Key);
    if (values.Length == 0) return format;
    try
    {
      return string.Format(CultureInfo.CurrentCulture, format, values);
    }
    catch (FormatException)
    {
      // a pack that lost a blank: the text as it is, rather than nothing
      return format;
    }
  }

  /// <summary>A command's title now (<see cref="EditorCommand.TitleFor" />), for a menu.</summary>
  public static string TitleOf(EditorCommand command, EditorSession session)
  {
    return Format(command.TitleFor(session), menu: true);
  }

  /// <summary>A menu's key from its path of ids in the command catalogue: "file/export" is "menu.file.export".</summary>
  public static string MenuKey(string path)
  {
    return "menu." + path.Replace('/', '.');
  }

  /// <summary>
  ///   A short key word from English text: "Show _Full Path…" is "showFullPath". Letters and digits only, in camel
  ///   case, at most five words.
  /// </summary>
  public static string Slug(string text)
  {
    if (string.IsNullOrEmpty(text)) return string.Empty;
    var words = new List<string>();
    var word = new StringBuilder();
    foreach (var c in text.Replace("_", string.Empty))
    {
      if (char.IsLetterOrDigit(c) && c < 128)
      {
        word.Append(c);
      }
      else if (c == '\'')
      {
        // "Don't" is one word
      }
      else if (word.Length > 0)
      {
        words.Add(word.ToString());
        word.Clear();
      }
    }
    if (word.Length > 0) words.Add(word.ToString());

    var slug = new StringBuilder();
    foreach (var w in words.Take(5))
    {
      slug.Append(slug.Length == 0
        ? w.ToLowerInvariant()
        : char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant());
    }
    return slug.ToString();
  }

  private static LanguagePack LoadEmbedded(string name)
  {
    using var stream = typeof(Strings).Assembly.GetManifestResourceStream(name);
    if (stream == null) return new LanguagePack { Language = SourceLanguage, Name = "English (UK)", EnglishName = "English (UK)" };
    using var reader = new StreamReader(stream, Encoding.UTF8);
    return LanguagePack.Parse(reader.ReadToEnd());
  }

  private static IReadOnlyList<LanguageInfo> LoadAvailable()
  {
    using var stream = typeof(Strings).Assembly.GetManifestResourceStream("Trizbort.lang.languages.json");
    if (stream == null) return new[] { new LanguageInfo(SourceLanguage, "English (UK)", "English (UK)") };
    using var reader = new StreamReader(stream, Encoding.UTF8);
    return LanguageInfo.ParseList(reader.ReadToEnd());
  }
}

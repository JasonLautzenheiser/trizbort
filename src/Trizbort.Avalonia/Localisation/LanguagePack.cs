#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Trizbort.Avalonia.Localisation;

/// <summary>
///   One language's text: lang/&lt;code&gt;.json. The translators' notes on what each piece of text is are kept apart,
///   in lang/context.csv, so a pack is only the text.
/// </summary>
public sealed class LanguagePack
{
  /// <summary>The language's code, as "en-GB" or "fr".</summary>
  public string Language { get; set; }

  /// <summary>The language's name in itself ("Français").</summary>
  public string Name { get; set; }

  /// <summary>The language's name in English ("French").</summary>
  public string EnglishName { get; set; }

  /// <summary>The version of Recast the pack was downloaded for (null in the repository's copy).</summary>
  public string AppVersion { get; set; }

  /// <summary>The text, by key.</summary>
  public Dictionary<string, string> Strings { get; set; } = new(StringComparer.Ordinal);

  /// <summary>Reads a pack; throws <see cref="FormatException" /> if it isn't one.</summary>
  public static LanguagePack Parse(string json)
  {
    JObject root;
    try
    {
      root = JObject.Parse(json);
    }
    catch (JsonException e)
    {
      throw new FormatException("This isn't a language pack: " + e.Message, e);
    }

    var language = (string)root["language"];
    if (string.IsNullOrWhiteSpace(language)) throw new FormatException("This language pack doesn't say its language.");
    var pack = new LanguagePack
    {
      Language = language,
      Name = (string)root["name"] ?? language,
      EnglishName = (string)root["englishName"] ?? (string)root["name"] ?? language,
      AppVersion = (string)root["appVersion"]
    };
    if (root["strings"] is JObject strings)
    {
      foreach (var property in strings.Properties())
      {
        if (property.Value.Type == JTokenType.String) pack.Strings[property.Name] = (string)property.Value;
      }
    }
    return pack;
  }

  /// <summary>The pack as JSON, its keys in order (so a change to a pack is easy to read in a diff).</summary>
  public string ToJson()
  {
    var strings = new JObject();
    foreach (var pair in Strings.OrderBy(p => p.Key, StringComparer.Ordinal)) strings[pair.Key] = pair.Value;
    var root = new JObject
    {
      ["language"] = Language,
      ["name"] = Name,
      ["englishName"] = EnglishName
    };
    if (!string.IsNullOrEmpty(AppVersion)) root["appVersion"] = AppVersion;
    root["strings"] = strings;
    return root.ToString(Formatting.Indented) + "\n";
  }
}

/// <summary>A language there's a pack for, as App Settings lists it.</summary>
public sealed record LanguageInfo(string Code, string Name, string EnglishName)
{
  /// <summary>"English (US)", or "Français (French)" when the names differ.</summary>
  public string Display => Name == EnglishName ? Name : $"{Name} ({EnglishName})";

  /// <summary>Reads lang/languages.json: <c>{"languages":[{"code","name","englishName"}]}</c>.</summary>
  public static IReadOnlyList<LanguageInfo> ParseList(string json)
  {
    var root = JObject.Parse(json);
    var list = new List<LanguageInfo>();
    if (root["languages"] is JArray languages)
    {
      foreach (var language in languages.OfType<JObject>())
      {
        var code = (string)language["code"];
        if (string.IsNullOrWhiteSpace(code)) continue;
        var name = (string)language["name"] ?? code;
        list.Add(new LanguageInfo(code, name, (string)language["englishName"] ?? name));
      }
    }
    if (!list.Any(l => l.Code == Strings.SourceLanguage))
    {
      list.Insert(0, new LanguageInfo(Strings.SourceLanguage, "English (UK)", "English (UK)"));
    }
    return list;
  }
}

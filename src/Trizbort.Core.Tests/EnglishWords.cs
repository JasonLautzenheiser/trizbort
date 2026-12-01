using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Trizbort.Core.Tests;

/// <summary>
///   Core has no text of its own (the app words it, from lang/en-GB.json and the language packs), so the Core tests
///   word what Core says in the built-in English, read from the repository's lang/en-GB.json.
/// </summary>
internal static class EnglishWords
{
  private static readonly Lazy<Dictionary<string, string>> _english = new(() =>
  {
    var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
    while (!File.Exists(Path.Combine(directory!.FullName, "Trizbort.sln"))) directory = directory.Parent;
    var root = JObject.Parse(File.ReadAllText(Path.Combine(directory.FullName, "lang", "en-GB.json")));
    return ((JObject)root["strings"]!).Properties().ToDictionary(p => p.Name, p => (string)p.Value);
  });

  /// <summary>Uses the built-in English for <see cref="UiText.Words" />.</summary>
  public static void Use() => UiText.Words = Of;

  /// <summary><paramref name="text" /> in English, as the app shows it.</summary>
  public static string Of(UiText text)
  {
    if (text == null) return string.Empty;
    var values = (text.Args ?? Array.Empty<object>())
      .Select(value => value is UiText inner ? Of(inner) : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty)
      .ToArray();
    if (text.IsPlain) return values.Length > 0 ? values[0] : string.Empty;
    if (!_english.Value.TryGetValue(text.Key, out var format)) throw new KeyNotFoundException("No English for " + text.Key);
    return values.Length == 0 ? format : string.Format(CultureInfo.InvariantCulture, format, values);
  }
}

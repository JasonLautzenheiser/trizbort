using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shouldly;

namespace Trizbort.Core.Tests;

/// <summary>
///   Core has no text the user sees (Lee, 29 Nov 2026): it says what to show by key (<see cref="UiText" />, a command's
///   TitleKey) and the app words it, so a new language needs no change to Core. This fails on English that's new to
///   Core. What's left is listed in core-text-allowed.txt, beside this file: developers' messages (logs, traces, errors
///   that are bugs), the game's own words (commands, what exports write into Inform and the rest) and map data. A
///   string added there must be one of those; anything a user reads goes in lang/en-GB.json instead.
///   TRIZBORT_WRITE_LANG=1 rewrites the list (check what it adds).
/// </summary>
[TestFixture]
[Category("Unit")]
public class CoreHasNoTextTests
{
  private static readonly Regex _literal = new(@"\$?@?""((?:[^""\\\n]|\\.)*)""", RegexOptions.Compiled);
  private static readonly Regex _key = new(@"^[a-z][A-Za-z0-9]*(\.[A-Za-z0-9]*)+$", RegexOptions.Compiled);
  private static readonly Regex _words = new(@"[A-Za-z]{2,}[ ,.:;!?'()-]+[A-Za-z]{2,}", RegexOptions.Compiled);

  private static string Repository()
  {
    var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
    while (!File.Exists(Path.Combine(directory!.FullName, "Trizbort.sln"))) directory = directory.Parent;
    return directory.FullName;
  }

  private static string AllowedPath() =>
    Path.Combine(Repository(), "src", "Trizbort.Core.Tests", "core-text-allowed.txt");

  /// <summary>Each piece of English in Core, as "file: text".</summary>
  private static SortedSet<string> EnglishInCore()
  {
    var core = Path.Combine(Repository(), "src", "Trizbort.Core");
    var found = new SortedSet<string>(StringComparer.Ordinal);
    foreach (var file in Directory.EnumerateFiles(core, "*.cs", SearchOption.AllDirectories))
    {
      var relative = Path.GetRelativePath(core, file).Replace('\\', '/');
      if (relative.StartsWith("obj/", StringComparison.Ordinal) || relative.StartsWith("bin/", StringComparison.Ordinal))
        continue;
      foreach (var line in File.ReadLines(file))
      {
        var trimmed = line.TrimStart();
        if (trimmed.StartsWith("//", StringComparison.Ordinal)) continue;
        foreach (Match match in _literal.Matches(line))
        {
          var text = match.Groups[1].Value;
          // a key ("stats.connections") isn't English
          if (_words.IsMatch(text) && !_key.IsMatch(text)) found.Add(relative + ": " + text);
        }
      }
    }
    return found;
  }

  [Test]
  public void Core_HasNoNewEnglish()
  {
    var found = EnglishInCore();
    if (Environment.GetEnvironmentVariable("TRIZBORT_WRITE_LANG") == "1")
    {
      File.WriteAllLines(AllowedPath(), found);
      return;
    }
    var allowed = File.Exists(AllowedPath()) ? File.ReadAllLines(AllowedPath()).ToHashSet(StringComparer.Ordinal) : new HashSet<string>();
    found.Where(text => !allowed.Contains(text)).ShouldBeEmpty(
      "Core has new English: say it with a key (UiText) and put the English in lang/en-GB.json; or, if it's a " +
      "developer's message, the game's words or map data, add it to core-text-allowed.txt");
  }
}

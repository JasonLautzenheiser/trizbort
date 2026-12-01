namespace Trizbort;

/// <summary>
///   Text for the user, without the words: a key the app looks up in its language (lang/en-GB.json and the language
///   packs), and the values for its blanks ({0}, {1}). Core has no displayable text of its own, so it says what to
///   show this way and the app (the view) words it (Lee, 29 Nov 2026).
/// </summary>
public sealed record UiText(string Key, params object[] Args)
{
  /// <summary>
  ///   Words the text in the app's language: set by the app at start-up. For what Core writes itself (a log file, the
  ///   command line); without the app, the key and its values.
  /// </summary>
  public static System.Func<UiText, string> Words { get; set; } = text => text.ToString();

  /// <summary>Where words are wanted, the text in the app's language (<see cref="InWords" />); null stays null.</summary>
  public static implicit operator string(UiText text) => text == null ? null : Words(text);

  /// <summary>The user's own words (a room's or region's name), shown as they are.</summary>
  public static UiText Plain(string text) => new(null, text);

  /// <summary>Nothing to show: null, or the user's words when they're empty.</summary>
  public static bool IsEmpty(UiText text) =>
    text == null || (text.IsPlain && string.IsNullOrEmpty(text.Args is { Length: > 0 } ? text.Args[0] as string : null));

  /// <summary>Shown as it is, not looked up.</summary>
  public bool IsPlain => Key == null;

  /// <summary>The same key and the same values.</summary>
  public bool Equals(UiText other)
  {
    return other is not null && Key == other.Key &&
           System.Linq.Enumerable.SequenceEqual(Args ?? System.Array.Empty<object>(), other.Args ?? System.Array.Empty<object>());
  }

  public override int GetHashCode()
  {
    var hash = Key?.GetHashCode() ?? 0;
    foreach (var arg in Args ?? System.Array.Empty<object>()) hash = hash * 31 + (arg?.GetHashCode() ?? 0);
    return hash;
  }

  public override string ToString() => Key == null ? $"\"{Args?[0]}\"" : $"{Key}({string.Join(", ", Args ?? System.Array.Empty<object>())})";
}

/// <summary>Wording <see cref="UiText" />.</summary>
public static class UiTextWords
{
  /// <summary>The text in the app's language (<see cref="UiText.Words" />); null stays null.</summary>
  public static string InWords(this UiText text) => text == null ? null : UiText.Words(text);
}

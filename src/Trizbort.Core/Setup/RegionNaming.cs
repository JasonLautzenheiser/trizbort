using System;
using System.Collections.Generic;
using System.Linq;

namespace Trizbort.Setup;

/// <summary>
///   Region naming rules of the legacy map settings dialog: names are trimmed, double quotes become single
///   quotes, they can't be empty, can't contain '_' or ':' and can't repeat another region's name.
/// </summary>
public static class RegionNaming
{
  public static readonly UiText EmptyMessage = new("region.emptyName");
  public static readonly UiText InvalidCharacterMessage = new("region.badCharacter");

  /// <summary>Trims the name and replaces double quotes with single quotes.</summary>
  public static string Sanitize(string name)
  {
    return (name ?? string.Empty).Trim().Replace("\"", "'");
  }

  public static UiText DuplicateMessage(object name)
  {
    return new UiText("region.exists", name);
  }

  /// <summary>
  ///   Returns an error message for the name, or null when it is valid. <paramref name="existing" />
  ///   holds the names to clash with; a name equal (ignoring case) to <paramref name="current" />, the region's own
  ///   name, never counts as a duplicate.
  /// </summary>
  public static UiText Validate(string name, IEnumerable<string> existing, string current)
  {
    var sanitized = Sanitize(name);
    if (sanitized.Length == 0) return EmptyMessage;
    if (sanitized.IndexOfAny(new[] { '_', ':' }) >= 0) return InvalidCharacterMessage;
    if (current != null && sanitized.Equals(current, StringComparison.OrdinalIgnoreCase)) return null;
    // "No Region" is what the default region is called on screen
    if (Trizbort.Domain.Misc.Region.LooksLikeDefault(sanitized))
      return DuplicateMessage(new UiText("region.none"));
    if (existing != null && existing.Any(p => p != null && p.Equals(sanitized, StringComparison.OrdinalIgnoreCase)))
      return DuplicateMessage(sanitized);
    return null;
  }
}

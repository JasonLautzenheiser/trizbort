using System;

namespace Trizbort;

/// <summary>An error whose message is for the user: <see cref="Text" />, worded by the app.</summary>
public class UiTextException : Exception
{
  public UiTextException(UiText text, Exception inner = null) : base(text?.ToString(), inner)
  {
    Text = text;
  }

  public UiText Text { get; }

  /// <summary>What to tell the user about <paramref name="exception" />: its text, else the system's message.</summary>
  public static UiText Of(Exception exception) =>
    exception is UiTextException explained ? explained.Text : UiText.Plain(exception?.Message ?? string.Empty);
}

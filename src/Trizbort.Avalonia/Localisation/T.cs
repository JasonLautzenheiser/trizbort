
namespace Trizbort.Avalonia.Localisation;

/// <summary>
///   Text in the app's language, in XAML: <c>Content="{l:T appSettings.ok}"</c> with
///   <c>xmlns:l="using:Trizbort.Avalonia.Localisation"</c>. The key's English (UK) text is in lang/en-GB.json, and what
///   it is (for translators) in lang/context.csv. The language is fixed when the app starts, so the text is too.
/// </summary>
public sealed class T
{
    public T()
    {
    }

    public T(string key)
    {
        Key = key;
    }

    public string Key { get; set; } = string.Empty;

    // a string, not object (so not MarkupExtension's override): the XAML compiler then sets it straight onto a string
    // property, as a window's Title, which a dynamic setter can't (Avalonia finds ProvideValue by name)
    public string ProvideValue(IServiceProvider serviceProvider)
    {
        return Strings.Get(Key);
    }
}

using Trizbort.Avalonia.Localisation;
namespace Trizbort.Avalonia.ViewModels;

/// <summary>A font choice: family name, size in points, and style flags. An empty family means "default".</summary>
public sealed record FontSpec(string Family, double Size, bool Bold, bool Italic)
{
    public static FontSpec Default { get; } = new FontSpec(string.Empty, 10, false, false);

    public string Describe()
    {
        var family = string.IsNullOrEmpty(Family) ? "(Default)" : Family;
        var style = Bold && Italic ? Strings.Get("font.boldItalic", ", Bold Italic") : Bold ? Strings.Get("font.bold", ", Bold") : Italic ? Strings.Get("font.italic", ", Italic") : string.Empty;
        return Strings.Text("font.pt", "{0}, {1:0.##} pt{2}", family, Size, style);
    }
}

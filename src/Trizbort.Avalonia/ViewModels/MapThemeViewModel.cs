using Trizbort.Avalonia.Localisation;
using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Domain.Application;
using Trizbort.Setup;

namespace Trizbort.Avalonia.ViewModels;

/// <summary>Which part of the theme list an entry belongs to.</summary>
public enum ThemeGroup
{
    /// <summary>The map's own look, when it matched no theme as the dialog opened.</summary>
    Custom,
    BuiltIn,
    Mine
}

/// <summary>
///   One row of the theme list: the map's own look (Custom), a built-in theme, or one of the user's themes. Each has
///   its own designer once chosen, holding its changes (and their undo) until Apply.
/// </summary>
public sealed partial class ThemeEntry : ObservableObject
{
    private readonly MapTheme _original;

    public ThemeEntry(MapTheme theme, ThemeGroup group, SavedTheme? saved = null)
    {
        _original = theme;
        Group = group;
        Saved = saved;
    }

    public ThemeGroup Group { get; }

    /// <summary>The file a user theme lives in; null for built-in themes and Custom.</summary>
    public SavedTheme? Saved { get; set; }

    /// <summary>Changes this entry's look; made when the entry is first chosen.</summary>
    public ThemeDesignerViewModel? Designer { get; private set; }

    /// <summary>The look as it is now: with any changes made in the designer.</summary>
    public MapTheme Theme => Designer?.Working ?? _original;

    public bool IsMine => Group == ThemeGroup.Mine;
    public bool IsBuiltIn => Group == ThemeGroup.BuiltIn;
    public bool IsCustom => Group == ThemeGroup.Custom;

    /// <summary>Your themes can be renamed; built-in ones and Custom can't.</summary>
    public bool CanRename => IsMine;

    public bool CannotRename => !IsMine;

    /// <summary>Whether this look has been changed since the dialog opened.</summary>
    public bool IsChanged => Designer?.HasChanges == true;

    /// <summary>The first entry of its group shows the group's heading above it (Custom has none).</summary>
    [ObservableProperty]
    private bool _startsGroup;

    public bool ShowsHeading => StartsGroup && !IsCustom;

    partial void OnStartsGroupChanged(bool value) => OnPropertyChanged(nameof(ShowsHeading));

    public string GroupTitle => Group switch
    {
        ThemeGroup.BuiltIn => Strings.Text("mapTheme.group.builtIn", "Built-in"),
        ThemeGroup.Mine => Strings.Text("mapTheme.group.mine", "My themes"),
        _ => string.Empty
    };

    public string Name
    {
        get => Theme.Name;
        set
        {
            if (!CanRename || string.IsNullOrWhiteSpace(value) || value.Trim() == Theme.Name) return;
            var name = value.Trim();
            EnsureDesigner().Change(theme => theme.Name = name);
            OnPropertyChanged();
        }
    }

    /// <summary>Makes this entry's designer, starting from its look.</summary>
    public ThemeDesignerViewModel EnsureDesigner()
    {
        if (Designer != null) return Designer;
        Designer = new ThemeDesignerViewModel { IsEditable = !IsBuiltIn };
        Designer.Initialize(_original);
        Designer.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(Theme));
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(IsChanged));
        };
        OnPropertyChanged(nameof(Theme));
        return Designer;
    }

    /// <summary>The look to save to a file or a new theme: no designer notes in it.</summary>
    public MapTheme ToSave()
    {
        return Theme.Clone();
    }
}

/// <summary>
///   The Map Theme dialog: the themes on the left, and on the right the chosen one drawn on a sample map, where your
///   themes and the map's own look (Custom) can be changed by clicking. Built-in themes are copied (Duplicate) to be
///   changed. Apply puts the chosen look on the map and keeps changes to your themes; Cancel throws all changes away.
///   Lee, 29 Nov 2026.
/// </summary>
public partial class MapThemeViewModel : ViewModelBase
{
    public ObservableCollection<ThemeEntry> Themes { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedTheme), nameof(SelectedNote), nameof(CanApply), nameof(Designer),
        nameof(IsReadOnly))]
    private ThemeEntry? _selectedEntry;

    partial void OnSelectedEntryChanged(ThemeEntry? value) => value?.EnsureDesigner();

    /// <summary>Whether applying also replaces colours and shapes set on single rooms and lines (asked on Apply).</summary>
    public bool ReplaceIndividualStyles { get; set; }

    /// <summary>Whether any room or line has its own colours or shapes that a theme could replace.</summary>
    public bool HasIndividualStyles { get; private set; }

    /// <summary>The name of the map's own look when it matches no theme.</summary>
    public const string CustomName = "Custom";

    /// <summary>Where the user's own themes are kept. Tests point it at a folder of their own.</summary>
    public ThemeLibrary Library { get; set; } = ThemeLibrary.Default;

    /// <summary>The look the selected entry stands for, with its changes.</summary>
    public MapTheme? SelectedTheme => SelectedEntry?.Theme;

    /// <summary>The chosen entry's designer.</summary>
    public ThemeDesignerViewModel? Designer => SelectedEntry?.Designer;

    public bool IsReadOnly => SelectedEntry?.IsBuiltIn == true;

    /// <summary>The map's current look, as the dialog opened.</summary>
    public MapTheme? CurrentTheme { get; private set; }

    public bool CanApply => SelectedEntry != null;

    /// <summary>Whether anything was changed that Cancel would throw away.</summary>
    public bool HasChanges => Themes.Any(entry => entry.IsChanged);

    /// <summary>A line about the selected theme.</summary>
    public string SelectedNote => SelectedEntry?.Group switch
    {
        ThemeGroup.Custom => Strings.Text("mapTheme.note.custom", "This map's own look. Click the sample to change it, or Duplicate to keep it as one of your themes."),
        ThemeGroup.BuiltIn => Strings.Text("mapTheme.note.builtIn", "Built-in themes can't be changed. Duplicate one to make your own copy to change."),
        ThemeGroup.Mine => Strings.Text("mapTheme.note.mine", "Your theme, for every map. Click the sample to change it; changes are kept when you apply."),
        _ => string.Empty
    };

    /// <summary>The question asked on Apply when rooms or lines have styling of their own.</summary>
    public static string ReplaceQuestion => Strings.Text("mapTheme.replaceQuestion",
        "Some rooms and lines have their own colours or shapes. Change them to the theme's as well, or keep them as they are?");

    public void Initialize()
    {
        CurrentTheme = MapTheme.Capture(CustomName);
        Themes.Clear();
        // your themes first, then the built-in ones (Lee, 30 Nov 2026)
        foreach (var saved in Library.LoadAll()) Themes.Add(new ThemeEntry(saved.Theme, ThemeGroup.Mine, saved));
        foreach (var theme in MapTheme.BuiltInThemes()) Themes.Add(new ThemeEntry(theme, ThemeGroup.BuiltIn));
        var match = Themes.FirstOrDefault(entry => MapTheme.SameLook(entry.Theme, CurrentTheme));
        // the map's own look is listed when it matches no theme, and stays listed so you can go back to it
        if (match == null) Themes.Insert(0, new ThemeEntry(CurrentTheme, ThemeGroup.Custom));
        UpdateHeadings();
        SelectedEntry = match ?? Themes[0];
        HasIndividualStyles = MapTheme.HasIndividualStyles(Project.Current);
        ReplaceIndividualStyles = false;
    }

    /// <summary>Adds a theme file to My themes for good (a copy, so the original can go) and selects it.</summary>
    public ThemeEntry ImportTheme(string path)
    {
        return AddToLibrary(MapTheme.Load(path));
    }

    /// <summary>Copies the chosen look (with its changes) into My themes, named "... copy", and selects the copy.</summary>
    public ThemeEntry Duplicate(ThemeEntry entry)
    {
        var theme = entry.ToSave();
        var names = Themes.Select(e => e.Name).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        var stem = entry.IsCustom ? Strings.Text("mapTheme.myTheme", "My theme") : Strings.Text("mapTheme.copyOf", "{0} copy", entry.Name);
        var name = stem;
        for (var n = 2; names.Contains(name); n++) name = $"{stem} {n}";
        theme.Name = name;
        return AddToLibrary(theme);
    }

    /// <summary>Writes the chosen look (with its changes) to a file to share.</summary>
    public static void ExportTheme(ThemeEntry entry, string path)
    {
        var theme = entry.ToSave();
        if (entry.IsCustom) theme.Name = Path.GetFileNameWithoutExtension(path);
        theme.Save(path);
    }

    /// <summary>The name an exported theme's file starts with.</summary>
    public string SuggestedExportName => SelectedEntry is { IsCustom: false } entry ? entry.Name : Strings.Text("mapTheme.myTheme", "My theme");

    /// <summary>Removes one of the user's themes from the list and deletes its file.</summary>
    public void DeleteTheme(ThemeEntry entry)
    {
        if (entry.Saved == null) return;
        ThemeLibrary.Delete(entry.Saved);
        var index = Themes.IndexOf(entry);
        Themes.Remove(entry);
        UpdateHeadings();
        SelectedEntry = Themes[Math.Clamp(index - 1, 0, Themes.Count - 1)];
    }

    /// <summary>Writes changes to your themes back to their files (done on Apply).</summary>
    public void SaveChangedThemes()
    {
        foreach (var entry in Themes.Where(entry => entry is { IsMine: true, IsChanged: true, Saved: not null }))
        {
            entry.Saved = new SavedTheme(entry.ToSave(), entry.Saved!.FilePath);
            ThemeLibrary.Update(entry.Saved);
        }
    }

    private ThemeEntry AddToLibrary(MapTheme theme)
    {
        var saved = Library.Add(theme);
        var entry = new ThemeEntry(saved.Theme, ThemeGroup.Mine, saved);
        var mine = Themes.Where(e => e.IsMine).ToList();
        var before = mine.FirstOrDefault(e => string.Compare(e.Name, entry.Name, StringComparison.CurrentCultureIgnoreCase) > 0);
        // in order among your themes, which come after the map's own look and before the built-in ones
        var at = before != null ? Themes.IndexOf(before)
            : mine.Count > 0 ? Themes.IndexOf(mine[^1]) + 1
            : Themes.Count(e => e.IsCustom);
        Themes.Insert(at, entry);
        UpdateHeadings();
        SelectedEntry = entry;
        return entry;
    }

    private void UpdateHeadings()
    {
        for (var i = 0; i < Themes.Count; i++) Themes[i].StartsGroup = i == 0 || Themes[i - 1].Group != Themes[i].Group;
    }
}

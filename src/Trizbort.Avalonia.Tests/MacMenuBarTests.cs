using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.Services;
using Trizbort.Domain.Application;
using Trizbort.Editor.Commands;
using KeyGesture = Avalonia.Input.KeyGesture;

namespace Trizbort.Avalonia.Tests;

/// <summary>
///   On a Mac, Recast's menus are in the menu bar at the top of the screen (Lee, 29 Nov 2026): the window's menus
///   copied, with About, Settings and Quit in the app menu and a Window menu.
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class MacMenuBarTests
{
    private Project? _previousProject;
    private CommandService? _service;
    private CommandCatalogue? _catalogue;

    [SetUp]
    public void SetUp()
    {
        _previousProject = Project.Current;
        Project.Current = new Project();
        _service = new CommandService();
        _catalogue = AppCommands.CreateCatalogue(null);
    }

    [TearDown]
    public void TearDown()
    {
        var created = Project.Current;
        Project.Current = _previousProject!;
        created.Dispose();
    }

    /// <summary>The window's menus as a Mac builds them (Cmd for Primary): acting as a Mac only while they're built.</summary>
    private IReadOnlyList<MenuItem> Menus()
    {
        AvaloniaKeyMapper.TestIsMacOS = true;
        try
        {
            return CatalogueMenuBuilder.BuildMainMenu(_catalogue!, _service!.Session);
        }
        finally
        {
            AvaloniaKeyMapper.TestIsMacOS = null;
        }
    }

    private static NativeMenuItem Item(NativeMenu menu, string header) =>
        menu.Items.OfType<NativeMenuItem>().Single(i => i.Header == header);

    private static IEnumerable<string> Headers(NativeMenu menu) =>
        menu.Items.OfType<NativeMenuItem>().Where(i => i is not NativeMenuItemSeparator).Select(i => i.Header ?? string.Empty);

    [AvaloniaTest]
    public void TheMenuBar_HasTheWindowsMenus_AndAWindowMenuBeforeHelp()
    {
        var bar = MacMenuBar.Build(new Window(), Menus());

        var headers = Headers(bar).ToList();
        headers.ShouldBe(new[] { "File", "Edit", "View", "Project", "Window", "Help" });
        Headers(Item(bar, "Window").Menu!).ShouldBe(new[] { "Minimize", "Zoom" });
        Item(Item(bar, "Window").Menu!, "Minimize").Gesture.ShouldBe(new KeyGesture(Key.M, KeyModifiers.Meta));
    }

    [AvaloniaTest]
    public void AboutSettingsAndQuit_AreInTheAppMenu_NotTheOthers()
    {
        var menus = Menus();
        var bar = MacMenuBar.Build(new Window(), menus);

        Headers(Item(bar, "Help").Menu!).ShouldNotContain(h => h.StartsWith("About"));
        Headers(Item(bar, "Edit").Menu!).ShouldNotContain("Application Settings...");
        Headers(Item(bar, "File").Menu!).ShouldNotContain(h => h == "Quit" || h == "Exit");
        // and no separator left at the end where Quit was
        Item(bar, "File").Menu!.Items.Last().ShouldNotBeOfType<NativeMenuItemSeparator>();

        var app = MacMenuBar.BuildAppMenu(new Window(), menus);
        Headers(app).ShouldBe(new[] { "About Trizbort Recast", "Settings..." });
        Item(app, "Settings...").Gesture.ShouldBe(new KeyGesture(Key.OemComma, KeyModifiers.Meta));
    }

    [AvaloniaTest]
    public void CmdShortcuts_AreOnTheMenus_SingleKeysAreNot()
    {
        var bar = MacMenuBar.Build(new Window(), Menus());
        var edit = Item(bar, "Edit").Menu!;
        var project = Item(bar, "Project").Menu!;

        Item(edit, "Copy").Gesture.ShouldBe(new KeyGesture(Key.C, KeyModifiers.Meta));
        // R would be taken from text boxes: the map still has it
        Item(project, "Add Room").Gesture.ShouldBeNull();
        Item(edit, "Delete").Gesture.ShouldBeNull();
    }

    [AvaloniaTest]
    public void Submenus_AreCopied_WithoutAccessKeys()
    {
        var bar = MacMenuBar.Build(new Window(), Menus());
        var joins = Item(Item(bar, "Edit").Menu!, "Joins").Menu!;
        Headers(joins).ShouldContain("Reverse Line");
        Item(joins, "Reverse Line").Gesture.ShouldBeNull();
        MacMenuBar.Plain("Save Map _As...").ShouldBe("Save Map As...");
        MacMenuBar.Plain("Rock__Pools").ShouldBe("Rock_Pools");
    }

    [AvaloniaTest]
    public void CopyPasteAndSelectAll_ActOnAFocusedTextBox()
    {
        var box = new TextBox { Text = "Kitchen" };
        MacMenuBar.TextAction(box, "edit.selectAll").ShouldBeTrue();
        box.SelectedText.ShouldBe("Kitchen");
        MacMenuBar.TextAction(box, "edit.delete").ShouldBeFalse();
        MacMenuBar.TextAction(box, "room.rename").ShouldBeFalse();
    }
}

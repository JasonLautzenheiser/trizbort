using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Controls;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.Tests;

[TestFixture]
[Category("Unit")]
public class ThemeDesignerViewModelTests
{
    private static ThemeDesignerViewModel NewDesigner()
    {
        var vm = new ThemeDesignerViewModel();
        vm.Initialize(MapTheme.BuiltInThemes()[0]);
        return vm;
    }

    [AvaloniaTest]
    public void Opening_ChangesNothing_AndHasNothingToUndo()
    {
        var vm = NewDesigner();

        vm.HasChanges.ShouldBeFalse();
        vm.CanUndo.ShouldBeFalse();
        vm.CanRedo.ShouldBeFalse();
        vm.Selected.ShouldBe(ThemeSampleElement.RoomName);
    }

    [AvaloniaTest]
    public void Larger_GrowsTheChosenText_AndUndoRedoStepThroughIt()
    {
        var vm = NewDesigner();
        var size = vm.Working.RoomFont.Size;

        vm.Larger();
        vm.Larger();
        vm.Working.RoomFont.Size.ShouldBe(size + 2);
        vm.HasChanges.ShouldBeTrue();

        vm.Undo();
        vm.Working.RoomFont.Size.ShouldBe(size + 1);
        vm.Undo();
        vm.Working.RoomFont.Size.ShouldBe(size);
        vm.HasChanges.ShouldBeFalse();
        vm.CanUndo.ShouldBeFalse();

        vm.Redo();
        vm.Working.RoomFont.Size.ShouldBe(size + 1);
    }

    [AvaloniaTest]
    public void EachTextPart_HasItsOwnFontAndColour()
    {
        var vm = NewDesigner();

        vm.Selected = ThemeSampleElement.Subtitle;
        vm.Larger();
        vm.IsItalic = true;
        vm.TextColor = CoreColor.Red;
        vm.Working.SubtitleFont.Style.HasFlag(System.Drawing.FontStyle.Italic).ShouldBeTrue();
        vm.Working.ColorOf("subTitle", CoreColor.Black).ToArgb().ShouldBe(CoreColor.Red.ToArgb());

        vm.Selected = ThemeSampleElement.RoomName;
        vm.TextColor = CoreColor.Green;
        vm.Working.RegionColors(Region.DefaultRegion).Text.ToArgb().ShouldBe(CoreColor.Green.ToArgb());
        vm.IsItalic.ShouldBe(vm.Working.RoomFont.Style.HasFlag(System.Drawing.FontStyle.Italic));
    }

    [AvaloniaTest]
    public void RoomJoinAndCornerSettings_ChangeTheLook()
    {
        var vm = NewDesigner();
        var width = vm.Working.LineWidth;

        vm.Thicker();
        vm.IsEllipse = true;
        vm.RoomFill = CoreColor.Beige;
        vm.DarkCornerLarger();

        vm.Working.LineWidth.ShouldBe(width + 0.5f);
        vm.Working.DefaultRoomShape.ShouldBe(RoomShape.Ellipse);
        vm.Working.RegionColors(Region.DefaultRegion).Fill.ToArgb().ShouldBe(CoreColor.Beige.ToArgb());
        vm.IsEllipse.ShouldBeTrue();
        vm.IsSquare.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void ADrag_IsOneUndoStep()
    {
        var vm = NewDesigner();
        var offset = vm.Working.ObjectListOffset;

        vm.BeginDrag();
        vm.ChangeWhileDragging(t => t.ObjectListOffset = offset + 5);
        vm.ChangeWhileDragging(t => t.ObjectListOffset = offset + 12);
        vm.Working.ObjectListOffset.ShouldBe(offset + 12);

        vm.Undo();
        vm.Working.ObjectListOffset.ShouldBe(offset);
    }

    [AvaloniaTest]
    public void AChangeThatChangesNothing_IsNotRecorded()
    {
        var vm = NewDesigner();

        vm.HandDrawn = vm.HandDrawn;

        vm.CanUndo.ShouldBeFalse();
    }

    /// <summary>Lee, 30 Nov 2026: room property marks can be made more or less prominent in a theme.</summary>
    [AvaloniaTest]
    public void AllMarks_GoBolderAndFainter_WithinLimits()
    {
        var vm = NewDesigner();
        vm.MarkProminence.ShouldBe("Normal");

        vm.MarksBolder();
        vm.MarkProminence.ShouldBe("Bolder 1");
        for (var i = 0; i < 9; i++) vm.MarksFainter();
        vm.Working.MarkProminence.ShouldBe(-Settings.MaxMarkProminence);
        vm.MarkProminence.ShouldBe($"Fainter {Settings.MaxMarkProminence}");
        vm.CanMarksFainter.ShouldBeFalse();
        vm.Undo();
        vm.Working.MarkProminence.ShouldBe(1 - Settings.MaxMarkProminence);
    }
}

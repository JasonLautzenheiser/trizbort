using System.Threading.Tasks;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.AppSettings;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using Trizbort.Editor;
using Trizbort.Editor.Commands;

namespace Trizbort.Core.Tests;

/// <summary>Ticket 052 view commands and the status messages of issue I-015.</summary>
[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class ResetViewAndMiniMapTests
{
  private Project _previousProject;
  private Project _project;
  private EditorSession _session;
  private CommandCatalogue _catalogue;
  private bool _savedMiniMap;

  [SetUp]
  public void SetUp()
  {
    _previousProject = Project.Current;
    _project = new Project();
    Project.Current = _project;
    _session = new EditorSession();
    _catalogue = CommandCatalogue.CreateDefault();
    _savedMiniMap = ApplicationSettingsController.AppSettings.ShowMiniMap;
  }

  [TearDown]
  public void TearDown()
  {
    ApplicationSettingsController.AppSettings.ShowMiniMap = _savedMiniMap;
    _session.Dispose();
    var current = Project.Current;
    Project.Current = _previousProject;
    if (current != null && current != _previousProject) current.Dispose();
    if (_project != current) _project.Dispose();
  }

  private Task Run(string id)
  {
    var command = _catalogue.Find(id);
    command.ShouldNotBeNull(id);
    return command.ExecuteAsync(_session);
  }

  /// <summary>
  ///   Reset View: the middle of the whole map, at 100%, as the original Trizbort's Reset did. It went to point (0,0),
  ///   the top-left of a map drawn rightwards and down (Lee, 29 Nov 2026).
  /// </summary>
  [Test]
  public async Task ResetOrigin_CentresTheWholeMap_At100Percent()
  {
    _project.Elements.Add(new Room(_project) { Position = new Vector(0, 0), Size = new Vector(96, 64) });
    _project.Elements.Add(new Room(_project) { Position = new Vector(904, 536), Size = new Vector(96, 64) });
    _session.Viewport.SetView(new Vector(-300, 2000), 2.0f);

    await Run("view.resetOrigin");

    _session.Viewport.Origin.X.ShouldBe(500, 20);
    _session.Viewport.Origin.Y.ShouldBe(300, 20);
    _session.Viewport.ZoomFactor.ShouldBe(1.0f, 0.001f);
  }

  [Test]
  public async Task ResetOrigin_OnAnEmptyMap_GoesToTheStart()
  {
    _session.Viewport.SetView(new Vector(500, 400), 2.0f);
    await Run("view.resetOrigin");
    _session.Viewport.Origin.ShouldBe(Vector.Zero);
  }

  /// <summary>Reset Zoom: 100% where you are, not a jump to the map's start (29 Nov 2026).</summary>
  [Test]
  public async Task ResetZoom_KeepsTheMiddleOfTheWindow()
  {
    _session.Viewport.SetView(new Vector(500, 400), 2.5f);
    await Run("view.resetZoom");
    _session.Viewport.Origin.ShouldBe(new Vector(500, 400));
    _session.Viewport.ZoomFactor.ShouldBe(1.0f, 0.001f);
  }

  [Test]
  public async Task FitToMap_NeverZoomsIn()
  {
    var room = new Room(_project) { Position = new Vector(0, 0) };
    _project.Elements.Add(room);
    _session.Viewport.SetZoom(5.0);
    await Run("view.fitToMap");
    _session.Viewport.ZoomFactor.ShouldBeLessThanOrEqualTo(1.0f);
  }

  [Test]
  public async Task Toggles_UpdateIsChecked()
  {
    var grid = _catalogue.Find("view.toggleGrid");
    var before = grid.IsChecked(_session);
    await Run("view.toggleGrid");
    grid.IsChecked(_session).ShouldBe(!before);

    var map = _catalogue.Find("view.toggleMiniMap");
    ApplicationSettingsController.AppSettings.ShowMiniMap = true;
    map.IsChecked(_session).ShouldBe(true);
    await Run("view.toggleMiniMap");
    map.IsChecked(_session).ShouldBe(false);
    ApplicationSettingsController.AppSettings.ShowMiniMap.ShouldBeFalse();
  }

  [Test]
  public async Task SelectAllAndDelete_PostStatusMessages()
  {
    _project.Elements.Add(new Room(_project));
    _project.Elements.Add(new Room(_project));

    await Run("edit.selectAll");
    _session.StatusMessage.InWords().ShouldBe("Selected all 2 elements");

    await Run("edit.delete");
    _session.StatusMessage.InWords().ShouldBe("Deleted 2 element(s)");
  }

  [Test]
  public async Task Copy_PostsStatusMessage()
  {
    var room = new Room(_project);
    _project.Elements.Add(room);
    _session.Selection.Set(new Element[] { room });

    string posted = null;
    _session.StatusMessagePosted += message => posted = message;
    await Run("edit.copy");
    posted.ShouldBe("Copied 1 element(s)");
  }
}

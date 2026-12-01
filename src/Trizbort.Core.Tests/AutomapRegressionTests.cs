using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Shouldly;
using Trizbort.Automap;
using Trizbort.Automap.Utility;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Editor;
using Trizbort.Export.Languages;
using Trizbort.Setup;
using Parser = Trizbort.Automap.Automap;

namespace Trizbort.Core.Tests;

[TestFixture]
[Category("Integration")]
public class AutomapRegressionTests : IsolatedProjectTests
{
  private static Parser CreateParser()
  {
    return new Parser(
      (message, title) => throw new AssertionException(title + ": " + message),
      new DelegatePrompts((_, __) => throw new AssertionException("Unexpected ambiguity")));
  }

  private sealed class DelegatePrompts : IEditorPrompts
  {
    private readonly Func<Room, string, AutomapSameDirectionResult> _sameDirection;
    private readonly Func<string, IReadOnlyList<Room>, RoomDisambiguation> _disambiguate;

    public DelegatePrompts(
      Func<Room, string, AutomapSameDirectionResult> sameDirection,
      Func<string, IReadOnlyList<Room>, RoomDisambiguation> disambiguate = null)
    {
      _sameDirection = sameDirection;
      _disambiguate = disambiguate;
    }

    public Task<AutomapSameDirectionResult> ChooseSameDirectionAsync(
      Room existing,
      string newRoomName,
      CancellationToken token = default)
    {
      return Task.FromResult(_sameDirection(existing, newRoomName));
    }

    public Task<RoomDisambiguation> DisambiguateRoomAsync(
      string transcriptLine,
      string roomDescription,
      IReadOnlyList<Room> candidates,
      CancellationToken token = default)
    {
      if (_disambiguate != null)
        return Task.FromResult(_disambiguate(roomDescription, candidates));
      throw new AssertionException("Unexpected disambiguation");
    }
  }

  private AutomapSettings SettingsFor(string text, bool twoWay = true, bool guess = false)
  {
    var settings = AutomapSettings.Default;
    settings.FileName = Files.File("transcript.txt");
    File.WriteAllText(settings.FileName, text);
    settings.AssumeTwoWayConnections = twoWay;
    settings.GuessExits = guess;
    return settings;
  }

  [TestCase(">north", "north")]
  [TestCase("Score: 0 > go east", "go east")]
  [TestCase("> ", "")]
  [TestCase(">> west", "west")]
  public void Prompt_ExtractsTypedCommand(string line, string expected)
  {
    CreateParser().IsPrompt(line, out var command).ShouldBeTrue();
    command.ShouldBe(expected);
  }

  [TestCase(null)]
  [TestCase("")]
  [TestCase("There is no prompt")]
  [TestCase("                                          >n")]
  public void Prompt_RejectsNonPromptsAndLateMarkers(string line)
  {
    CreateParser().IsPrompt(line, out var command).ShouldBeFalse();
    command.ShouldBeNull();
  }

  [TestCase("West of House", "West of House")]
  [TestCase("Bedroom, on the bed", "Bedroom")]
  [TestCase("Bedroom (on the bed)", "Bedroom")]
  [TestCase("Bedroom [on the bed]", "Bedroom")]
  [TestCase("Bedroom - on the bed", "Bedroom")]
  [TestCase("Room 12", "Room 12")]
  // GitHub #25 / I-041: a comma or dash followed by a capital is part of the name.
  [TestCase("Garden, East", "Garden, East")]
  [TestCase("Garden, North (by the pond)", "Garden, North")]
  [TestCase("Hall - Upstairs", "Hall - Upstairs")]
  [TestCase("Deck 2, Aft", "Deck 2, Aft")]
  [TestCase("Garden, East, by the roses", "Garden, East")]
  [TestCase("Maze of Twisty Little Passages, all different", "Maze of Twisty Little Passages, all different")]
  [TestCase("Maze of Twisty Little Passages, all alike", "Maze of Twisty Little Passages, all alike")]
  [TestCase("Garden, north", "Garden, north")]
  [TestCase("Garden, north, under the tree", "Garden, north")]
  [TestCase("Bedroom, under the table", "Bedroom")]
  [TestCase("Garden, near the pond", "Garden")]
  [TestCase("Dead End, near Vending Machine", "Dead End, near Vending Machine")]
  [TestCase("Y2", "Y2")]
  [TestCase("\"Y2\"", "\"Y2\"")]
  [TestCase("At \"Y2\"", "At \"Y2\"")]
  [TestCase("At \"Y2\" (on the rock)", "At \"Y2\"")]
  [TestCase("At A1", "At A1")]
  public void RoomTitle_StripsDecorationsButKeepsRoomIdentity(string line, string expected)
  {
    CreateParser().ExtractRoomName(line, "", out var name).ShouldBeTrue();
    name.ShouldBe(expected);
  }

  [TestCase("Release 37 / Serial Number 861215", true)]
  [TestCase("An Interactive Fiction by A. Tester", true)]
  [TestCase("Copyright (C) 1986 Infocom, Inc. All rights reserved.", true)]
  [TestCase("A small cottage. A door leads east.", false)]
  [TestCase("A path winds by the river.", false)]
  [TestCase("", false)]
  public void LooksLikeBanner_RecognisesOpeningText(string paragraph, bool expected)
  {
    Parser.LooksLikeBanner(paragraph).ShouldBe(expected);
  }

  [TestCase("Here begins a transcript of interaction with", true)]
  [TestCase("Start of a transcript of", true)]
  [TestCase("Release 37 / Serial Number 861215", true)]
  [TestCase("Garden, North", false)]
  [TestCase("You release the rope.", false)]
  public void IsSessionStartLine_RecognisesAGameStarting(string line, bool expected)
  {
    Parser.IsSessionStartLine(line).ShouldBe(expected);
  }

  [TestCase(" bedroom")]
  [TestCase("bedroom")]
  [TestCase("GAME OVER")]
  [TestCase("A very ordinary sentence about a room.")]
  [TestCase("You are in a maze of twisty little passages, all different.")]
  [TestCase("Garden, north.")]
  [TestCase("Opening the Buck Palace-endorsed, regulation mailbox reveals a copy of The")]
  [TestCase("At \"Y2")]
  [TestCase("At Y2\"")]
  [TestCase("At \"Y2\".")]
  [TestCase("\"GAME OVER\"")]
  [TestCase("")]
  [TestCase(null)]
  public void RoomTitle_RejectsWhitespaceProseAndBanners(string line)
  {
    CreateParser().ExtractRoomName(line, "", out _).ShouldBeFalse();
  }

  [Test]
  public void Description_ContinuesWrappedLines_AndStopsAtBlankOrPrompt()
  {
    var first = "you are standing in a large hallway with polished floors and several doors opening onto it.";
    var parser = CreateParser();
    parser.ExtractParagraph(new List<string> { first, "the light is dim.", ">east" }, 0, out var paragraph)
          .ShouldBeTrue();
    paragraph.ShouldBe(first + " the light is dim.");
    parser.ExtractParagraph(new List<string> { "[Previous turn undone.]", "" }, 0, out paragraph).ShouldBeFalse();
    paragraph.ShouldBeNull();
  }

  [Test]
  public async Task QuotedGridReference_CreatesAndRevisitsTheRoomWithItsConnections()
  {
    var parser = CreateParser();
    await parser.StartCl(new AutomapCanvas(), SettingsFor(
      ">look\n\nLow N/S Passage\n\n>n\n\nAt \"Y2\"\n" +
      "You are in a large room, with a passage to the south, a passage to the west, and\n" +
      "a wall of broken rock to the east. There is a large \"Y2\" on a rock in the room's\n" +
      "center.\n\n>w\n\nAt Window on Pit\n\n>e\n\nAt \"Y2\"\n"));

    var rooms = Project.Current.Elements.OfType<Room>().ToArray();
    rooms.Select(room => room.Name).ShouldBe(
      new[] { "Low N/S Passage", "At \"Y2\"", "At Window on Pit" }, ignoreOrder: true);
    var y2 = rooms.Single(room => room.Name == "At \"Y2\"");
    y2.PrimaryDescription.ShouldContain("There is a large \"Y2\"");
    var connections = Project.Current.Elements.OfType<Connection>().ToArray();
    connections.Length.ShouldBe(2);
    connections.Single(connection => connection.GetSourceRoom().Name == "Low N/S Passage")
               .GetTargetRoom().ShouldBeSameAs(y2);
    connections.Single(connection => connection.GetSourceRoom() == y2)
               .GetTargetRoom().Name.ShouldBe("At Window on Pit");
  }

  [Test]
  public async Task CommaQualifiers_RemainDistinctRoomNames_OnRevisit()
  {
    const string firstName = "Maze of Twisty Little Passages, all different";
    const string secondName = "Maze of Twisty Little Passages, all alike";
    await CreateParser().StartCl(new AutomapCanvas(), SettingsFor(
      ">look\n\n" + firstName + "\nA maze.\n\n>e\n\n" + secondName +
      "\nAnother maze.\n\n>w\n\n" + firstName + "\n"));

    var rooms = Project.Current.Elements.OfType<Room>().ToArray();
    rooms.Select(room => room.Name).ShouldBe(new[] { firstName, secondName }, ignoreOrder: true);
    var connection = Project.Current.Elements.OfType<Connection>().ShouldHaveSingleItem();
    connection.GetSourceRoom().Name.ShouldBe(firstName);
    connection.GetTargetRoom().Name.ShouldBe(secondName);
  }

  [Test]
  public async Task Maze_DifferentDescriptionsStillPrompt_AndExactRevisitsReuseTheRoom()
  {
    const string firstDescription = "You are in a maze of twisty little passages, all different.";
    const string secondDescription = "You are in a twisty little maze of passages, all different.";
    var prompts = 0;
    var parser = new Parser(
      (message, title) => throw new AssertionException(title + ": " + message),
      new DelegatePrompts(
        (_, __) => throw new AssertionException("Unexpected same-direction conflict"),
        (description, candidates) => {
          prompts++;
          description.ShouldBe(secondDescription);
          candidates.ShouldHaveSingleItem().PrimaryDescription.ShouldBe(firstDescription);
          return new RoomDisambiguation { NewRoom = true };
        }));
    var settings = SettingsFor(
      ">look\n\nMaze\n" + firstDescription + "\n\n>u\n\nMaze\n" + secondDescription +
      "\n\n>d\n\nMaze\n" + firstDescription + "\n");
    await parser.StartCl(new AutomapCanvas(), settings);

    prompts.ShouldBe(1);
    var rooms = Project.Current.Elements.OfType<Room>().ToArray();
    rooms.Length.ShouldBe(2);
    rooms.ShouldAllBe(room => room.Name == "Maze");
    rooms.Select(room => room.PrimaryDescription)
         .ShouldBe(new[] { firstDescription, secondDescription }, ignoreOrder: true);
    Project.Current.Elements.OfType<Connection>().ShouldHaveSingleItem().IsDangling.ShouldBeFalse();
  }

  [Test]
  public async Task ChangedDescription_ConfirmedAsExistingRoom_IsRecognisedOnLaterVisits()
  {
    const string firstDescription = "A large room with a closed door.";
    const string changedDescription = "A large room with an open door.";
    var prompts = 0;
    var parser = new Parser(
      (message, title) => throw new AssertionException(title + ": " + message),
      new DelegatePrompts(
        (_, __) => throw new AssertionException("Unexpected same-direction conflict"),
        (description, candidates) => {
          prompts++;
          description.ShouldBe(changedDescription);
          return new RoomDisambiguation { Chosen = candidates.ShouldHaveSingleItem() };
        }));
    var settings = SettingsFor(
      ">look\n\nHall\n" + firstDescription + "\n\n>open door\n\nHall\n" + changedDescription +
      "\n\n>look\n\nHall\n" + changedDescription.ToUpperInvariant() +
      "\n\n>look\n\nHall\n" + firstDescription + "\n");
    await parser.StartCl(new AutomapCanvas(), settings);

    prompts.ShouldBe(1);
    Project.Current.Elements.OfType<Room>().ShouldHaveSingleItem().PrimaryDescription.ShouldBe(firstDescription);
  }

  [Test]
  public async Task ChangedTextAfterTheFirstSentence_IsTheSameRoomWithoutAsking()
  {
    // the majority case: the room's opening sentence stays, the state described after it changes
    const string closed = "A large hall with a vaulted ceiling. The oak door is closed.";
    const string open = "A large hall with a vaulted ceiling. The oak door is open, and a draught blows in.";
    var parser = new Parser(
      (message, title) => throw new AssertionException(title + ": " + message),
      new DelegatePrompts(
        (_, __) => throw new AssertionException("Unexpected same-direction conflict"),
        (_, __) => throw new AssertionException("Should not ask which room this is")));
    var settings = SettingsFor(
      ">look\n\nHall\n" + closed + "\n\n>open door\n\n>look\n\nHall\n" + open + "\n");

    await parser.StartCl(new AutomapCanvas(), settings);

    Project.Current.Elements.OfType<Room>().ShouldHaveSingleItem().Name.ShouldBe("Hall");
  }

  [TestCase("A large hall. The door is closed.", "A large hall.")]
  [TestCase("A large hall! The door is closed.", "A large hall!")]
  [TestCase("\"Welcome,\" says the sign. It creaks.", "\"Welcome,\" says the sign.")]
  [TestCase("A hall\nwith a high\n  ceiling. Dusty.", "A hall with a high ceiling.")]
  [TestCase("No full stop at all", "No full stop at all")]
  [TestCase("", "")]
  public void FirstSentence_StopsAtTheFirstSentenceEnd(string description, string expected)
  {
    Parser.FirstSentence(description).ShouldBe(expected);
  }

  [TestCase("n", MappableDirection.North)]
  [TestCase("go to the north", MappableDirection.North)]
  [TestCase("walk east", MappableDirection.East)]
  [TestCase("move west", MappableDirection.West)]
  [TestCase("fore", MappableDirection.North)]
  [TestCase("aft", MappableDirection.South)]
  [TestCase("starboard", MappableDirection.East)]
  [TestCase("port", MappableDirection.West)]
  [TestCase("ne", MappableDirection.NorthEast)]
  [TestCase("nw", MappableDirection.NorthWest)]
  [TestCase("se", MappableDirection.SouthEast)]
  [TestCase("sw", MappableDirection.SouthWest)]
  [TestCase("up", MappableDirection.Up)]
  [TestCase("down", MappableDirection.Down)]
  [TestCase("inside", MappableDirection.In)]
  [TestCase("outside", MappableDirection.Out)]
  public async Task MovementAliases_CreateRealDockedGraph_AndProcessFinalRoomAtEOF(
    string command,
    MappableDirection direction)
  {
    var canvas = new AutomapCanvas();
    var parser = CreateParser();
    await parser.StartCl(
      canvas,
      SettingsFor("Example Game\n\nFirst Room\nA small room.\n\n>" + command + "\n\nSecond Room\nAnother room.\n"));
    var rooms = Project.Current.Elements.OfType<Room>().ToArray();
    rooms.Length.ShouldBe(2);
    rooms.Single(room => room.Name == "First Room").IsStartRoom.ShouldBeTrue();
    var connection = Project.Current.Elements.OfType<Connection>().Single();
    connection.GetSourceRoom(out var port).Name.ShouldBe("First Room");
    port.ShouldBe(CompassPointHelper.GetCompassDirection(direction));
    connection.GetTargetRoom().Name.ShouldBe("Second Room");
    connection.Flow.ShouldBe(ConnectionFlow.TwoWay);
    connection.IsDangling.ShouldBeFalse();
  }

  /// <summary>
  ///   While a game is being played, the interpreter writes the prompt and command (">east") before the game's reply.
  ///   Automap used to read the prompt at the end of the file, assume the command was still to come, and take the
  ///   next line (the blank line before the reply) as the command, so the move was lost and the next room placed
  ///   unconnected. The same code was in the reference app.
  /// </summary>
  [Test]
  public async Task LiveTranscript_CommandWrittenBeforeTheReply_StillConnectsTheRooms()
  {
    var canvas = new AutomapCanvas();
    var parser = CreateParser();
    var settings = SettingsFor("Example Game\n\nFirst Room\nA small room.\n\n>east\n");
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    var run = parser.Start(canvas, settings);
    try
    {
      while (parser.Status != "Automapping is waiting for more text.")
      {
        deadline.Token.ThrowIfCancellationRequested();
        run.IsCompleted.ShouldBeFalse();
        await Task.Delay(10, deadline.Token);
      }

      // The game's reply arrives, then the next prompt with nothing typed yet.
      File.AppendAllText(settings.FileName, "\nSecond Room\nAnother room.\n\n>");

      while (Project.Current.Elements.OfType<Room>().Count() < 2)
      {
        deadline.Token.ThrowIfCancellationRequested();
        run.IsCompleted.ShouldBeFalse();
        await Task.Delay(10, deadline.Token);
      }

      var connection = Project.Current.Elements.OfType<Connection>().Single();
      connection.GetSourceRoom(out var port).Name.ShouldBe("First Room");
      port.ShouldBe(CompassPoint.East);
      connection.GetTargetRoom().Name.ShouldBe("Second Room");
    }
    finally
    {
      parser.Stop();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
    }
  }

  /// <summary>
  ///   Rooms already connected, then the player travels between them another way (here: east, then north). The
  ///   reference re-pointed the connection by renaming the room's shared port, leaving the room with two ports for
  ///   one direction and none for another; the next connection needing that direction crashed with "Sequence
  ///   contains no matching element" (Lee's Hollywood Hijinx transcript).
  /// </summary>
  [Test]
  public void Connect_SameRoomsInANewDirection_ListsBothDirections_AndKeepsEveryPort()
  {
    var canvas = new AutomapCanvas();
    var a = canvas.CreateRoom(null, "A");
    var b = canvas.CreateRoom(a, MappableDirection.East, "B", "B");
    canvas.Connect(a, MappableDirection.East, b, true);

    canvas.Connect(a, MappableDirection.North, b, true);

    // I-053: both ways from A lead to B, so the join lists both; it stays on the side of the first
    var connection = Project.Current.Elements.OfType<Connection>().Single();
    connection.GetSourceRoom(out var port).ShouldBe(a);
    port.ShouldBe(CompassPoint.East);
    connection.StartText.ShouldBe("east / north");
    foreach (var room in new[] { a, b })
    {
      var points = room.PortList.OfType<Room.CompassPort>().Select(p => p.CompassPoint).ToList();
      points.Distinct().Count().ShouldBe(16, room.Name + " lost a port");
      Should.NotThrow(() => room.PortAt(CompassPoint.East));
    }
  }

  [TestCase(false)]
  [TestCase(true)]
  public async Task RevisitingRooms_DoesNotDuplicateGraph_AndReturnTravelMakesConnectionTwoWay(bool twoWay)
  {
    var canvas = new AutomapCanvas();
    var parser = CreateParser();
    await parser.StartCl(
      canvas,
      SettingsFor(
        "Example Game\n\nFirst Room\nA small room.\n\n>e\n\nSecond Room\nAnother room.\n\n>w\n\nFirst Room\nA small room.\n",
        twoWay));
    Project.Current.Elements.OfType<Room>().Count().ShouldBe(2);
    Project.Current.Elements.OfType<Connection>().Single().Flow.ShouldBe(ConnectionFlow.TwoWay);
  }

  [Test]
  public async Task OneWaySettings_ArePreservedThroughSaveLoadAndExport()
  {
    var canvas = new AutomapCanvas();
    await CreateParser().StartCl(
      canvas,
      SettingsFor("Example Game\n\nFirst Room\nA small room.\n\n>e\n\nSecond Room\nAnother room.\n", false));
    Project.Current.Elements.OfType<Connection>().Single().Flow.ShouldBe(ConnectionFlow.OneWay);
    new LegacyMapFileEngine(Project.Current).Save(Files.File("automap.trizbort")).ShouldBeTrue();
    var loaded = new Project();
    PersistenceRegressionTests.Load(loaded, Files.File("automap.trizbort"));
    Project.Current = loaded;
    using (var exporter = new Inform7Exporter())
    {
      var output = exporter.Export();
      output.ShouldContain("First Room");
      output.ShouldContain("Second Room");
      output.ShouldContain("nowhere");
    }

    loaded.Elements.OfType<Connection>().Single().Flow.ShouldBe(ConnectionFlow.OneWay);
  }

  [Test]
  public async Task ObjectRegionAndExitCommands_ModifyCurrentRoomWithoutCreatingRooms()
  {
    var canvas = new AutomapCanvas();
    await CreateParser().StartCl(
      canvas,
      SettingsFor(
        "Example Game\n\nFirst Room\nA small room.\n\n>tb see Key\n>tb see key\n>tb region Forest\n>tb exit north\n>tb noexit north\n"));
    var room = Project.Current.Elements.OfType<Room>().Single();
    room.Objects.ShouldBe("Key");
    room.Region.ShouldBe("Forest");
    Settings.Regions.Count(region => region.RegionName == "Forest").ShouldBe(1);
    Project.Current.Elements.OfType<Connection>().ShouldBeEmpty();
  }

  [Test]
  public async Task FailedMoveDoesNotInventAConnection_TeleportIsJoinedByItsCommand()
  {
    var canvas = new AutomapCanvas();
    await CreateParser().StartCl(
      canvas,
      SettingsFor(
        "Example Game\n\nFirst Room\nA small room.\n\n>e\nYou cannot go that way.\n\n>look\n\nFirst Room\nA small room.\n\n>teleport\n\nDistant Room\nFar away.\n"));
    Project.Current.Elements.OfType<Room>().Select(room => room.Name).ShouldBe(new[] { "First Room", "Distant Room" });
    // I-052: no join for the failed "e"; the teleport is joined, one-way and labelled with the command
    var join = Project.Current.Elements.OfType<Connection>().ShouldHaveSingleItem();
    join.MidText.ShouldBe("teleport");
    join.Flow.ShouldBe(ConnectionFlow.OneWay);
    join.GetSourceRoom().Name.ShouldBe("First Room");
    join.GetTargetRoom().Name.ShouldBe("Distant Room");
  }

  [Test]
  public async Task GuessExits_CreatesDirectionalStubsOnlyWhenEnabled()
  {
    var canvas = new AutomapCanvas();
    await CreateParser().StartCl(
      canvas,
      SettingsFor("Example Game\n\nFirst Room\nExits lead north and east.\n", guess: true));
    var lines = Project.Current.Elements.OfType<Connection>().ToArray();
    lines.Length.ShouldBe(2);
    lines.All(line => line.GetSourceRoom() == line.GetTargetRoom()).ShouldBeTrue();
  }

  [Test]
  public async Task ConsecutiveRuns_DoNotReusePreviousRoomDirectionOrGameTitle()
  {
    var canvas = new AutomapCanvas();
    var parser = CreateParser();
    await parser.StartCl(canvas, SettingsFor("Example Game\n\nFirst Room\nA small room.\n\n>e\n"));
    Project.Current = new Project();
    await parser.StartCl(canvas, SettingsFor("Different Game\n\nNew Room\nA different room.\n"));
    Project.Current.Elements.OfType<Room>().Single().Name.ShouldBe("New Room");
    Project.Current.Elements.OfType<Room>().Single().IsStartRoom.ShouldBeTrue();
    Project.Current.Elements.OfType<Connection>().ShouldBeEmpty();
  }

  [Test]
  public async Task MissingTranscript_ReportsErrorAndDoesNotClaimCompletion()
  {
    string failure = null;
    var parser = new Parser((message, _) => failure = message, NonInteractiveEditorPrompts.Instance);
    var canvas = new AutomapCanvas();
    var settings = AutomapSettings.Default;
    settings.FileName = Files.File("missing.txt");
    await parser.StartCl(canvas, settings);
    failure.ShouldContain("Error opening transcript");
    parser.Status.InWords().ShouldBe("Automapping halted.");
    Project.Current.Elements.ShouldBeEmpty();
  }

  [Test]
  public async Task OneShotReader_CanReadTranscriptSharedForWriting()
  {
    var settings = SettingsFor("Example Game\n\nFirst Room\nA small room.\n");
    using var stream = File.Open(settings.FileName, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

    await CreateParser().StartCl(new AutomapCanvas(), settings);

    Project.Current.Elements.OfType<Room>().Single().Name.ShouldBe("First Room");
  }

  [TestCase(AutomapSameDirectionResult.KeepRoom1)]
  [TestCase(AutomapSameDirectionResult.KeepRoom2)]
  [TestCase(AutomapSameDirectionResult.KeepBoth)]
  public async Task ConflictDecision_UsesChosenRoomAsSourceOfNextMovement(AutomapSameDirectionResult decision)
  {
    var canvas = new AutomapCanvas();
    var first = ProjectRegressionTests.AddRoom("First Room");
    var original = ProjectRegressionTests.AddRoom("Original Room");
    first.Position = Vector.Zero;
    original.Position = new Vector(200, 0);
    ProjectRegressionTests.Connect(first, original);
    var decisions = 0;
    var parser = new Parser(
      (message, _) => throw new AssertionException(message),
      new DelegatePrompts((existing, name) => {
        existing.ShouldBeSameAs(original);
        name.ShouldBe("Replacement Room");
        decisions++;
        return decision;
      }));
    await parser.StartCl(
      canvas,
      SettingsFor(
        "Example Game\n\nFirst Room\nA small room.\n\n>e\n\nReplacement Room\nAnother room.\n\n>n\n\nThird Room\nThird description.\n"));
    decisions.ShouldBe(1);
    var third = Project.Current.Elements.OfType<Room>().Single(room => room.Name == "Third Room");
    var next = Project.Current.Elements.OfType<Connection>().Single(line => line.GetTargetRoom() == third);
    next.GetSourceRoom().Name
        .ShouldBe(decision == AutomapSameDirectionResult.KeepRoom1 ? "Original Room" : "Replacement Room");
    Project.Current.Elements.Contains(original).ShouldBe(decision != AutomapSameDirectionResult.KeepRoom2);
  }

  [Test]
  public async Task LiveReader_CanBeStoppedWhileWaitingForText()
  {
    var canvas = new AutomapCanvas();
    var parser = CreateParser();
    var run = parser.Start(canvas, SettingsFor(""));
    parser.Running.ShouldBeTrue();
    parser.Stop();
    await run.WaitAsync(TimeSpan.FromSeconds(5));
    parser.Running.ShouldBeFalse();
    parser.Status.InWords().ShouldBe("Automap is not running.");
  }

  [Test]
  public async Task LiveReader_CanBeStoppedWhileSingleStepping()
  {
    var canvas = new AutomapCanvas();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var parser = CreateParser();
    var settings = SettingsFor("Example Game\n\nFirst Room\nA small room.\n\n>e\n");
    settings.SingleStep = true;
    var run = parser.Start(canvas, settings);
    try
    {
      while (!parser.Status.InWords().Contains("waiting for you to step"))
      {
        deadline.Token.ThrowIfCancellationRequested();
        run.IsCompleted.ShouldBeFalse();
        await Task.Yield();
      }

      parser.Running.ShouldBeTrue();
    }
    finally
    {
      parser.Stop();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
    }

    parser.Running.ShouldBeFalse();
  }

  [TestCase(false, 0)]
  [TestCase(false, 1)]
  [TestCase(false, 2)]
  [TestCase(true, 0)]
  [TestCase(true, 1)]
  [TestCase(true, 2)]
  public async Task StopDuringSingleStep_PreservesBufferedGraphAndSkipsFollowingCommands(bool oneShot, int roomCount)
  {
    var canvas = new AutomapCanvas();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var parser = CreateParser();
    var settings = SettingsFor(
      "Example Game\n\nFirst Room\nExits lead north and east.\n\nLater Room\nA later description.\n\n" +
      ">tb see Key\n>e\n\nFinal Room\nA final description.\n\n>look\n",
      guess: true);
    settings.SingleStep = true;
    var run = oneShot ? parser.StartCl(canvas, settings) : parser.Start(canvas, settings);
    try
    {
      while (Project.Current.Elements.OfType<Room>().Count() < roomCount)
      {
        await WaitForSingleStep(parser, run, deadline.Token);
        parser.Step();
        await Task.Delay(10, deadline.Token);
      }

      await WaitForSingleStep(parser, run, deadline.Token);
      var engine = new LegacyMapFileEngine(Project.Current);
      var before = Files.File("before-stop.trizbort");
      var after = Files.File("after-stop.trizbort");
      engine.Save(before).ShouldBeTrue();
      parser.Stop();
      // A queued step must not override cancellation.
      parser.Step();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
      engine.Save(after).ShouldBeTrue();
      File.ReadAllText(after).ShouldBe(File.ReadAllText(before));
      parser.Running.ShouldBeFalse();
      parser.Status.InWords().ShouldBe("Automap is not running.");
    }
    finally
    {
      parser.Stop();
      parser.RunToCompletion();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
    }
  }

  private static async Task WaitForSingleStep(Parser parser, Task run, CancellationToken token)
  {
    while (!parser.Status.InWords().Contains("waiting for you to step"))
    {
      token.ThrowIfCancellationRequested();
      run.IsCompleted.ShouldBeFalse();
      await Task.Yield();
    }
  }

  [TestCase(false, AutomapSameDirectionResult.KeepRoom1)]
  [TestCase(false, AutomapSameDirectionResult.KeepRoom2)]
  [TestCase(false, AutomapSameDirectionResult.KeepBoth)]
  [TestCase(true, AutomapSameDirectionResult.KeepRoom1)]
  [TestCase(true, AutomapSameDirectionResult.KeepRoom2)]
  [TestCase(true, AutomapSameDirectionResult.KeepBoth)]
  public async Task StopDuringConflictDecision_DoesNotApplyDecisionOrFollowingCommands(
    bool oneShot,
    AutomapSameDirectionResult decision)
  {
    var canvas = new AutomapCanvas();
    var first = ProjectRegressionTests.AddRoom("First Room");
    var original = ProjectRegressionTests.AddRoom("Original Room");
    ProjectRegressionTests.Connect(first, original);
    var engine = new LegacyMapFileEngine(Project.Current);
    var before = Files.File("before-conflict.trizbort");
    var after = Files.File("after-conflict.trizbort");
    var decisions = 0;
    Parser parser = null;
    parser = new Parser(
      (message, _) => throw new AssertionException(message),
      new DelegatePrompts((_, __) => {
        decisions++;
        engine.Save(before).ShouldBeTrue();
        parser.Stop();
        return decision;
      }));
    var settings = SettingsFor(
      "Example Game\n\nFirst Room\nA small room.\n\n>e\n\nReplacement Room\nAnother room.\n\n" +
      ">tb see Key\n>n\n\nFinal Room\nA final description.\n\n>look\n");
    var run = oneShot ? parser.StartCl(canvas, settings) : parser.Start(canvas, settings);
    try
    {
      await run.WaitAsync(TimeSpan.FromSeconds(5));
      decisions.ShouldBe(1);
      engine.Save(after).ShouldBeTrue();
      File.ReadAllText(after).ShouldBe(File.ReadAllText(before));
      parser.Status.InWords().ShouldBe("Automap is not running.");
      parser.Running.ShouldBeFalse();
    }
    finally
    {
      parser.Stop();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
    }
  }

  [Test]
  public async Task SingleStep_RunToCompletionStillProcessesWholeFileAndClearsRunningState()
  {
    var canvas = new AutomapCanvas();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var parser = CreateParser();
    var settings = SettingsFor("Example Game\n\nFirst Room\nA small room.\n\n>e\n\nSecond Room\nAnother room.\n");
    settings.SingleStep = true;
    var run = parser.StartCl(canvas, settings);
    try
    {
      await WaitForSingleStep(parser, run, deadline.Token);
      parser.Running.ShouldBeTrue();
      parser.RunToCompletion();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
      Project.Current.Elements.OfType<Room>().Select(room => room.Name).ShouldBe(new[] { "First Room", "Second Room" });
      Project.Current.Elements.OfType<Connection>().Count().ShouldBe(1);
      parser.Running.ShouldBeFalse();
      parser.Status.InWords().ShouldBe("Automapping has completed.");
    }
    finally
    {
      parser.Stop();
      parser.RunToCompletion();
      await run.WaitAsync(TimeSpan.FromSeconds(5));
    }
  }

  [TestCase("version", true)]
  [TestCase("VERSION", true)]
  [TestCase("about", true)]
  [TestCase("e", false)]
  [TestCase("restart", false)]
  [TestCase("", false)]
  public void PrintsBanner_KnowsTheCommandsThatShowTheBanner(string command, bool expected)
  {
    Parser.PrintsBanner(command).ShouldBe(expected);
  }

  [Test]
  public async Task SecondSession_StartsFromAFirstRoomThatWasAlreadyOnTheMap()
  {
    // PR #26 review: the first room was only remembered when automap made it
    var cottage = ProjectRegressionTests.AddRoom("Cottage");
    cottage.AddDescription("A small cottage.");
    var canvas = new AutomapCanvas();
    await CreateParser().StartCl(
      canvas,
      SettingsFor(
        "Here begins a transcript of interaction with\n\nTest Game\nRelease 1 / Serial number 1\n\n>look\n\nCottage\nA small cottage.\n\n>e\n\nLane\nA muddy lane.\n\n>quit\n\nHere begins a transcript of interaction with\n\nTest Game\nRelease 1 / Serial number 1\n\n>n\n\nGarden\nA small garden.\n"));

    var garden = Project.Current.Elements.OfType<Room>().Single(room => room.Name == "Garden");
    Project.Current.Elements.OfType<Connection>().ShouldContain(connection =>
      connection.GetSourceRoom() == cottage && connection.GetTargetRoom() == garden);
  }

  [Test]
  public async Task PeekingReader_PreservesLookaheadOrderAndEOF_ForSyncAndAsyncReads()
  {
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes("first\nsecond\nthird"));
    using var reader = new PeekingStreamReader(stream);
    reader.PeekReadLine().ShouldBe("first");
    reader.PeekReadLine().ShouldBe("second");
    reader.ReadLine().ShouldBe("first");
    (await reader.ReadLineAsync()).ShouldBe("second");
    reader.ReadLine().ShouldBe("third");
    reader.PeekReadLine().ShouldBeNull();
    reader.ReadLine().ShouldBeNull();
  }

  [Test]
  public async Task PeekingReader_AsyncReadsWithNothingQueued_ReadTheStream()
  {
    // PR #26 review: an override calling base.ReadLineAsync with nothing queued could recurse
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes("first\nsecond\nthird"));
    using var reader = new PeekingStreamReader(stream);
    (await reader.ReadLineAsync(CancellationToken.None)).ShouldBe("first");
    (await reader.ReadLineAsync()).ShouldBe("second");
    (await reader.IsAtEndAsync()).ShouldBeFalse();
    (await reader.ReadLineAsync(CancellationToken.None)).ShouldBe("third");
    (await reader.IsAtEndAsync()).ShouldBeTrue();
    (await reader.ReadLineAsync(CancellationToken.None)).ShouldBeNull();
  }

  private static IEnumerable<TestCaseData> ReplacementCases()
  {
    foreach (var oldOneShot in new[] { false, true })
      foreach (var explicitStop in new[] { false, true })
        for (var mode = 0; mode < 5; mode++)
          yield return new TestCaseData(oldOneShot, explicitStop, mode);
  }

  // waits on the automap thread to finish cleaning up; too slow to rely on with a busy build agent
  [Category("InternalOnly")]
  [TestCaseSource(nameof(ReplacementCases))]
  public async Task ReplacingCanceledRun_OldCleanupPreservesReplacementStatusAndToken(
    bool oldOneShot,
    bool explicitStop,
    int replacementMode)
  {
    var canvas = new AutomapCanvas();
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    var errors = new List<string>();
    var parser = new Parser(
      (message, _) => errors.Add(message),
      new DelegatePrompts((_, __) => throw new AssertionException("Unexpected ambiguity")));
    var settings = SettingsFor("Old Game\n\nOld Room\nAn old description.\n\n>look\n");
    settings.SingleStep = true;
    var oldRun = oldOneShot ? parser.StartCl(canvas, settings) : parser.Start(canvas, settings);
    var replacement = Task.CompletedTask;
    try
    {
      await WaitForSingleStep(parser, oldRun, deadline.Token);
      if (explicitStop) parser.Stop();
      var next = SettingsFor(replacementMode == 4 ? "New Game\n\nNew Room\nA new description.\n" : "");
      if (replacementMode == 2 || replacementMode == 3) next.FileName = Files.File("missing.txt");
      next.SingleStep = replacementMode == 4;
      replacement = replacementMode == 0 || replacementMode == 2
        ? parser.Start(canvas, next)
        : parser.StartCl(canvas, next);
      // A single-step replacement moves on from "has started" to "waiting for you to step" by itself, sooner or later
      // depending on the machine. Let it settle first, so the check below only catches the old run's cleanup.
      if (replacementMode == 4) await WaitForSingleStep(parser, replacement, deadline.Token);
      var status = parser.Status;
      var running = parser.Running;
      await oldRun.WaitAsync(TimeSpan.FromSeconds(5));
      if (replacementMode == 0 && running)
      {
        new[] { "Automapping is processing the transcript.", "Automapping is waiting for more text." }
          .Contains(parser.Status)
          .ShouldBeTrue(parser.Status);
        parser.Running.ShouldBeTrue();
      }
      else if (replacementMode == 4)
      {
        parser.Status.InWords().ShouldBe(status);
        parser.Running.ShouldBe(running);
      }

      if (replacementMode is >= 1 and <= 3)
        await replacement.WaitAsync(TimeSpan.FromSeconds(5));

      Project.Current.Elements.ShouldBeEmpty();
      errors.Count.ShouldBe(replacementMode == 2 || replacementMode == 3 ? 1 : 0);
      if (replacementMode == 1) parser.Status.InWords().ShouldBe("Automapping has completed.");
      if (replacementMode == 2 || replacementMode == 3) parser.Status.InWords().ShouldBe("Automapping halted.");
      if (replacementMode == 0)
      {
        parser.Stop();
        await replacement.WaitAsync(TimeSpan.FromSeconds(5));
        parser.Status.InWords().ShouldBe("Automap is not running.");
      }
      else if (replacementMode == 4)
      {
        parser.RunToCompletion();
        await replacement.WaitAsync(TimeSpan.FromSeconds(5));
        Project.Current.Elements.OfType<Room>().Single().Name.ShouldBe("New Room");
        parser.Status.InWords().ShouldBe("Automapping has completed.");
      }

      parser.Running.ShouldBeFalse();
    }
    finally
    {
      parser.Stop();
      parser.RunToCompletion();
      await Task.WhenAll(oldRun, replacement).WaitAsync(TimeSpan.FromSeconds(5));
    }
  }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Trizbort.Automap.Utility;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Editor;
using Trizbort.Setup;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Automap;

public sealed class Automap : IAutomapController
{
  private readonly Action<UiText, UiText> _reportError;
  public bool UseDottedConnection { get; set; }


  private async Task WaitForStep(CancellationToken token)
  {
    token.ThrowIfCancellationRequested();
    // for diagnostic purposes, allow single stepping
    if (!_settings.SingleStep) return;

    if (_stepNow)
    {
      _stepNow = false;
      return;
    }

    Status = new UiText("automap.status.stepping");
    while (!_stepNow) await Task.Delay(50, token);
    token.ThrowIfCancellationRequested();
    _stepNow = false;
  }

  /// <summary>
  ///   When playing move by move, wait before the player's next command until <see cref="PlayNextMove" /> or
  ///   <see cref="PlayToEnd" />. The map and the transcript read so far are up to date while it waits.
  /// </summary>
  private async Task<bool> WaitForNextMove(string command, CancellationToken token)
  {
    token.ThrowIfCancellationRequested();
    if (Volatile.Read(ref _movesBack) > 0) return true;
    if (!_moveByMove) return false;
    // the game went on while automap waited at the end of the transcript: it's being played now
    var live = _waitedForGame;
    _waitedForGame = false;
    if (TakeMove()) return false;

    NextCommand = command;
    GameWentOn = live;
    Status = live
      ? string.IsNullOrWhiteSpace(command)
        ? new UiText("automap.status.gameWentOnNext")
        : new UiText("automap.status.gameWentOn", command)
      : string.IsNullOrWhiteSpace(command)
        ? new UiText("automap.status.paused")
        : new UiText("automap.status.pausedBefore", command);
    while (_moveByMove && !TakeMove())
    {
      if (Volatile.Read(ref _movesBack) > 0)
      {
        GameWentOn = false;
        return true;
      }

      await Task.Delay(50, token);
    }

    token.ThrowIfCancellationRequested();
    GameWentOn = false;
    NextCommand = null;
    Status = new UiText("automap.status.processing");
    return false;
  }

  /// <summary>Where automap was when it stopped before a command: enough to go back there and play on.</summary>
  private sealed record MovePoint(int LinesRead, int ScreenLines, Room Room, string Command, bool SeenCommand,
    IReadOnlyList<DoneInRoom> DoneHere, Arrival Arrival);

  private readonly List<MovePoint> _movePoints = new();
  private int _movesBack;
  private int _linesRead;

  /// <summary>Notes the place before a command, unless it is the place automap has just gone back to.</summary>
  private void NoteMovePoint(string command)
  {
    if (_movePoints.Count > 0 && _movePoints[^1].LinesRead == _linesRead) return;
    int screen;
    lock (_screen) screen = _screen.Count;
    _movePoints.Add(new MovePoint(_linesRead, screen, _lastKnownRoom, command, _seenCommand, _doneHere.ToList(),
      _arrival));
  }

  /// <summary>
  ///   Goes back the asked-for number of moves: the transcript is read again from that point, the map is left as it
  ///   is, and automap waits there. Returns the command it waits before.
  /// </summary>
  private async Task<(string Command, PeekingStreamReader Reader, Stream Stream)> GoBackAsync(
    PeekingStreamReader reader, Stream stream, CancellationToken token, bool fromTheEnd = false)
  {
    var back = Interlocked.Exchange(ref _movesBack, 0);
    // the last point is the one automap is waiting at now, unless it is waiting at the end of the transcript for the
    // game to go on, past the last move it played
    var target = Math.Max(0, _movePoints.Count - (fromTheEnd ? 0 : 1) - back);
    var point = _movePoints[target];
    _movePoints.RemoveRange(target + 1, _movePoints.Count - target - 1);

    reader.Dispose();
    stream.Dispose();
    stream = File.Open(_settings.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    reader = new PeekingStreamReader(stream);
    for (var i = 0; i < point.LinesRead; i++)
      if (await reader.ReadLineAsync(token) == null)
        break;
    _linesRead = point.LinesRead;

    lock (_screen)
      if (_screen.Count > point.ScreenLines)
        _screen.RemoveRange(point.ScreenLines, _screen.Count - point.ScreenLines);
    ScreenChanged?.Invoke();

    // the map stays as it is; automap carries on from the room it was in then, if it's still there
    _lastKnownRoom = point.Room == null ? RoomOnScreenBefore(point.ScreenLines) : _canvas.ResolveRoom(point.Room);
    // and the map shows that room as the one you're in again
    if (_lastKnownRoom != null) _canvas.FollowRoom(_lastKnownRoom);
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    _pendingStubRemoval = null;
    _seenCommand = point.SeenCommand;
    // what was done in the room before then ("pull first peg"), and how the player came into it, as they were
    _doneHere.Clear();
    _doneHere.AddRange(point.DoneHere);
    _arrival = point.Arrival;
    _moveByMove = true;
    Volatile.Write(ref _movesToPlay, 0);

    Trace("Automap: went back to before \"{0}\".", point.Command);
    return (point.Command, reader, stream);
  }

  /// <summary>
  ///   The room the transcript last named before the screen line <paramref name="count" />, when only one room on the
  ///   map has that name: where the player was at a move automap skipped past, carrying on from the end.
  /// </summary>
  private Room RoomOnScreenBefore(int count)
  {
    lock (_screen)
      for (var i = Math.Min(count, _screen.Count) - 1; i >= 0; i--)
      {
        var line = _screen[i];
        if (IsPrompt(line, out _) || string.IsNullOrWhiteSpace(line)) continue;
        var room = _canvas.OnlyRoomNamed(line);
        if (room != null) return room;
      }

    return null;
  }

  private bool TakeMove()
  {
    while (true)
    {
      var moves = Volatile.Read(ref _movesToPlay);
      if (moves <= 0) return false;
      if (Interlocked.CompareExchange(ref _movesToPlay, moves - 1, moves) == moves) return true;
    }
  }

  private void AddScreenLine(string line)
  {
    lock (_screen) _screen.Add(line ?? string.Empty);
    ScreenChanged?.Invoke();
  }

  private async Task<string> WaitForNewLine(
    TextReader reader,
    CancellationToken cancellationToken)
  {
    while (true)
    {
      cancellationToken.ThrowIfCancellationRequested();

      var line = await reader.ReadLineAsync(cancellationToken);

      if (line is not null)
      {
        _linesRead++;
        return line;
      }

      // asked to go back a move while waiting for the game to go on: null tells the caller to go back
      if (Volatile.Read(ref _movesBack) > 0)
      {
        if (_movePoints.Count > 0) return null;
        Volatile.Write(ref _movesBack, 0);
      }

      Status = new UiText("automap.status.waitingForText");
      _waitedForGame = true;

      await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
    }
  }
  
  internal bool IsPrompt(string line, out string typedCommand)
  {
    if (line == null)
    {
      typedCommand = null;
      return false;
    }

    foreach (var promptMarker in _promptMarkers)
    {
      var startIndex = line.LastIndexOf(promptMarker);
      if (startIndex != -1 && startIndex < MaxCharactersBeforePrompt)
      {
        var command = line.Substring(startIndex + promptMarker.Length);
        typedCommand = command.Trim();
        return true;
      }
    }

    typedCommand = null;
    return false;
  }

  internal bool ExtractRoomName(string line, string previousLine, out string name)
  {
    name = null;

    string unused;
    if (previousLine != null && previousLine.Trim().Length > 0 && !IsPrompt(previousLine, out unused))
    {
      // the preceeding line, if any, must be blank, or a prompt
      SetFailureReason("the previous line, if any, must be blank or a prompt");
      return false;
    }

    if (string.IsNullOrEmpty(line))
    {
      // blank lines clearly aren't room names
      SetFailureReason("the line is blank");
      return false;
    }

    // look for leading whitespace
    if (line.TrimStart().Length != line.Length)
    {
      // lines which start with whitespace aren't room names
      SetFailureReason("the line starts with whitespace");
      return false;
    }

    // trim whitespace
    line = line.Trim();
    if (line.Length == 0)
    {
      // we just ran out of line
      SetFailureReason("the line only contains whitespace");
      return false;
    }

    //      if (!char.IsLetterOrDigit(line[line.Length - 1]))
    //      {
    //        // the last character of the room name must be a number or a letter
    //        SetFailureReason("the line didn't end with a letter or a number");
    //        return false;
    //      }

    // strip suffixes such as those in "Bedroom, on the bed" or "Bedroom (on the bed)" or "Bedroom - on the bed"
    bool strippedSuffix;
    do
    {
      strippedSuffix = false;
      foreach (var decorativeSuffixMarker in _roomDecorativeSuffixMarkers)
      {
        var indexOfMarker = FindDecorativeSuffix(line, decorativeSuffixMarker);
        if (indexOfMarker >= 0)
        {
          var suffixLength = line.Length - indexOfMarker;
          if (suffixLength > 30)
          {
            // this looks more like punctuation in a sentence, not a suffix
            SetFailureReason("this line looks more like a sentence");
            return false;
          }

          line = line.Substring(0, indexOfMarker);
          strippedSuffix = true;
          break;
        }
      }
    } while (strippedSuffix);

    // swallow any leading/trailing whitespace we just made
    line = line.Trim();
    if (line.Length == 0)
    {
      // we just ran out of line
      SetFailureReason("after stripping suffixes from the line, it was blank");
      return false;
    }

    if (line.Count(character => character == '"') % 2 != 0)
    {
      SetFailureReason("the line contains unmatched quotation marks");
      return false;
    }

    var unquotedLine = line.Trim('"');
    if (unquotedLine.Length == 0 || !char.IsLetterOrDigit(unquotedLine[unquotedLine.Length - 1]))
    {
      // the last character of the room description must be a number or a letter
      SetFailureReason("after stripping suffixes from the line, it didn't end with a letter or a number");
      return false;
    }

    if (!char.IsLetterOrDigit(unquotedLine[0]))
    {
      // the first character of the room description must be a number or a letter
      SetFailureReason("the line must start with a letter or a number");
      return false;
    }

    if (!StartsWithCapitalOrNonLetter(unquotedLine))
    {
      // if the first character of the room description is a letter, it must be capitalised
      SetFailureReason("the line starts with a letter, but it isn't capitalised");
      return false;
    }

    // now verify each word of the room name
    var words = line.Split(_wordSeparators, StringSplitOptions.RemoveEmptyEntries);
    if (words.Length < 1)
    {
      // we must have some words
      SetFailureReason("there are no words on the line");
      return false;
    }

    var maxWordLength = 0;
    var wordCountWithAllCaps = 0;
    var hasGridReference = false;
    var inCommaQualifier = false;
    foreach (var rawWord in words)
    {
      var word = rawWord.Trim('"');
      // a dash between words, as in "Hall - Upstairs", kept because the text after it is capitalised
      if (word == "-") continue;

      if (!IsRoomDescriptionWord(word))
      {
        // all words must look room description esque for this to be a room name
        SetFailureReason(
          "the word \"{0}\" doesn't look like a room description word{1}{2}{3}",
          word,
          HaveFailureReason() ? " (" : string.Empty,
          GetFailureReason(),
          HaveFailureReason() ? ")" : string.Empty);
        return false;
      }

      if (!inCommaQualifier && !StartsWithCapitalOrNonLetter(word) && word.Length >= 4)
      {
        // all longish words must start with a capital or non letter.
        SetFailureReason(
          "all words longer than {0} letters, such as \"{1}\", must start with a capital or non letter",
          4,
          word);
        return false;
      }

      maxWordLength = Math.Max(maxWordLength, word.Length);
      if (IsAllCaps(word)) ++wordCountWithAllCaps;
      hasGridReference |= IsGridReference(word);
      inCommaQualifier |= word.Contains(',');
    }

    if (words.Length > 1 && maxWordLength < 3 && !hasGridReference)
    {
      // we must have at least one word over n letters long
      SetFailureReason("there must be at least {0} word(s) over {1} letter(s) long", 1, 3);
      return false;
    }

    if (wordCountWithAllCaps == words.Length)
    {
      // at least one word must not be all caps
      SetFailureReason("at least one word must not be all caps");
      return false;
    }

    ClearFailureReason();
    name = line;
    return true;
  }

  private bool IsRoomDescriptionWord(string word)
  {
    if (string.IsNullOrEmpty(word))
    {
      // there must be a word
      SetFailureReason("the word contains no text");
      return false;
    }

    if (!char.IsLetterOrDigit(word[0]) && word[0] != '#')
    {
      // the first character must be a letter or a digit
      SetFailureReason("the word must begin with a letter or a digit");
      return false;
    }

    ClearFailureReason();
    return true;
  }

  /// <summary>
  ///   A comma introduces decoration only for a lower-case location phrase such as "on the bed".
  ///   Other comma qualifiers belong to the name; a dash still introduces decoration when followed by lower case.
  /// </summary>
  private static int FindDecorativeSuffix(string line, string marker)
  {
    var lowerCaseOnly = marker == " - ";
    var index = line.IndexOf(marker, StringComparison.Ordinal);
    if (marker == ",")
    {
      while (index >= 0)
      {
        var words = line.Substring(index + 1).Split(_wordSeparators, StringSplitOptions.RemoveEmptyEntries);
        // Keep the existing sentence guard for long lower-case continuations of wrapped prose.
        if (line.Length - index > 30 && words.Length > 0 && char.IsLower(words[0][0]))
          return index;
        if (words.Length >= 3 &&
            words[0] is "on" or "in" or "under" or "inside" or "outside" or "by" or "near" or "at" or
              "behind" or "beneath" or "above" or "below" &&
            words[1] is "the" or "a" or "an")
          return index;
        index = line.IndexOf(marker, index + marker.Length, StringComparison.Ordinal);
      }

      return -1;
    }

    while (index >= 0 && lowerCaseOnly)
    {
      var after = line.Substring(index + marker.Length).TrimStart();
      if (after.Length == 0 || !(char.IsUpper(after[0]) || char.IsDigit(after[0]))) break;
      index = line.IndexOf(marker, index + marker.Length, StringComparison.Ordinal);
    }

    return index;
  }

  /// <summary>A line that only appears when a game (or its transcript) starts: Infocom/Frotz and Inform banners.</summary>
  internal static bool IsSessionStartLine(string line)
  {
    if (string.IsNullOrWhiteSpace(line)) return false;
    return System.Text.RegularExpressions.Regex.IsMatch(
      line,
      @"^\s*(Here begins a transcript of interaction with|Start of a transcript of)\b|\bRelease \d+ / Serial number \d+",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
  }

  /// <summary>The line a transcript file starts with (Infocom/Frotz, Inform).</summary>
  internal static bool IsTranscriptStartLine(string line)
  {
    if (string.IsNullOrWhiteSpace(line)) return false;
    return System.Text.RegularExpressions.Regex.IsMatch(
      line,
      @"^\s*(Here begins a transcript of interaction with|Start of a transcript of)\b",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
  }

  private static readonly string[] _bannerCommands = { "version", "about", "info", "credits", "help", "license", "licence" };

  /// <summary>Commands that print the game's banner without starting the game again.</summary>
  internal static bool PrintsBanner(string command)
  {
    if (string.IsNullOrWhiteSpace(command)) return false;
    var firstWord = command.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
    return _bannerCommands.Contains(firstWord, StringComparer.OrdinalIgnoreCase);
  }

  private void StartedAgain()
  {
    Trace("Automap: the game started again; back in the first room.");
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    _pendingStubRemoval = null;
    _seenCommand = false;
    var start = _startRoom != null ? _canvas.ResolveRoom(_startRoom) : null;
    _lastKnownRoom = start;
    if (start != null) _canvas.FollowRoom(start);
  }

  /// <summary>
  ///   True when the paragraph after a heading reads like a game's opening banner rather than a room description
  ///   (release, serial number, copyright, "interactive fiction", "by Author").
  /// </summary>
  internal static bool LooksLikeBanner(string paragraph)
  {
    if (string.IsNullOrWhiteSpace(paragraph)) return false;
    return System.Text.RegularExpressions.Regex.IsMatch(
      paragraph,
      @"\b(release|serial number|copyright|interactive fiction|trademark|inform)\b|\(c\)|©",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant) ||
      System.Text.RegularExpressions.Regex.IsMatch(paragraph, @"\bby [A-Z]");
  }

  private bool StartsWithCapitalOrNonLetter(string word)
  {
    if (string.IsNullOrEmpty(word))
      // there must be a word
      return false;
    if (char.IsLetter(word[0]) && !char.IsUpper(word[0]))
      // if it starts with a letter, it must start with a capital letter
      return false;
    return true;
  }

  private bool IsAllCaps(string word)
  {
    // a grid reference such as "Y2" (Colossal Cave) is a name, not shouting
    if (IsGridReference(word)) return false;
    return word.ToUpper() == word;
  }

  private static bool IsGridReference(string word)
  {
    return word.Count(char.IsLetter) == 1 && word.Any(char.IsDigit);
  }

  internal bool ExtractParagraph(List<string> lines, int lineIndex, out string paragraph)
  {
    paragraph = null;
    while (lineIndex < lines.Count)
    {
      var line = lines[lineIndex].Trim();
      if (line == "[Previous turn undone.]")
      {
        // Ignore undo reports. This will have the effect of making this room
        // look like a non-verbose room.
        ++lineIndex;
        continue;
      }

      if (line.Length == 0)
        // we hit a blank line; give up
        break;

      string unused;
      if (IsPrompt(line, out unused) || ExtractRoomName(line, lineIndex > 0 ? lines[lineIndex - 1] : null, out unused))
        // we hit a prompt or a room name; give up
        break;

      if (paragraph == null)
        paragraph = line;
      else
        paragraph = string.Format("{0} {1}", paragraph, line);

      if (line.Length < 65)
        // we hit a short line; assume the end of the paragraph
        break;

      ++lineIndex;
    }

    return paragraph != null;
  }

  private async Task<Room> FindRoomAsync(
    string roomName,
    string roomDescription,
    string line,
    CancellationToken token)
  {
    // copies of rooms (portals, a moving room's stops) are found by the map, not by name
    var result = _canvas.FindRooms(roomName, roomDescription, (n, d, r) => r.IsReference ? false : Match(r, n, d));
    IReadOnlyList<Room> maybes = result.Maybes;
    if (result.Certain != null)
    {
      // a maze of rooms all alike ("Maze", "You are in a maze of twisty little passages, all alike."): the name and
      // description fit them all, so they don't say which. The map would have (VariantRoom); it doesn't, so it's
      // one of them, or a new one
      // Not verbose, a heading alone fits every room with its name: several of them (a maze, or two rooms the game
      // calls the same) aren't one room, so automap asks, unless the player hasn't moved
      var alike = _settings.VerboseTranscript ? AllAlike(roomName, roomDescription) : Named(roomName);
      if (alike.Count < 2) return result.Certain;
      if (_lastMoveDirection == null && _lastJourneyCommand == null && _lastKnownRoom != null &&
          alike.Contains(_lastKnownRoom))
        return _lastKnownRoom;
      maybes = alike;
      Trace("{0}: {1} rooms are all alike; the map doesn't say which this is.", FormatTranscriptLineForDisplay(line),
        alike.Count);
    }

    if (maybes == null || maybes.Count == 0) return null;
    // the game tells the rooms with this name apart by their descriptions (the maze of passages all different, each
    // described its own way): a description none of them has is another of them, not one described differently
    if (result.Certain == null && ToldApartByDescription(maybes, roomDescription))
    {
      Trace("{0}: {1} rooms with this name are each described their own way, and none like this: a new room.",
        FormatTranscriptLineForDisplay(line), maybes.Count);
      return null;
    }

    if (_settings.BestGuessWhichRoom) return Guess(maybes, roomDescription);
    if (maybes.Count == 1 && (string.IsNullOrEmpty(roomDescription) || maybes[0].PrimaryDescription == null))
      return maybes[0];

    _askedWhichRoom = true;
    var choice = await Prompts.DisambiguateRoomAsync(line, roomDescription, maybes, token);
    token.ThrowIfCancellationRequested();
    return Answered(choice);
  }

  /// <summary>
  ///   Whether the game tells <paramref name="candidates" /> apart by their descriptions, and
  ///   <paramref name="roomDescription" /> is none of them: three or more rooms with one name, each described, each
  ///   differently, and none the way the game describes this one. (One or two, the Twopit Room once the beanstalk
  ///   grows, are still asked about: it may be one of them at another time.)
  /// </summary>
  private static bool ToldApartByDescription(IReadOnlyList<Room> candidates, string roomDescription)
  {
    if (candidates.Count < 3 || string.IsNullOrWhiteSpace(roomDescription)) return false;
    var known = candidates.Select(room => room.PrimaryDescription).ToList();
    if (known.Any(string.IsNullOrWhiteSpace)) return false;
    if (known.Distinct(StringComparer.OrdinalIgnoreCase).Count() != known.Count) return false;
    return !candidates.Any(room => room.Descriptions.Any(description => SameFirstSentence(description, roomDescription)));
  }

  /// <summary>The rooms with the heading's name (not copies).</summary>
  private List<Room> Named(string roomName)
  {
    var named = new List<Room>();
    _canvas.FindRooms(roomName, null, (name, _, room) =>
    {
      if (!room.IsReference && room.Name == name) named.Add(room);
      return false;
    });
    return named;
  }

  /// <summary>
  ///   The rooms the heading and the game's description both fit, in a verbose transcript: more than one is a maze of
  ///   rooms all alike.
  /// </summary>
  private List<Room> AllAlike(string roomName, string roomDescription)
  {
    var alike = new List<Room>();
    if (!_settings.VerboseTranscript || string.IsNullOrWhiteSpace(roomDescription)) return alike;
    _canvas.FindRooms(roomName, roomDescription, (name, description, room) =>
    {
      if (!room.IsReference && Match(room, name, description) == true) alike.Add(room);
      return false;
    });
    return alike;
  }

  /// <summary>
  ///   The user's answer: the room chosen, or null for a new room, or for nothing (the heading is then skipped).
  ///   "Don't ask again" makes automap make a best guess from then on (<see cref="Guess" />), until the user turns
  ///   <see cref="BestGuessWhichRoom" /> off again.
  /// </summary>
  private Room Answered(RoomDisambiguation choice)
  {
    if (choice.AutoChooseRest) _settings.BestGuessWhichRoom = true;
    if (choice.Skip)
    {
      _skipHeading = true;
      return null;
    }

    return choice.NewRoom || choice.Chosen == null ? null : _canvas.ResolveRoom(choice.Chosen);
  }

  /// <summary>
  ///   Automap's guess, once the user has said not to ask: staying put (no move), the room the player is in; moving
  ///   on, the room whose description starts the same way, or, when the game shows a description none of them has,
  ///   a new room; otherwise the first.
  /// </summary>
  private Room Guess(IReadOnlyList<Room> candidates, string roomDescription)
  {
    if (candidates == null || candidates.Count == 0) return null;
    var here = _lastKnownRoom;
    if (_lastMoveDirection == null) return here != null && candidates.Contains(here) ? here : candidates[0];
    var described = candidates.Where(room =>
      room.Descriptions.Any(known => SameFirstSentence(known, roomDescription))).Take(2).ToList();
    // one of a maze of rooms all alike, by a way not on the map: a new room, not the first of them
    if (described.Count > 1) return null;
    if (described.Count == 1) return described[0];
    return string.IsNullOrWhiteSpace(roomDescription) ? candidates[0] : null;
  }

  /// <summary>The user cancelled "which room?": nothing is mapped for this heading.</summary>
  private bool _skipHeading;

  /// <summary>
  ///   The user said to map nothing for this heading (Cancel): don't join the next room from the wrong one.
  /// </summary>
  private void SkipHeading(string line)
  {
    _skipHeading = false;
    _lastKnownRoom = null;
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    Trace("{0}: skipped, as the user asked.", FormatTranscriptLineForDisplay(line));
  }

  /// <summary>
  ///   The user cancelled "that way led somewhere else before" for a room already on the map: the way isn't joined,
  ///   but automap knows the player is in <paramref name="room" />, and maps on from there.
  /// </summary>
  private void StayInWithoutJoining(Room room, string line)
  {
    room = _canvas.ResolveRoom(room);
    _skipHeading = false;
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    _pendingStubRemoval = null;
    if (room == null)
    {
      SkipHeading(line);
      return;
    }

    NowInRoom(room);
    Trace("{0}: not joined, as the user asked; in {1}.", FormatTranscriptLineForDisplay(line), room.Name);
  }

  /// <summary>
  ///   A room automap knows the player is in, but that isn't on the map: the user cancelled the question about it.
  ///   <see cref="AddCurrentRoomAsync" /> puts it there.
  /// </summary>
  private sealed record UnmappedRoom(string Name, string Description, Room From, MappableDirection? Direction,
    string Line);

  private UnmappedRoom _notOnMap;

  /// <summary>
  ///   The user cancelled the question about a new room: nothing is mapped, but automap knows the player is in it.
  /// </summary>
  private void NotOnTheMap(string roomName, string roomDescription, string line)
  {
    _notOnMap = new UnmappedRoom(roomName, roomDescription, _lastKnownRoom, _lastMoveDirection, line);
    SkipHeading(line);
    Trace("{0}: in {1}, which isn't on the map.", FormatTranscriptLineForDisplay(line), roomName);
  }

  /// <summary>Not moving ("look"), and the heading is the room not on the map that the player is in.</summary>
  private bool StillNotOnTheMap(string roomName, string roomDescription) =>
    _notOnMap != null && _lastKnownRoom == null && _lastMoveDirection == null && _lastJourneyCommand == null &&
    NamedAs(_notOnMap.Name, roomName) &&
    (string.IsNullOrWhiteSpace(roomDescription) || string.IsNullOrWhiteSpace(_notOnMap.Description) ||
     SameFirstSentence(_notOnMap.Description, roomDescription));

  /// <summary>The room the player is in when it isn't on the map (the user cancelled the question about it).</summary>
  public string RoomNotOnMap => CurrentRoom == null ? _notOnMap?.Name : null;

  /// <summary>Whether there's a room the player is in that isn't on the map, for <see cref="AddCurrentRoomAsync" />.</summary>
  public bool CanAddCurrentRoom => Running && RoomNotOnMap != null;

  /// <summary>
  ///   Add Current Room: puts the room the player is in, which isn't on the map, beside the room they came from (not
  ///   joined: the user cancelled the question about the way), and carries on from there. One undo step.
  /// </summary>
  public async Task<bool> AddCurrentRoomAsync()
  {
    if (!CanAddCurrentRoom) return false;
    var unmapped = _notOnMap;
    var from = unmapped.From == null ? null : _canvas.ResolveRoom(unmapped.From);
    Room room;
    using (await BeginBatchAsync(new UiText("undo.automapAdd", unmapped.Name), CancellationToken.None))
    {
      room = from != null && unmapped.Direction != null
        ? _canvas.CreateRoom(from, unmapped.Direction.Value, unmapped.Name, unmapped.Line)
        : _canvas.CreateRoom(from, unmapped.Name);
      room.AddDescription(unmapped.Description);
      DeduceExitsFromDescription(room, unmapped.Description);
    }

    _notOnMap = null;
    _doneHere.Clear();
    NowInRoom(room);
    Status = new UiText("automap.status.youreIn", room.Name);
    return true;
  }

  /// <summary>The user was asked which room a heading meant, by <see cref="FindRoomAsync" />.</summary>
  private bool _askedWhichRoom;

  private bool? Match(Room room, string name, string description)
  {
    if (room == null)
      // never match a null room; this shouldn't happen anyway
      return false;
    if (room.Name != name) return false;

    if (!_settings.VerboseTranscript)
      // transcript is not verbose;
      // must assume room with same name is same room,
      // otherwise the user has to disambiguate potentially without descriptions, and very frequently.
      return true;

    if (string.IsNullOrEmpty(description))
      // a brief revisit (name only): it may be this room; a single candidate is taken as it
      return null;

    if (room.Descriptions.Any(known => SameFirstSentence(known, description)))
      // the descriptions start the same way; they're the same room. Only the first sentence counts: games add
      // changing text after it ("The door is open.", an object you dropped), which doesn't make it another room.
      return true;

    // the descriptions don't match; they may or may not be the same room
    return null;
  }

  // what the game says is lying about, after a room's description or alone in brief mode: "There is an enormous clam
  // here with its shell tightly closed.", "You can see a lamp here.", "There is a shiny brass lamp nearby.", "A three foot
  // black rod with a rusty star on an end lies nearby."
  private static readonly Regex _lyingAbout = new(
    @"^(?:(?:There\s+(?:is|are)\b.*\b(?:here|nearby)\b)|(?:There\s+(?:is|are)\s+(?:a|an|some)\s+.*\bin\s+the\s+\w+)|" +
    @"(?:You\s+(?:can\s+)?(?:also\s+)?see\b)|(?:You\s+notice\b.*\b(?:here|nearby)\b)|" +
    @"(?:.*\b(?:is|are|lies|lie|sits|rests)\s+(?:\w+\s+)?(?:here|nearby)\b)|" +
    @"(?:(?:Lying|Sitting|Resting)\s+(?:here|nearby|on\s+the\s+(?:ground|floor))\b))",
    RegexOptions.IgnoreCase | RegexOptions.Compiled);

  /// <summary>
  ///   Whether every sentence of <paramref name="text" /> only says what's lying about: in brief mode a room visited
  ///   before shows its heading and its objects, no description. Not a description, so it says nothing about which
  ///   room this is.
  /// </summary>
  internal static bool OnlyWhatsLyingAbout(string text)
  {
    if (string.IsNullOrWhiteSpace(text)) return false;
    var flat = Regex.Replace(text.Trim(), @"\s+", " ");
    var sentences = Regex.Split(flat, @"(?<=[.!?][""'\u201D\u2019)\]]*)\s+")
      .Select(sentence => sentence.Trim()).Where(sentence => sentence.Length > 0).ToList();
    return sentences.Count > 0 && sentences.All(sentence => _lyingAbout.IsMatch(sentence));
  }

  /// <summary>Whether two room descriptions have the same first sentence, ignoring case and spacing.</summary>
  internal static bool SameFirstSentence(string one, string two) =>
    string.Equals(FirstSentence(one), FirstSentence(two), StringComparison.OrdinalIgnoreCase);

  /// <summary>
  ///   The first sentence of a description, with runs of spaces and line breaks made single spaces: up to the first
  ///   ".", "!" or "?" (and any closing quote or bracket) that ends the text or is followed by a space.
  /// </summary>
  internal static string FirstSentence(string description)
  {
    if (string.IsNullOrWhiteSpace(description)) return string.Empty;
    var text = Regex.Replace(description.Trim(), @"\s+", " ");
    var end = Regex.Match(text, @"[.!?][""'\u201D\u2019)\]]*(?=\s|$)");
    return end.Success ? text.Substring(0, end.Index + end.Length) : text;
  }

  private static Room OtherEnd(Connection connection, Room room)
  {
    var source = connection.GetSourceRoom();
    var target = connection.GetTargetRoom();
    return source == room ? target : source;
  }

  // Undo and redo replace room objects and the user may delete rooms, so look the remembered room up again by id.
  private void RefreshLastKnownRoom()
  {
    if (_lastKnownRoom == null || _canvas == null) return;
    _lastKnownRoom = _canvas.ResolveRoom(_lastKnownRoom);
  }

  private void RemovePendingStub()
  {
    if (_pendingStubRemoval is not { } pending) return;
    _pendingStubRemoval = null;
    var stubRoom = _canvas.ResolveRoom(pending.Room);
    if (stubRoom != null) _canvas.RemoveExitStub(stubRoom, pending.Direction);
  }

  /// <summary>A tried direction that led nowhere: remove its stub as a step of its own.</summary>
  private async Task FlushPendingStubRemoval(CancellationToken token)
  {
    if (_pendingStubRemoval is not { } pending) return;
    if (_suspended)
    {
      // tracking only: the map stays as it is
      _pendingStubRemoval = null;
      return;
    }

    using (await BeginBatchAsync(new UiText("undo.automapRoom", pending.Room.Name), token)) RemovePendingStub();
  }

  /// <summary>
  ///   Opens an undo step for automap's changes, waiting while the user is part-way through a change of their own
  ///   (a drag), so automap's work never becomes part of the user's step.
  /// </summary>
  private async Task<IDisposable> BeginBatchAsync(UiText title, CancellationToken token)
  {
    var waited = false;
    while (true)
    {
      token.ThrowIfCancellationRequested();
      var batch = _canvas.BeginBatch(title);
      if (batch != null)
      {
        if (waited) Trace("Automap: carried on after the user's change.");
        return batch;
      }

      if (!waited) Trace("Automap: waiting for the user to finish a change.");
      waited = true;
      await Task.Delay(50, token);
    }
  }

  /// <summary>
  ///   A room heading while automap isn't mapping. Suspended, it only follows the player through rooms it knows. In
  ///   a room marked "don't automap from here", it waits until the player is somewhere else (another room with the
  ///   same name, as in a maze, counts as still there). Leaving that room, it jumps to a room it knows, or adds a new
  ///   one joined from the room by a dotted "?" line: there is a way through, not yet mapped. Resumed somewhere it
  ///   didn't know (the player may have moved on, or gone back in the transcript), it waits for the next room it
  ///   sees and maps from there, joining it to nothing.
  /// </summary>
  private async Task FollowWhilePausedAsync(
    string roomName, string roomDescription, string line, bool pausedHere, CancellationToken token)
  {
    try
    {
      if (pausedHere && string.Equals(roomName, _lastKnownRoom.Name, StringComparison.OrdinalIgnoreCase))
      {
        Status = new UiText("automap.status.notMappingIn", _lastKnownRoom.Name);
        Trace("{0}: still in {1}, which automap doesn't map from.", FormatTranscriptLineForDisplay(line), roomName);
        return;
      }

      // the map first, as when mapping: the way the player went from the room automap has them in says where they
      // are, so automap follows them round a maze of rooms all alike; only then the name and description
      _askedWhichRoom = false;
      var room = VariantRoom(roomName, roomDescription) ?? await FindRoomAsync(roomName, roomDescription, line, token);
      token.ThrowIfCancellationRequested();
      RefreshLastKnownRoom();
      if (room != null) room = _canvas.ResolveRoom(room);

      if (_suspended)
      {
        // follow the player, mapping nothing; somewhere new leaves automap not knowing where they are
        if (room != null)
        {
          // except what the user has just said: this is that room, described differently now (the beanstalk has
          // grown). The description is kept with it, so it's known next time, whichever mode automap is in
          if (_askedWhichRoom && !string.IsNullOrWhiteSpace(roomDescription) &&
              !room.Descriptions.Any(known => SameFirstSentence(known, roomDescription)))
          {
            using (await BeginBatchAsync(new UiText("undo.automapRoom", roomName), token))
            {
              room = _canvas.ResolveRoom(room);
              room?.AddDescription(roomDescription);
            }

            Trace("{0}: {1}, described differently now; the description is kept with it.",
              FormatTranscriptLineForDisplay(line), roomName);
          }

          NowInRoom(room);
          _pausedFrom = room;
        }
        else
        {
          _lastKnownRoom = null;
        }

        Status = room != null ? new UiText("automap.status.suspendedIn", room.Name) : new UiText("automap.status.suspendedSomewhereNew");
        Trace("{0}: suspended, {1}.", FormatTranscriptLineForDisplay(line), room != null ? "in " + room.Name : "somewhere new");
        return;
      }

      var from = pausedHere ? _lastKnownRoom : _canvas.ResolveRoom(_pausedFrom);
      using (await BeginBatchAsync(new UiText("undo.automapRoom", roomName), token))
      {
        if (room != null) room = _canvas.ResolveRoom(room);
        from = _canvas.ResolveRoom(from);
        if (room == null)
        {
          // placed near where mapping stopped; joined to it only when leaving a room automap doesn't map from
          room = _canvas.CreateRoom(from, roomName);
          DeduceExitsFromDescription(room, roomDescription);
          if (pausedHere && from != null) _canvas.ConnectByCommand(from, room, UnmappedWay);
          Trace("{0}: {1}, reached from {2} by a way automap didn't map.", FormatTranscriptLineForDisplay(line),
            roomName, from?.Name ?? "nowhere known");
        }
        else
        {
          Trace("{0}: back in {1}.", FormatTranscriptLineForDisplay(line), roomName);
        }

        room.AddDescription(roomDescription);
        NowInRoom(room);
      }

      // the tidy is an undo step of its own, after the move's
      if (_settings.AutoTidy) await _canvas.TidyAroundAsync(room);

      _pausedFrom = null;
      Status = new UiText("automap.status.processing");
    }
    finally
    {
      _lastMoveDirection = null;
      _lastJourneyCommand = null;
    }
  }

  /// <summary>The label of a join automap adds for a way through it didn't map (see <see cref="FollowWhilePausedAsync" />).</summary>
  public const string UnmappedWay = "?";

  /// <summary>True while the user has suspended mapping: automap follows the player but doesn't change the map.</summary>
  public bool Suspended => _suspended;

  /// <summary>True while the player is somewhere dark, so automap waits to see the room before mapping it.</summary>
  public bool InDark => _dark != null;

  /// <summary>
  ///   "I'm here": the user says the player is in <paramref name="room" /> (automap lost track, or got it wrong).
  ///   Automap maps on from there; the move it was in the middle of, if any, isn't joined to anything.
  /// </summary>
  public void SetCurrentRoom(Room room)
  {
    if (room == null) return;
    _lastKnownRoom = room;
    _notOnMap = null;
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    _pendingStubRemoval = null;
    _pausedFrom = null;
    _dark = null;
    _followTo = null;
    _doneHere.Clear();
    _canvas?.FollowRoom(room);
    Status = new UiText("automap.status.youreIn", room.Name);
  }

  /// <summary>
  ///   Stop mapping for now: automap keeps following the player through rooms it knows, and maps again after
  ///   <see cref="Resume" />, from a room it knows or with a "?" join to somewhere new.
  /// </summary>
  public void Suspend()
  {
    if (_suspended) return;
    _pausedFrom = _lastKnownRoom;
    _suspended = true;
    Status = new UiText("automap.status.suspended");
  }

  /// <summary>Map again (see <see cref="Suspend" />).</summary>
  public void Resume()
  {
    if (!_suspended) return;
    _suspended = false;
    Status = new UiText("automap.status.mapAgain");
  }

  private volatile bool _suspended;
  private Room _pausedFrom;

  /// <summary>How the player got somewhere dark, so the room can be mapped that way when it can be seen.</summary>
  private sealed record DarkArrival(
    Room From, MappableDirection? Direction, string Journey, (Room Room, MappableDirection Direction)? Stub);

  private DarkArrival _dark;

  /// <summary>The room about to be entered was first found in the dark: it's marked dark.</summary>
  private bool _seenInTheDark;

  /// <summary>
  ///   Words in a room heading that mean the player can't see where they are ("Darkness", "It is pitch black"), so
  ///   the heading isn't a room.
  /// </summary>
  private static readonly string[] _darkWords = { "darkness", "pitch dark", "pitch black", "too dark" };

  /// <summary>A heading that says it's too dark to see ("Darkness", "It is pitch dark"), not a room's name.</summary>
  public static bool IsDarkness(string roomName)
  {
    if (string.IsNullOrWhiteSpace(roomName)) return false;
    var name = roomName.Trim();
    if (string.Equals(name, "dark", StringComparison.OrdinalIgnoreCase)) return true;
    return _darkWords.Any(word => System.Text.RegularExpressions.Regex.IsMatch(name,
      @"\b" + System.Text.RegularExpressions.Regex.Escape(word) + @"\b",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase));
  }

  /// <summary>
  ///   The player went somewhere they can't see: automap remembers how they got there, and maps the room when it can
  ///   be seen (once the lamp is lit), as reached that way.
  /// </summary>
  private void EnterTheDark(string line)
  {
    if (_dark == null) _dark = new DarkArrival(_lastKnownRoom, _lastMoveDirection, _lastJourneyCommand, _pendingStubRemoval);
    else if (_lastMoveDirection != null) _dark = new DarkArrival(null, null, null, null); // moved on in the dark
    _pendingStubRemoval = null; // the way leads somewhere: its stub stays until the room is seen
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    Status = new UiText("automap.status.dark");
    Trace("{0}: somewhere dark, not mapped until it can be seen.", FormatTranscriptLineForDisplay(line));
  }

  /// <summary>
  ///   A short first line of the game's answer that says it's dark ("It is pitch black.", "It's too dark to see."),
  ///   rather than why the player can't go somewhere ("It's too dark to go that way.").
  /// </summary>
  public static bool IsDarkReply(string line)
  {
    if (string.IsNullOrWhiteSpace(line)) return false;
    var text = line.Trim();
    if (text.Length > 80 || !IsDarkness(text)) return false;
    return !System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(can't|cannot|can not|won't|go|going)\b",
      System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  }

  private void NowInRoom(Room room)
  {
    if (room != _lastKnownRoom) _doneHere.Clear();
    if (_seenInTheDark)
    {
      // found in the dark: it needs a light
      room.IsDark = true;
      _seenInTheDark = false;
    }

    // the first room of the run, whether automap made it or found it already on the map
    _startRoom ??= room;
    _lastKnownRoom = room;
    _canvas.FollowRoom(room);
  }

  private void DeduceExitsFromDescription(Room room, string description)
  {
    if (!_settings.GuessExits)
      // we're disabled; do nothing
      return;

    if (string.IsNullOrEmpty(description))
      // we don't have a description to work from
      return;

    // lowercase the description
    description = description.ToLowerInvariant();

    // search it for the names of compass directions
    foreach (var pair in _namesForExitsInRoomDescriptions)
    {
      var directions = pair.Key;
      var namesOfExits = pair.Value;
      foreach (var directionName in namesOfExits)
      {
        var index = description.IndexOf(directionName);
        if (index != -1)
          // we found one
          if (index == 0 || !char.IsLetterOrDigit(description[index - 1]))
            // it's not the middle/end of a longer word
            if (index + directionName.Length == description.Length ||
                !char.IsLetterOrDigit(description[index + directionName.Length]))
              // it's not the middle/start of a longer word
              // add all relevant exits
              foreach (var direction in directions)
                _canvas.AddExitStub(room, direction);
      }
    }
  }

  private async Task ProcessTranscriptText(List<string> lines, CancellationToken token)
  {
    // A new game session in the same transcript (Frotz appends each session to the file): after the player has
    // typed commands, a fresh opening banner means the game started again, so the player is back in the first room.
    // "version" (and the like) prints the release banner too without starting again, so a banner alone only counts
    // after other commands; the transcript's own "Here begins a transcript" line always counts.
    if (_seenCommand && (lines.Any(IsTranscriptStartLine) ||
                         (lines.Any(IsSessionStartLine) && !PrintsBanner(_lastCommand))))
      StartedAgain();

    string previousLine = null;
    // the game answered the last command with a question ("Which peg do you mean, the first or the second?"): the
    // next command may answer it ("first"), and the two make one ("pull first peg")
    var lastText = lines.LastOrDefault(text => !string.IsNullOrWhiteSpace(text));
    // (Infocom puts its questions in brackets: "[Which peg do you mean, ...?]")
    if (lastText != null)
      _askedAbout = lastText.TrimEnd(' ', '\t', ']', ')', '"', '\'').EndsWith("?") && !string.IsNullOrWhiteSpace(_lastCommand)
        ? _lastCommand
        : null;

    var firstReply = lines.FindIndex(text => !string.IsNullOrWhiteSpace(text));
    for (var index = 0; index < lines.Count; ++index)
    {
      token.ThrowIfCancellationRequested();
      var line = lines[index];
      if (IsDeathOrEnd(line))
      {
        // the player died, or the game ended: wherever they are next isn't reached from here
        _lastMoveDirection = null;
        _lastJourneyCommand = null;
        Trace("{0}: the player died, or the game ended.", FormatTranscriptLineForDisplay(line));
      }

      // the game answers a move with a sentence saying it's dark ("It is pitch black."), not a heading
      if (index == firstReply && !_suspended && (_lastMoveDirection != null || _lastJourneyCommand != null) &&
          IsDarkReply(line))
      {
        EnterTheDark(line);
        previousLine = line;
        continue;
      }

      string roomName;
      if (ExtractRoomName(line, previousLine, out roomName))
      {
        string roomDescription;
        ExtractParagraph(lines, index + 1, out roomDescription);
        // a revisit in brief mode: no description, only what's lying about ("There is an enormous clam here.")
        if (OnlyWhatsLyingAbout(roomDescription))
        {
          Trace("{0}: \"{1}\" is only what's lying about, not a description.", FormatTranscriptLineForDisplay(line),
            FirstSentence(roomDescription));
          roomDescription = string.Empty;
        }

        // the command was the label of a join the user drew ("pull first peg"): a heading naming the room at its
        // other end (or the room it was made from, "Cupboard" for "Cupboard (-1)") is that room, not a journey;
        // any other heading is mapped as usual. Joins with the same label can lead to different rooms ("enter
        // closet" from the cellar, to the shaft or, once it has come down, the closet): the heading, then the
        // description, says which
        if (_followTo != null)
        {
          var named = _followTo.Select(_canvas.ResolveRoom)
            .Where(other => other != null && other.Name.StartsWith(roomName.Trim(), StringComparison.OrdinalIgnoreCase))
            .Distinct().ToList();
          _followTo = null;
          var followed = OneOf(named, roomDescription);
          if (followed != null)
          {
            await FollowAsync(followed, token);
            previousLine = line;
            continue;
          }
        }

        // not mapping for now: suspended by the user, or in a room marked "don't automap from here" (a maze, a
        // cupboard that turns out to be a lift). Automap only follows where the player is until it can map again.
        RefreshLastKnownRoom();
        var pausedHere = !_suspended && _lastKnownRoom != null && _lastKnownRoom.AutomapPause;
        var resuming = !_suspended && !pausedHere && _pausedFrom != null;
        if (resuming && _lastKnownRoom != null) _pausedFrom = null; // resumed somewhere known: map from there
        else if (_suspended || pausedHere || resuming)
        {
          await FollowWhilePausedAsync(roomName, roomDescription, line, pausedHere, token);
          previousLine = line;
          continue;
        }

        // somewhere dark: not a room yet. Automap remembers how the player got there, and maps the room when it can
        // be seen (once the lamp is lit), as reached that way.
        if (IsDarkness(roomName))
        {
          EnterTheDark(line);
          previousLine = line;
          continue;
        }

        if (_dark != null)
        {
          if (_lastMoveDirection == null)
          {
            // lit up where the player stands ("light lamp"): the room is where the move into the dark led
            _lastKnownRoom = _dark.From == null ? null : _canvas.ResolveRoom(_dark.From);
            _lastMoveDirection = _dark.Direction;
            _lastJourneyCommand = _dark.Journey;
            _pendingStubRemoval = _dark.Stub;
            _seenInTheDark = true;
          }
          else
          {
            // moved on in the dark: where from isn't known
            _lastKnownRoom = null;
          }

          _dark = null;
        }

        // work out which room the transcript is referring to here, asking them if necessary.
        // All prompts happen before the batch below opens: the user can't undo while a batch is open.
        // The map comes first: a join the way the player went (or back the way they came) says which room it is, so
        // several rooms sharing a name needn't be asked about.
        RefreshLastKnownRoom();
        await ChangeStopAsync(roomName, token);
        // how the player came here, for "this is a different room" (SplitOffArrival)
        var arrivedFrom = _lastKnownRoom;
        var arrivedBy = _lastMoveDirection;
        var arrivedByJourney = _lastJourneyCommand;
        if (StillNotOnTheMap(roomName, roomDescription))
        {
          Trace("{0}: still in {1}, which isn't on the map.", FormatTranscriptLineForDisplay(line), roomName);
          previousLine = line;
          continue;
        }

        _notOnMap = null;
        _askedWhichRoom = false;
        var room = VariantRoom(roomName, roomDescription);
        // the map's join followed: west from the coins room led to the keys room before, so it does now
        var followedJoin = room != null;
        _skipHeading = false;
        if (room == null)
        {
          room = await FindRoomAsync(roomName, roomDescription, line, token);
          token.ThrowIfCancellationRequested();
          RefreshLastKnownRoom();
          if (room != null) room = AtStop(_canvas.ResolveRoom(room));
          // (once only: if the user has just said which room it is, that's that)
          if (!_askedWhichRoom) room = await WhichOfTheSameNameAsync(room, roomName, roomDescription, line, token);
        }

        // a room already on the map taken for this one, or a new room made for it, without asking: an assumption
        // the user can put right (Not This Room)
        var foundRoom = room;
        var unasked = !_askedWhichRoom;

        if (_skipHeading)
        {
          SkipHeading(line);
          previousLine = line;
          continue;
        }

        AutomapSameDirectionResult? decision = null;
        // for a room that moves, or splits in two: what did it ("pull first peg"), asked once the user has said
        string movedBy = null;
        Room otherRoom = null;
        // a room already on the map, reached a way the player has been seen to go somewhere else (out of the closet to
        // the foyer, and now, after pulling the peg, to the cellar): ask, as for a new room, so the room left can be
        // split
        var elsewhere = room != null && room != _lastKnownRoom && _lastKnownRoom != null && _lastMoveDirection != null
          ? SeenLeadingElsewhere(_lastKnownRoom, _lastMoveDirection.Value, room)
          : null;
        if (elsewhere != null)
        {
          otherRoom = elsewhere;
          decision = await AnswerSameWayAsync(otherRoom, roomName, token);
          token.ThrowIfCancellationRequested();
          if (decision == AutomapSameDirectionResult.Cancel)
          {
            // the way isn't mapped, but the player is in that room all the same
            StayInWithoutJoining(room, line);
            previousLine = line;
            continue;
          }

          if (decision is AutomapSameDirectionResult.Moves or AutomapSameDirectionResult.Split)
            movedBy = await AskWhatMovedItAsync(_lastKnownRoom, roomName, token);
          RefreshLastKnownRoom();
          otherRoom = _canvas.ResolveRoom(otherRoom);
        }
        else if (room == null && _lastKnownRoom != null &&
                 (_lastMoveDirection != null || !string.IsNullOrWhiteSpace(_lastJourneyCommand)))
        {
          // is there already a connection in that direction?
          // The room at the other end of a connection already leaving this way. (The reference took the
          // connection's target, which is this very room when the connection arrived here from elsewhere.)
          // A one-way connection that only arrives here says nothing about where this exit leads (two-way
          // connections off: going east to here is not a promise that west leads back), so it doesn't count.
          // The join's ways say where it leads, wherever it leaves the room: "n / up" on the north side leads up.
          // Not a way only assumed, back along a two-way join from a move the other way: that was a guess, and this
          // move shows it was wrong, so the join forgets it (east from the junction leads to the patio, not back)
          // A command the player has typed here before ("enter closet") asks the same way: it led to the Top of
          // Closet, and now to the Closet
          otherRoom = _lastMoveDirection != null
            ? _canvas.RoomsAlong(_lastKnownRoom, _lastMoveDirection.Value).Select(Real)
              .FirstOrDefault(room => room != null && room != _lastKnownRoom &&
                                      !OnlyAssumedBack(_lastKnownRoom, _lastMoveDirection.Value, room))
            : _canvas.RoomsByCommand(_lastKnownRoom, _lastJourneyCommand).Select(Real)
              .FirstOrDefault(room => room != null && room != _lastKnownRoom);
          if (otherRoom != null)
          {
            decision = await AnswerSameWayAsync(otherRoom, roomName, token);
            token.ThrowIfCancellationRequested();
            if (decision == AutomapSameDirectionResult.Cancel)
            {
              // the user cancelled the question: map nothing for this move. The player is in a room that isn't on
              // the map (Add Current Room puts it there)
              NotOnTheMap(roomName, roomDescription, line);
              previousLine = line;
              continue;
            }

            if (decision is AutomapSameDirectionResult.Moves or AutomapSameDirectionResult.Split)
              movedBy = await AskWhatMovedItAsync(_lastKnownRoom, roomName, token);

            // the user may have changed the map while the prompt was open
            RefreshLastKnownRoom();
            otherRoom = _canvas.ResolveRoom(otherRoom);
          }
        }

        var waits = 0;
        var tidy = false;
        using (await BeginBatchAsync(new UiText("undo.automapRoom", roomName), token))
        {
          // the user may have undone something while automap waited for them to finish a change
          RefreshLastKnownRoom();
          if (room != null) room = _canvas.ResolveRoom(room);
          otherRoom = _canvas.ResolveRoom(otherRoom);
          RemovePendingStub();
          if (room == null)
          {
            // new room
            if (_lastKnownRoom != null && _lastMoveDirection != null)
            {
              // player moved to new room
              if (otherRoom != null && decision.HasValue)
              {
                switch (decision.Value)
                {
                  case AutomapSameDirectionResult.KeepRoom1:
                    room = otherRoom;
                    break;
                  case AutomapSameDirectionResult.KeepRoom2:
                    room = _canvas.CreateRoom(_lastKnownRoom, _lastMoveDirection.Value, roomName, line);
                    _canvas.Connect(_lastKnownRoom, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                    _canvas.RemoveRoom(otherRoom);
                    break;
                  case AutomapSameDirectionResult.KeepBoth:
                    room = _canvas.CreateRoom(_lastKnownRoom, _lastMoveDirection.Value, roomName, line);
                    _canvas.Connect(_lastKnownRoom, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                    break;
                  case AutomapSameDirectionResult.SamePlace:
                    room = _canvas.CreateRoom(_lastKnownRoom, _lastMoveDirection.Value, roomName, line);
                    _canvas.Connect(_lastKnownRoom, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                    // after joining, which may move it to line up with the way in
                    PutBeside(room, otherRoom, _lastMoveDirection.Value);
                    Trace("{0}: {1} and {2} are one place at different times.", FormatTranscriptLineForDisplay(line),
                      otherRoom.Name, roomName);
                    break;
                  case AutomapSameDirectionResult.Moves:
                  {
                    // the room the player left moves (a lift): it's at another stop now, a copy of it there
                    var stop = NewStop(_lastKnownRoom, movedBy);
                    room = _canvas.CreateRoom(stop, _lastMoveDirection.Value, roomName, line);
                    _canvas.Connect(stop, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                    Trace("{0}: {1} moves; {2} is {3} from this stop.", FormatTranscriptLineForDisplay(line),
                      stop.Name, roomName, _lastMoveDirection.Value.ToString().ToLower());
                    break;
                  }
                  case AutomapSameDirectionResult.DifferentRoom:
                  {
                    // the room the player left is another with its name: the way in goes to it, and on from there
                    var first = _lastKnownRoom;
                    var different = SplitOffArrival(first) ?? SplitRoom(first, WhatMovedIt());
                    room = _canvas.CreateRoom(different, _lastMoveDirection.Value, roomName, line);
                    _canvas.Connect(different, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                    Trace("{0}: a different {1}; {2} is {3} from it.", FormatTranscriptLineForDisplay(line), first.Name,
                      roomName, _lastMoveDirection.Value.ToString().ToLower());
                    break;
                  }
                  case AutomapSameDirectionResult.Split:
                  {
                    // the room the player left is a second place like it ("Cupboard (2)", down the lift), reached
                    // from the first by what they did there; the way out joins the second to the new room
                    var first = _lastKnownRoom;
                    var second = SplitRoom(first, movedBy);
                    room = _canvas.CreateRoom(second, _lastMoveDirection.Value, roomName, line);
                    _canvas.Connect(second, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                    Trace("{0}: {1} split; {2} is {3} from {4}.", FormatTranscriptLineForDisplay(line), first.Name,
                      roomName, _lastMoveDirection.Value.ToString().ToLower(), second.Name);
                    break;
                  }
                  default:
                    throw new ArgumentOutOfRangeException();
                }
              }
              else
              {
                // if not added already, add room to map; and join it up to the previous one
                room = _canvas.CreateRoom(_lastKnownRoom, _lastMoveDirection.Value, roomName, line);
                _canvas.Connect(_lastKnownRoom, _lastMoveDirection.Value, room, _settings.AssumeTwoWayConnections);
                Trace(
                  "{0}: {1} is now {2} from {3}.",
                  FormatTranscriptLineForDisplay(line),
                  roomName,
                  _lastMoveDirection.Value.ToString().ToLower(),
                  _lastKnownRoom.Name);
              }
            }
            else if (_lastKnownRoom != null && !string.IsNullOrWhiteSpace(_lastJourneyCommand) && otherRoom != null &&
                     decision.HasValue)
            {
              // a command typed here before, now leading somewhere new: as the user said
              room = NewRoomByCommand(roomName, otherRoom, decision.Value, movedBy, line);
              waits++;
            }
            else
            {
              // The game's title: a heading before the player's first command with no description or with banner
              // text under it, or the same title shown again later (a restart). Anything else is a room, including
              // the first heading after "look" (GitHub #25, I-042).
              var isTitle = !_seenCommand
                ? string.IsNullOrWhiteSpace(roomDescription) || LooksLikeBanner(roomDescription)
                : _gameName.Length > 0 && _gameName == roomName;
              if (isTitle)
              {
                // most likely this is the game title
                _gameName = roomName;
                waits++;
              }
              else
              {
                // player arrived somewhere new without a compass direction: a teleport, a magic word, "enter
                // boat"... Join it from where they were, labelled with what they typed, if we know.
                room = _canvas.CreateRoom(_lastKnownRoom, roomName);
                if (_lastKnownRoom == null && _startRoom == null)
                {
                  room.IsStartRoom = true;
                  _startRoom = room;
                  Trace("{0}: first room, {1}.", FormatTranscriptLineForDisplay(line), roomName);
                }
                else if (_lastKnownRoom == null)
                {
                  // automap lost track of where the player was (a skipped heading, a join to several rooms)
                  Trace("{0}: {1}, joined to nothing.", FormatTranscriptLineForDisplay(line), roomName);
                }
                else if (_lastJourneyCommand != null)
                {
                  _canvas.ConnectByCommand(_lastKnownRoom, room, _lastJourneyCommand);
                  Trace("{0}: {1} reached from {2} by \"{3}\".", FormatTranscriptLineForDisplay(line), roomName,
                    _lastKnownRoom.Name, _lastJourneyCommand);
                }
                else
                {
                  Trace("{0}: teleported to new room, {1}.", FormatTranscriptLineForDisplay(line), roomName);
                }
                waits++;
              }
            }

            if (room != null)
            {
              DeduceExitsFromDescription(room, roomDescription);
              NowInRoom(room);
            }

            waits++;
          }
          else if (room != _lastKnownRoom)
          {
            // player moved to existing room
            if (_lastKnownRoom != null && _lastMoveDirection != null)
            {
              // player moved sensibly; ensure rooms are connected up (as the user said, if the way led somewhere else
              // before)
              ConnectToKnownRoom(room, otherRoom, decision, movedBy, line);
              Trace(
                "{0}: {1} is now {2} from {3}.",
                FormatTranscriptLineForDisplay(line),
                roomName,
                _lastMoveDirection.Value.ToString().ToLower(),
                _lastKnownRoom.Name);
            }
            else if (_lastKnownRoom != null && _lastJourneyCommand != null)
            {
              // back to a known room by something other than a direction ("xyzzy" again)
              _canvas.ConnectByCommand(_lastKnownRoom, Near(_lastKnownRoom, room), _lastJourneyCommand);
              Trace("{0}: {1} reached from {2} by \"{3}\".", FormatTranscriptLineForDisplay(line), roomName,
                _lastKnownRoom.Name, _lastJourneyCommand);
            }

            NowInRoom(room);
            waits++;
          }
          else if (_lastKnownRoom != null && _lastMoveDirection != null)
          {
            // the way out led straight back in ("north" in the forest returns to the forest); a move that fails
            // doesn't show the room again, so it never gets here
            _canvas.ConnectLoop(_lastKnownRoom, _lastMoveDirection.Value);
            Trace("{0}: {1} leads from {2} back to itself.", FormatTranscriptLineForDisplay(line),
              _lastMoveDirection.Value.ToString().ToLower(), _lastKnownRoom.Name);
          }
          else
          {
            // player didn't change rooms
            Trace("{0}: still in {1}.", FormatTranscriptLineForDisplay(line), _lastKnownRoom.Name);
          }

          // add this description if the room doesn't have it already
          if (room != null) room.AddDescription(roomDescription);

          tidy = _settings.AutoTidy && _lastKnownRoom != null;
        }

        // let the rooms around the player make space for each other: an undo step of its own, after the move's, so
        // undoing a tidy that went wrong keeps the new room
        if (tidy && _lastKnownRoom != null) await _canvas.TidyAroundAsync(_lastKnownRoom);

        // How the player came in, and whether automap guessed: recorded before waiting for the next step, so what it
        // guessed shows while paused after this move, not one step later (Lee, 22 Nov 2026)
        // (a move that came back to the same room counts: up "In the Chimney" to what automap took for the same one)
        if (_lastKnownRoom != null && (_lastKnownRoom != arrivedFrom || arrivedBy != null || arrivedByJourney != null))
          _arrival = arrivedFrom != null && (arrivedBy != null || arrivedByJourney != null) && !_suspended
            ? new Arrival(arrivedFrom, arrivedBy, arrivedByJourney, _lastKnownRoom, roomDescription,
              unasked && !decision.HasValue && (foundRoom == null || _lastKnownRoom == foundRoom), foundRoom == null,
              followedJoin && _lastKnownRoom == foundRoom)
            : null;

        // single stepping waits outside the batch, so the user can undo while we wait
        for (var wait = 0; wait < waits; wait++) await WaitForStep(token);

        // now forget the last movement direction we saw.
        // we'll still place any rooms we see before we see a movement direction,
        // but we won't join them up to this room.
        // we might end up caring if, for example, the user gives multiple commands at one prompt,
        // or they're moved to one room and then teleported to another.
        _lastMoveDirection = null;
        _lastJourneyCommand = null;
      }
      else
      {
        Trace(
          "{0}: {1}{2}{3}",
          FormatTranscriptLineForDisplay(line),
          HaveFailureReason() ? "not a room name because " : string.Empty,
          GetFailureReason(),
          HaveFailureReason() ? "." : string.Empty);
      }

      previousLine = line;
    }

    // no room heading in the reply: the labelled join took the player along it ("The cupboard lurches downwards.")
    // (only when it leads one place: with several, the reply doesn't say which). Only a room that moves takes the
    // player along without a heading: to another of its stops, or a copy of it by the same name the user drew
    // ("Cupboard (-1)"). Going anywhere else, the game says where the player is now, so with no heading the command
    // didn't work ("The closet door is closed.") and they're still here
    if (_followTo != null)
    {
      RefreshLastKnownRoom();
      var here = _lastKnownRoom;
      var movingHere = here == null ? null : MovingRootOrNull(here);
      var all = _followTo.Select(_canvas.ResolveRoom).Where(other => other != null).Distinct().ToList();
      var ends = all.Where(end => here != null &&
                                  (movingHere != null && MovingRootOrNull(end) == movingHere ||
                                   NamedAs(end.Name, here.Name) || NamedAs(here.Name, end.Name))).ToList();
      _followTo = null;
      if (all.Count > 0 && ends.Count == 0)
        Trace("\"{0}\": no heading in the reply, so still in {1}.", _lastCommand, _lastKnownRoom?.Name);
      if (ends.Count == 1) await FollowAsync(ends[0], token);
      else if (ends.Count > 1)
      {
        // somewhere along one of them, but not known which: join nothing until a heading says
        Trace("\"{0}\" leads to more than one room; waiting to see where.", _lastCommand);
        _lastKnownRoom = null;
        _lastMoveDirection = null;
        _lastJourneyCommand = null;
      }
    }
  }

  private string FormatTranscriptLineForDisplay(string line)
  {
    var displayLine = line ?? string.Empty;
    const int maxDisplayLineLength = 60;
    if (displayLine.Length > maxDisplayLineLength)
      displayLine = displayLine.Substring(0, maxDisplayLineLength - 3) + "...";
    while (displayLine.Length < maxDisplayLineLength) displayLine += " ";
    return "|" + displayLine;
  }

  private async Task ProcessPromptCommand(string command, CancellationToken token)
  {
    if (!string.IsNullOrWhiteSpace(command)) _seenCommand = true;
    _lastCommand = command;
    RefreshLastKnownRoom();
    await FlushPendingStubRemoval(token);
    var title = _lastKnownRoom != null ? new UiText("undo.automapRoom", _lastKnownRoom.Name) : new UiText("undo.automap");
    using (await BeginBatchAsync(title, token))
    {
      RefreshLastKnownRoom();
      ProcessPromptCommandCore(command);
    }

    // a command that isn't a direction may still take the player somewhere ("xyzzy", "enter boat")
    _lastJourneyCommand = _lastMoveDirection == null && IsPossibleJourney(command) ? command.Trim() : null;

    // a join on the map labelled with this command takes the player along it, once the game has replied
    var asked = _askedAbout;
    _askedAbout = null;
    // what the player did here, should the room turn out to be two (Split): the last such command, with the
    // command it answered ("pull peg, first")
    if (_lastJourneyCommand != null) _doneHere.Add(new DoneInRoom(command.Trim(), asked?.Trim()));
    _followTo = _lastJourneyCommand != null ? LabelledJoinEnd(command, asked) : null;
  }

  /// <summary>
  ///   A copy of a room the user (or Split) made for the same place seen differently, "Cupboard (-1)" for a heading of
  ///   "Cupboard": it's the room the heading means when the player is in it already (looking round), or when the way
  ///   they just went is known to lead to it. Otherwise <paramref name="found" />, the room with the heading's name.
  /// </summary>
  /// <summary>
  ///   The room the heading means, as the map shows it, or null when the map doesn't say: staying put in a copy of
  ///   the room ("Cupboard (-1)" for "Cupboard"); the way the player went, as the map shows it (by its label, wherever
  ///   it leaves the room), to a room by this name or a copy of it; or, going back the way a one-way join came (down,
  ///   after coming up), the room it came from. Several rooms can share a name: two "In the Chimney" one above the
  ///   other.
  /// </summary>
  private Room VariantRoom(string roomName, string roomDescription)
  {
    var here = _lastKnownRoom;
    if (here == null) return null;
    // not moving ("look"): still here, unless the description is another room's by this name (in a maze, "Maze"
    // with the description of the room next door)
    if (_lastMoveDirection == null && _lastJourneyCommand == null)
      return NamedAs(here.Name, roomName) && !DescribesAnother(here, roomName, roomDescription) ? here : null;
    // a moving room takes the player with it ("pull peg" in the lift): still in it, at whichever stop
    if (_lastMoveDirection == null) return Moving(here) && NamedAs(here.Name, roomName) ? here : null;
    var direction = _lastMoveDirection.Value;

    // a way that loops straight back ("s" in a maze room, drawn as a loop): still here
    if (LoopsBack(here, direction) && NamedAs(here.Name, roomName) && Shows(here, roomDescription)) return here;

    // through a portal ("To Front Porch") to the room it stands for
    // the way can lead to more than one room ("Keep Both"): the heading, then the description, says which
    var along = OneOf(_canvas.RoomsAlong(here, direction).Select(Real)
      .Where(other => other != null && other != here && NamedAs(other.Name, roomName)).Distinct().ToList(),
      roomDescription);
    if (along != null && Shows(along, roomDescription)) return along;

    // the natural way back along a one-way join that brought the player here, from a room by this name, until the
    // player finds it leads somewhere else
    var cameBy = CompassPointHelper.GetOpposite(direction);
    var back = here.GetConnections()
      .Where(connection => connection.Flow == ConnectionFlow.OneWay && connection.GetTargetRoom() == here)
      .Select(connection => (Join: connection, From: Real(connection.GetSourceRoom())))
      .Where(pair => pair.From != null && pair.From != here && NamedAs(pair.From.Name, roomName))
      .FirstOrDefault(pair =>
      {
        var ways = JoinWays.Of(pair.Join);
        return !JoinWays.SeenFrom(ways, false) &&
               ways.Any(way => way.AtStart && way.IsDirection && way.Seen && way.Direction == cameBy);
      }).From;
    return back == null || !Shows(back, roomDescription) ? null : _canvas.ResolveRoom(back);
  }

  /// <summary>
  ///   Whether the map has <paramref name="direction" /> leading from <paramref name="room" /> straight back in: a loop
  ///   listing it from its start, or from either end of a two-way loop.
  /// </summary>
  private static bool LoopsBack(Room room, MappableDirection direction) =>
    room.GetConnections().Any(connection =>
    {
      // (a stub, an exit not yet explored, leaves and comes back on the same side)
      if (connection.GetSourceRoom(out var from) != room || connection.GetTargetRoom(out var to) != room || from == to)
        return false;
      var ways = JoinWays.Of(connection);
      return JoinWays.Lists(ways, true, direction) ||
             (connection.Flow == ConnectionFlow.TwoWay && JoinWays.Lists(ways, false, direction));
    });

  /// <summary>
  ///   Whether the game's description fits a room the map says the player went to: in a verbose transcript, a room
  ///   that has descriptions must have this one (its first sentence). In a maze of rooms with one name and different
  ///   descriptions, the way back often goes somewhere else: the description, not the join, says where the player is.
  /// </summary>
  private bool Shows(Room room, string roomDescription) =>
    !_settings.VerboseTranscript || string.IsNullOrWhiteSpace(roomDescription) || room.Descriptions.Count == 0 ||
    room.Descriptions.Any(known => SameFirstSentence(known, roomDescription));

  /// <summary>
  ///   Whether, in a verbose transcript, the description shown is one that <paramref name="here" /> hasn't had but
  ///   another room with the heading's name has: the player is in that room, not this one. A room with no
  ///   descriptions yet (a copy the user drew, "Cupboard (-1)") may be the one.
  /// </summary>
  private bool DescribesAnother(Room here, string roomName, string roomDescription)
  {
    if (!_settings.VerboseTranscript || string.IsNullOrWhiteSpace(roomDescription) || here.Descriptions.Count == 0 ||
        here.Descriptions.Any(known => SameFirstSentence(known, roomDescription)))
      return false;
    return _canvas.FindRooms(roomName, roomDescription, (name, description, other) =>
      other != here && !other.IsReference && NamedAs(other.Name, name) &&
      other.Descriptions.Any(known => SameFirstSentence(known, description))).Certain != null;
  }

  /// <summary>The room's name is the heading, or a copy of it ("Cupboard (-1)" for "Cupboard").</summary>
  private static bool NamedAs(string name, string heading) =>
    IsVariantOf(name, heading) ||
    string.Equals(name?.Trim(), heading?.Trim(), StringComparison.OrdinalIgnoreCase);

  /// <summary>
  ///   A room found by its name alone, when the map doesn't say which, and the game shows a description: of the rooms
  ///   with that name, the one whose description starts the same way. If none does, it may be another room by that
  ///   name (a second "In the Chimney" further along), so automap asks, since descriptions can change as a game goes
  ///   on. Returns null for a new room. Not asked for a way already mapped as leading back into the room, or when
  ///   automap isn't mapping.
  /// </summary>
  private async Task<Room> WhichOfTheSameNameAsync(
    Room room, string roomName, string roomDescription, string line, CancellationToken token)
  {
    var here = _lastKnownRoom;
    if (room == null || _suspended || (_lastMoveDirection == null && _lastJourneyCommand == null) ||
        (here != null && here.AutomapPause) || string.IsNullOrWhiteSpace(roomDescription) ||
        !string.Equals(room.Name?.Trim(), roomName?.Trim(), StringComparison.OrdinalIgnoreCase) ||
        room.Descriptions.Any(known => SameFirstSentence(known, roomDescription)))
      return room;

    var sameName = _canvas.FindRooms(roomName, roomDescription, (name, _, other) =>
        !other.IsReference && string.Equals(other.Name?.Trim(), name?.Trim(), StringComparison.OrdinalIgnoreCase) ? null : false)
      .Maybes?.ToList() ?? new List<Room>();
    var described = sameName.FirstOrDefault(other =>
      other.Descriptions.Any(known => SameFirstSentence(known, roomDescription)));
    if (described != null) return described;

    // a room whose name no other room has is that room, whatever it says now (a revisit can show only what's lying
    // about); the question is only which of several, or whether the room you left is somewhere new
    if (room.Descriptions.Count == 0 || (sameName.Count < 2 && room != here)) return room;
    if (room == here && _lastMoveDirection != null && LoopsBack(room, _lastMoveDirection.Value)) return room;
    if (!sameName.Contains(room)) sameName.Insert(0, room);
    if (_settings.BestGuessWhichRoom) return Guess(sameName, roomDescription);

    var choice = await Prompts.DisambiguateRoomAsync(line, roomDescription, sameName, token);
    token.ThrowIfCancellationRequested();
    RefreshLastKnownRoom();
    return Answered(choice);
  }

  /// <summary>
  ///   A room the player was seen going <paramref name="direction" /> to from <paramref name="here" />, other than
  ///   <paramref name="room" />: the map says that way leads somewhere else.
  /// </summary>
  private Room SeenLeadingElsewhere(Room here, MappableDirection direction, Room room)
  {
    var seen = SeenLeading(here, direction);
    // the map already shows the way leading to this room too (a random exit, as north from Bedquilt): both are
    // known, so there's nothing to ask
    if (seen.Contains(room)) return null;
    var other = seen.FirstOrDefault(other => other != here);
    return other == null ? null : _canvas.ResolveRoom(other);
  }

  /// <summary>The rooms the player was seen going <paramref name="direction" /> to from <paramref name="here" />.</summary>
  private List<Room> SeenLeading(Room here, MappableDirection direction)
  {
    var rooms = new List<Room>();
    foreach (var connection in here.GetConnections())
    {
      if (AutomapCanvas.OnlyByCommand(connection)) continue;
      var source = connection.GetSourceRoom();
      var target = connection.GetTargetRoom();
      if (source == null || target == null || source == target) continue;
      var hereIsStart = source == here;
      if (!hereIsStart && connection.Flow == ConnectionFlow.OneWay) continue;
      var other = Real(hereIsStart ? target : source);
      if (other == null || rooms.Contains(other)) continue;
      if (JoinWays.Of(connection).Any(way => way.AtStart == hereIsStart && way.IsDirection && way.Seen &&
                                            way.Direction == direction))
        rooms.Add(other);
    }

    return rooms;
  }

  /// <summary>
  ///   Whether <paramref name="direction" /> from <paramref name="here" /> leads to <paramref name="other" /> only as
  ///   the way back assumed from a move the other way (west to the junction, so east back), never seen itself.
  /// </summary>
  private bool OnlyAssumedBack(Room here, MappableDirection direction, Room other)
  {
    var back = CompassPointHelper.GetOpposite(direction);
    var any = false;
    foreach (var connection in here.GetConnections())
    {
      if (AutomapCanvas.OnlyByCommand(connection)) continue;
      var source = connection.GetSourceRoom();
      var target = connection.GetTargetRoom();
      if (source == null || target == null || source == target) continue;
      var hereIsStart = source == here;
      if (Real(hereIsStart ? target : source) != other) continue;
      var ways = JoinWays.Of(connection);
      var leads = ways.Where(way => way.AtStart == hereIsStart && way.IsDirection && way.Direction == direction)
        .ToList();
      if (leads.Count == 0) continue;
      if (leads.Any(way => way.Seen) ||
          !ways.Any(way => way.AtStart != hereIsStart && way.IsDirection && way.Seen && way.Direction == back))
        return false;
      any = true;
    }

    return any;
  }

  /// <summary>
  ///   Joins the room the player left to <paramref name="room" />, already on the map, the way they went; or, when that
  ///   way was seen leading to <paramref name="before" />, as the user decided: it still leads there (no join), it
  ///   leads here instead, it leads to both, or the room left is really two places (split, as for a new room).
  /// </summary>
  private void ConnectToKnownRoom(Room room, Room before, AutomapSameDirectionResult? decision, string movedBy,
    string line)
  {
    var here = _lastKnownRoom;
    var direction = _lastMoveDirection.Value;
    if (before == null || decision == null || decision == AutomapSameDirectionResult.KeepBoth)
    {
      _canvas.Connect(here, direction, Near(here, room), _settings.AssumeTwoWayConnections);
      return;
    }

    switch (decision.Value)
    {
      case AutomapSameDirectionResult.KeepRoom1:
        // the way still leads where it did; the player got here some other way
        Trace("{0}: {1} still leads to {2}; not joined.", FormatTranscriptLineForDisplay(line),
          direction.ToString().ToLower(), before.Name);
        break;
      case AutomapSameDirectionResult.KeepRoom2:
        _canvas.ForgetWay(here, direction, Near(here, before));
        _canvas.Connect(here, direction, Near(here, room), _settings.AssumeTwoWayConnections);
        break;
      case AutomapSameDirectionResult.Moves:
      {
        var stop = NewStop(here, movedBy);
        _canvas.Connect(stop, direction, Near(stop, room), _settings.AssumeTwoWayConnections);
        _lastKnownRoom = stop;
        Trace("{0}: {1} moves; {2} is {3} from this stop.", FormatTranscriptLineForDisplay(line), stop.Name,
          room.Name, direction.ToString().ToLower());
        break;
      }
      case AutomapSameDirectionResult.SamePlace:
        // both kept; a room already on the map stays where it is (it has its place: the steps up from the junction
        // to the patio), only a new one goes beside the room the way led to before
        _canvas.Connect(here, direction, Near(here, room), _settings.AssumeTwoWayConnections);
        Trace("{0}: {1} leads to {2} as well as {3}.", FormatTranscriptLineForDisplay(line),
          direction.ToString().ToLower(), room.Name, before.Name);
        break;
      case AutomapSameDirectionResult.DifferentRoom:
      {
        var different = SplitOffArrival(here) ?? SplitRoom(here, WhatMovedIt());
        _canvas.Connect(different, direction, Near(different, room), _settings.AssumeTwoWayConnections);
        Trace("{0}: a different {1}; {2} is {3} from it.", FormatTranscriptLineForDisplay(line), here.Name, room.Name,
          direction.ToString().ToLower());
        break;
      }
      case AutomapSameDirectionResult.Split:
      {
        var second = SplitRoom(here, movedBy);
        _canvas.Connect(second, direction, room, _settings.AssumeTwoWayConnections);
        Trace("{0}: {1} split; {2} is {3} from {4}.", FormatTranscriptLineForDisplay(line), here.Name, room.Name,
          direction.ToString().ToLower(), second.Name);
        break;
      }
      default:
        _canvas.Connect(here, direction, Near(here, room), _settings.AssumeTwoWayConnections);
        break;
    }
  }

  /// <summary>
  ///   The room <paramref name="room" /> stands for: a portal ("To Front Porch", a reference room) is the room it
  ///   refers to; any other room, a moving room's stop included, is itself.
  /// </summary>
  private Room Real(Room room) =>
    room is { IsPortal: true } ? _canvas.ResolveRoom(room.ReferenceRoom) ?? room : room;

  /// <summary>
  ///   What to join <paramref name="here" /> to for <paramref name="room" />: a portal to it already joined to
  ///   <paramref name="here" /> ("To Front Porch" beside the foyer), so the map keeps to its areas; else the room.
  /// </summary>
  private static Room Near(Room here, Room room)
  {
    if (here == null || room == null || room.IsReference) return room;
    Room portal = null;
    foreach (var connection in here.GetConnections())
    {
      var other = OtherEnd(connection, here);
      if (other == room) return room;
      if (other is { IsPortal: true } && other.ReferenceRoomId == room.Id) portal ??= other;
    }

    return portal ?? room;
  }

  /// <summary>
  ///   A moving room found by its name, from where the player is: the stop of it joined to that room ("enter closet"
  ///   from the cellar goes into the closet down there), else the room.
  /// </summary>
  private Room AtStop(Room room)
  {
    var here = _lastKnownRoom;
    if (room is not { Moves: true } || here == null || here == room || MovingRootOrNull(here) == room) return room;
    return here.GetConnections().Select(connection => OtherEnd(connection, here))
      .FirstOrDefault(other => other is { IsStop: true } && other.ReferenceRoomId == room.Id) ?? room;
  }

  private static Room MovingRootOrNull(Room room) => room.IsStop ? room.ReferenceRoom : room.Moves ? room : null;

  /// <summary>A room that moves, or one of its stops (<see cref="Room.Moves" />).</summary>
  private static bool Moving(Room room) => room != null && (room.Moves || room.IsStop);

  /// <summary>The moving room <paramref name="room" /> is, or is a stop of.</summary>
  private static Room MovingRoot(Room room) => room.IsStop ? room.ReferenceRoom : room;

  /// <summary>
  ///   A new stop for the moving room the player is in (it's somewhere else now): a copy of it, with its name,
  ///   beside <paramref name="here" /> and joined from it by what moved it ("pull peg"). The room is marked as moving.
  /// </summary>
  private Room NewStop(Room here, string movedBy)
  {
    var root = MovingRoot(here);
    root.Moves = true;
    var stop = _canvas.CreateRoom(here, root.Name);
    stop.ReferenceRoomId = root.Id;
    stop.CopyStyleFrom(root);
    foreach (var description in root.Descriptions) stop.AddDescription(description);
    _canvas.ConnectByCommand(here, stop, movedBy ?? WhatMovedIt());
    return stop;
  }

  /// <summary>
  ///   In a moving room (a lift), the way out says which stop it's at: when the way the player went is known to lead
  ///   somewhere other than this heading, they're at another stop, the one where it does lead here, or a new one.
  ///   Automap carries on from that stop, so a lift's doors needn't be asked about.
  /// </summary>
  private async Task ChangeStopAsync(string roomName, CancellationToken token)
  {
    var here = _lastKnownRoom;
    if (_suspended || here == null || _lastMoveDirection == null || !Moving(here) || MovingRoot(here) == null) return;
    var direction = _lastMoveDirection.Value;
    List<Room> Along(Room stop) => _canvas.RoomsAlong(stop, direction).Select(Real)
      .Where(other => other != null && other != stop).ToList();

    var along = Along(here);
    if (along.Count == 0 || along.Any(other => NamedAs(other.Name, roomName))) return;

    var root = MovingRoot(here);
    var stops = Trizbort.Domain.Application.Project.Current.Elements.OfType<Room>()
      .Where(other => other == root || other.ReferenceRoomId == root.Id && other.IsStop).ToList();
    var stop = stops.FirstOrDefault(other => other != here && Along(other).Any(room => NamedAs(room.Name, roomName)));
    // a way between the stops not known yet (a new stop, or back up for the first time): ask what moved it ("pull
    // second peg"), once. It's labelled on the join, so the next time it's typed the location moves with the room
    string movedBy = null;
    var newWay = stop == null || !LeadsByCommand(here, stop);
    if (newWay)
    {
      movedBy = await AskWhatMovedItAsync(here, roomName, token);
      token.ThrowIfCancellationRequested();
      here = _canvas.ResolveRoom(here);
      if (here == null) return;
      if (stop != null) stop = _canvas.ResolveRoom(stop);
    }

    using (await BeginBatchAsync(new UiText("undo.automapMoves", root.Name), token))
    {
      if (stop == null) stop = NewStop(here, movedBy);
      else if (newWay) _canvas.ConnectStops(here, stop, movedBy);
    }

    Trace("{0} is at another stop.", root.Name);
    _lastKnownRoom = stop;
  }

  /// <summary>"Cupboard (-1)" or "Cupboard 2" for "Cupboard": the name, then something more after a space or bracket.</summary>
  private static bool IsVariantOf(string name, string heading)
  {
    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(heading)) return false;
    name = name.Trim();
    heading = heading.Trim();
    return name.Length > heading.Length && name.StartsWith(heading, StringComparison.OrdinalIgnoreCase) &&
           !char.IsLetterOrDigit(name[heading.Length]);
  }

  /// <summary>The command the game answered with a question, if the last reply was one.</summary>
  private string _askedAbout;

  /// <summary>The commands, not directions, the player typed in the room they're in, oldest first (see Split).</summary>
  private readonly List<DoneInRoom> _doneHere = new();

  /// <summary>The label of a join between a moving room's stops when nothing the player did moved it.</summary>
  public const string ByItself = "(by itself)";

  /// <summary>
  ///   Commands that don't move a room: the player opens the door, looks about or picks things up after pulling the
  ///   peg that moved it, before going out to find it's somewhere else.
  /// </summary>
  private static readonly string[] _staysPut =
  {
    "open", "close", "shut", "look", "l", "examine", "x", "see", "read", "search", "listen", "smell", "touch", "feel",
    "take", "get", "drop", "put", "inventory", "i", "lock", "unlock", "wait", "z", "score", "save", "light", "unlight"
  };

  /// <summary>
  ///   What moved the room the player was in ("pull first peg"): the last command they typed in it that could have
  ///   (not "open closet door", typed after it), else the last command, else <see cref="UnmappedWay" />.
  /// </summary>
  private string WhatMovedIt()
  {
    var index = CouldHaveMovedIt(null);
    return index >= 0 ? _doneHere[index].Label : _doneHere.Count > 0 ? _doneHere[^1].Label : UnmappedWay;
  }

  private static string FirstWord(string text) =>
    text?.Split(_wordSeparators, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

  /// <summary>
  ///   Of the commands typed in the room, the newest that could have moved it: one starting like a command known to
  ///   move <paramref name="verbs" /> ("pull second peg" after "pull first peg"), else one that isn't opening the door
  ///   or looking about. -1 for none.
  /// </summary>
  private int CouldHaveMovedIt(ICollection<string> verbs)
  {
    if (verbs is { Count: > 0 })
      for (var index = _doneHere.Count - 1; index >= 0; index--)
        if (verbs.Contains(FirstWord(_doneHere[index].Label)))
          return index;
    for (var index = _doneHere.Count - 1; index >= 0; index--)
    {
      var word = FirstWord(_doneHere[index].Label);
      if (word != null && !_staysPut.Contains(word, StringComparer.OrdinalIgnoreCase)) return index;
    }

    return -1;
  }

  /// <summary>The joins between a moving room and its stops.</summary>
  private static IEnumerable<Connection> JoinsBetweenStops(Room root) =>
    Trizbort.Domain.Application.Project.Current.Elements.OfType<Connection>().Where(connection =>
      connection.GetSourceRoom() is { } from && connection.GetTargetRoom() is { } to && from != to &&
      MovingRootOrNull(from) == root && MovingRootOrNull(to) == root);

  /// <summary>
  ///   Asks what moved the room the player was in (<paramref name="here" />), now they've come out in
  ///   <paramref name="comeOutIn" />: one of the commands typed in it, or nothing they did. The command suggested is one
  ///   like those known to move it, else the newest that could have; "nothing" when it has moved by itself before and
  ///   nothing typed looks like what moves it. Returns the label for the join.
  /// </summary>
  private async Task<string> AskWhatMovedItAsync(Room here, string comeOutIn, CancellationToken token)
  {
    if (_doneHere.Count == 0) return ByItself;
    var root = MovingRootOrNull(here) ?? here;
    var known = JoinsBetweenStops(root).SelectMany(connection => JoinWays.Commands(JoinWays.Of(connection))).ToList();
    var verbs = new HashSet<string>(known.Where(command => command != ByItself && command != UnmappedWay)
      .Select(FirstWord).Where(word => word != null), StringComparer.OrdinalIgnoreCase);
    var suggested = CouldHaveMovedIt(verbs);
    if (known.Contains(ByItself) && (suggested < 0 || !verbs.Contains(FirstWord(_doneHere[suggested].Label))))
      suggested = -1;

    var choice = await Prompts.ChooseWhatMovedItAsync(root, comeOutIn, _doneHere.ToList(), suggested, token);
    if (choice == null) return UnmappedWay;
    if (choice.ByItself) return ByItself;
    return string.IsNullOrWhiteSpace(choice.Command) ? UnmappedWay : choice.Command.Trim();
  }

  /// <summary>
  ///   Whether a join labelled with what moves it (not "?") leads from <paramref name="here" /> to
  ///   <paramref name="stop" />: the way between them is known.
  /// </summary>
  private static bool LeadsByCommand(Room here, Room stop)
  {
    foreach (var connection in here.GetConnections())
    {
      if (OtherEnd(connection, here) != stop) continue;
      var fromStart = connection.GetSourceRoom() == here;
      if (!fromStart && connection.Flow == ConnectionFlow.OneWay) continue;
      if (JoinWays.Of(connection).Any(way => way.IsCommand && way.Text != UnmappedWay &&
                                             (connection.Flow == ConnectionFlow.TwoWay || way.AtStart == fromStart)))
        return true;
    }

    return false;
  }

  /// <summary>"Cupboard (2)" for "Cupboard", or the next number free.</summary>
  /// <summary>
  ///   Puts <paramref name="room" /> right beside <paramref name="anchor" />, across the way the player went (east of it
  ///   for north or south, south of it for east or west), close enough to read as a pair: one place at different
  ///   times.
  /// </summary>
  private static void PutBeside(Room room, Room anchor, MappableDirection direction)
  {
    if (room == null || anchor == null || room == anchor) return;
    var point = CompassPointHelper.GetCompassDirection(direction);
    var across = point is CompassPoint.East or CompassPoint.West;
    var gap = Trizbort.Setup.Settings.GridSize / 2f;
    room.Position = Trizbort.Setup.Settings.Snap(across
      ? new Vector(anchor.Position.X, anchor.Position.Y + anchor.Height + gap)
      : new Vector(anchor.Position.X + anchor.Width + gap, anchor.Position.Y));
    // the pair stays together: tidying round them later leaves both where they are (drag them to move them)
    room.PlacedByHand = true;
    anchor.PlacedByHand = true;
  }

  /// <summary>
  ///   A new room reached by a command typed in this room before, that led to <paramref name="before" /> then
  ///   ("enter closet": the Top of Closet, now the Closet): made as the user answered the same-way question.
  /// </summary>
  private Room NewRoomByCommand(string roomName, Room before, AutomapSameDirectionResult decision, string movedBy,
    string line)
  {
    var here = _lastKnownRoom;
    var command = _lastJourneyCommand;
    Room from;
    switch (decision)
    {
      case AutomapSameDirectionResult.KeepRoom1:
        return before;
      case AutomapSameDirectionResult.Moves:
        from = NewStop(here, movedBy);
        break;
      case AutomapSameDirectionResult.DifferentRoom:
        from = SplitOffArrival(here) ?? SplitRoom(here, WhatMovedIt());
        break;
      case AutomapSameDirectionResult.Split:
        from = SplitRoom(here, movedBy);
        break;
      default:
        from = here;
        break;
    }

    var room = _canvas.CreateRoom(from, roomName);
    _canvas.ConnectByCommand(from, room, command);
    switch (decision)
    {
      case AutomapSameDirectionResult.KeepRoom2:
        _canvas.RemoveRoom(before);
        break;
      case AutomapSameDirectionResult.SamePlace:
      case AutomapSameDirectionResult.KeepBoth:
      {
        // beside the room the command led to before, on the side away from here
        var across = Math.Abs(before.InnerBounds.Center.X - here.InnerBounds.Center.X) >=
                     Math.Abs(before.InnerBounds.Center.Y - here.InnerBounds.Center.Y);
        PutBeside(room, before, across ? MappableDirection.East : MappableDirection.South);
        Trace("{0}: {1} and {2} are one place at different times.", FormatTranscriptLineForDisplay(line),
          before.Name, roomName);
        break;
      }
    }

    Trace("{0}: {1} reached from {2} by \"{3}\".", FormatTranscriptLineForDisplay(line), roomName, from.Name, command);
    return room;
  }

  /// <summary>How the player last came into a room: from where, which way, and what the game showed.</summary>
  private sealed record Arrival(Room From, MappableDirection? Direction, string Journey, Room To, string Description,
    bool Assumed = false, bool New = false, bool Followed = false);

  private Arrival _arrival;

  /// <summary>
  ///   Splits <paramref name="here" />, the room the player left, into two places alike ("Cupboard (2)"), the second
  ///   reached from the first by what was done there ("pull peg": a lift).
  /// </summary>
  private Room SplitRoom(Room here, string movedBy)
  {
    var second = _canvas.CreateRoom(here, SplitName(here.Name));
    foreach (var description in here.Descriptions) second.AddDescription(description);
    second.IsDark = here.IsDark;
    _canvas.ConnectByCommand(here, second, movedBy ?? WhatMovedIt());
    return second;
  }

  /// <summary>
  ///   <paramref name="here" /> isn't the room automap took it for, but another with its name: makes that room
  ///   ("Maze (2)", with what the game showed on the way in), and moves the way the player came in over to it, taking
  ///   it off the join to <paramref name="here" /> (and the join too, when nothing seen is left on it). Returns the new
  ///   room, or null when the way in isn't known.
  /// </summary>
  private Room SplitOffArrival(Room here)
  {
    var arrival = _arrival;
    if (arrival == null || here == null || _canvas.ResolveRoom(arrival.To) != here) return null;
    var from = _canvas.ResolveRoom(arrival.From);
    if (from == null || (from == here && arrival.Direction == null && arrival.Journey == null)) return null;

    // the way the player went from the room they came from (up, from the chimney below, when automap took it for a
    // loop back into the same chimney), else beside it (Lee, 24 Nov 2026: beside the room left, not the one automap
    // wrongly took it for, wherever that is on the map)
    var name = SplitName(here.Name);
    var room = arrival.Direction is { } way
      ? _canvas.CreateRoom(from, way, name, name)
      : _canvas.CreateRoom(from, name);
    if (!string.IsNullOrWhiteSpace(arrival.Description)) room.AddDescription(arrival.Description);
    room.IsDark = here.IsDark;
    if (arrival.Direction is { } direction)
    {
      _canvas.ForgetWay(from, direction, here);
      DropJoinIfNothingSeen(from, here);
      _canvas.Connect(from, direction, room, _settings.AssumeTwoWayConnections);
    }
    else
    {
      foreach (var join in JoinsBetween(from, here))
        if (JoinWays.Of(join).All(way => !way.Seen || (way.IsCommand && Matches(way.Text, arrival.Journey))))
          Trizbort.Domain.Application.Project.Current.Elements.Remove(join);
      _canvas.ConnectByCommand(from, room, arrival.Journey);
    }

    _arrival = arrival with { To = room, Assumed = false };
    return room;

    static bool Matches(string one, string two) =>
      string.Equals(one?.Trim(), two?.Trim(), StringComparison.OrdinalIgnoreCase);
  }

  private static List<Connection> JoinsBetween(Room one, Room two) =>
    one.GetConnections().Where(join =>
      (join.GetSourceRoom() == one && join.GetTargetRoom() == two) ||
      (join.GetSourceRoom() == two && join.GetTargetRoom() == one)).Distinct().ToList();

  /// <summary>Removes joins between the two rooms that only automap's assumptions are left on.</summary>
  private static void DropJoinIfNothingSeen(Room one, Room two)
  {
    foreach (var join in JoinsBetween(one, two))
      if (!JoinWays.Of(join).Any(way => way.Seen))
        Trizbort.Domain.Application.Project.Current.Elements.Remove(join);
  }

  /// <summary>
  ///   Where a new room for the heading automap is asking about would go: where automap would put it, the way the
  ///   player went from the room they were in (beside it after a command). Null when automap doesn't know where the
  ///   player came from.
  /// </summary>
  public Rect? NewRoomPreview()
  {
    if (_canvas == null) return null;
    // putting a guess right (Wrong Room: Choose...): where Split would put it, the way the player went from the room
    // they came from, not the last move's (Lee, 24 Nov 2026: east from the maze, previewed to the west, as "drop
    // rod" came between)
    if (_correcting is { } arrival)
    {
      var source = _canvas.ResolveRoom(arrival.From);
      return _canvas.NewRoomBounds(source, arrival.Direction);
    }

    var from = CurrentRoom;
    if (from == null) return null;
    return _canvas.NewRoomBounds(from, _lastMoveDirection);
  }

  /// <summary>The guess being put right while Wrong Room: Choose... asks which room it is: for the preview.</summary>
  private Arrival _correcting;

  /// <summary>
  ///   Whether the room automap has the player in can be split off as a different room (<see cref="SplitCurrentRoomAsync" />):
  ///   the way they came in is known.
  /// </summary>
  public bool CanSplitCurrentRoom =>
    Running && !_suspended && _arrival != null && CurrentRoom is { } here && _canvas.ResolveRoom(_arrival.To) == here &&
    _canvas.ResolveRoom(_arrival.From) is { } from && (from != here || _arrival.Direction != null || _arrival.Journey != null);

  /// <summary>
  ///   "This is a different room": the room automap has the player in isn't the one on the map with its name, but
  ///   another (its exits go elsewhere). Makes the new room ("Maze (2)"), moves the way the player came in over to it,
  ///   and carries on from there. One undo step. Returns false when the way in isn't known.
  /// </summary>
  public async Task<bool> SplitCurrentRoomAsync()
  {
    if (!CanSplitCurrentRoom) return false;
    var here = CurrentRoom;
    Room room;
    using (await BeginBatchAsync(new UiText("undo.automapADifferent", here.Name), CancellationToken.None))
      room = SplitOffArrival(here);
    if (room == null) return false;

    _lastKnownRoom = room;
    _doneHere.Clear();
    _pendingStubRemoval = null;
    _canvas.FollowRoom(room);
    Status = new UiText("automap.status.youreInNot", room.Name, here.Name);
    return true;
  }

  /// <summary>
  ///   Whether automap guessed which room the player came into, without asking, where other rooms share its name: back
  ///   in the gold maze room, say, when it was another maze room. <see cref="CorrectArrivalAsync" /> puts it right.
  ///   Lee, 21 Nov 2026: a button for "the last assumption was wrong". Following the map's join to a room no other
  ///   shares its name with is no guess (22 Nov); coming a new way to one already on the map is.
  /// </summary>
  public bool CanCorrectArrival =>
    CanSplitCurrentRoom && _arrival.Assumed &&
    (Named(CurrentRoom.Name).Count > 1 || (!_arrival.New && !_arrival.Followed));

  /// <summary>
  ///   What automap guessed, and why, to show above the buttons: following the map's join ("West from Maze (coins)
  ///   leads to Maze (keys) on the map, so automap took you to be there. The maze rooms all look alike, so it may be
  ///   another."), a room with the same name and description, or a new room where others have its name.
  /// </summary>
  public UiText ArrivalAssumption
  {
    get
    {
      if (!CanCorrectArrival) return null;
      var project = Trizbort.Domain.Application.Project.Current;
      var here = Trizbort.Editor.RoomSplit.Called(project, CurrentRoom);
      var from = _canvas.ResolveRoom(_arrival.From);
      // the way, as a sentence starts: "West", "\"enter boat\"", "That way"
      var start = _arrival.Direction is { } direction
        ? new UiText("automap.arrival.way." + direction.ToString().ToLowerInvariant())
        : string.IsNullOrWhiteSpace(_arrival.Journey)
          ? new UiText("automap.arrival.thatWay")
          : new UiText("automap.arrival.command", _arrival.Journey.Trim());
      var fromName = from == null ? new UiText("automap.arrival.roomBefore") : Trizbort.Editor.RoomSplit.Called(project, from);
      var alike = Named(CurrentRoom.Name).Count;
      // Lee, 24 Nov 2026: not "Rooms called Kitchen look alike": say only what's so, that others share the name
      var lookAlike = alike switch
      {
        2 => new UiText("automap.arrival.anotherCalled", CurrentRoom.Name),
        > 2 => new UiText("automap.arrival.othersCalled", Count(alike - 1), CurrentRoom.Name),
        _ => UiText.Plain(string.Empty)
      };
      if (_arrival.New)
        return alike == 2
          ? new UiText("automap.arrival.newAnother", start, fromName, here)
          : new UiText("automap.arrival.newOthers", start, fromName, here, alike - 1);
      if (_arrival.Followed)
        return from == CurrentRoom
          ? new UiText("automap.arrival.followedBack", start, here, lookAlike)
          : new UiText("automap.arrival.followed", start, fromName, here, lookAlike);
      // a way not tried before ("unexplored": Lee, 24 Nov 2026, as "isn't on the map yet" jarred once it was drawn)
      if (from == CurrentRoom) return new UiText("automap.arrival.unexploredLoop", start, here, lookAlike);
      return new UiText("automap.arrival.unexplored", start, fromName, here, lookAlike);
    }
  }

  /// <summary>A count to start a sentence: "Two", up to "Nine", then figures.</summary>
  private static UiText Count(int n) =>
    n is >= 2 and <= 9 ? new UiText("number.start." + n) : UiText.Plain(n.ToString(System.Globalization.CultureInfo.CurrentCulture));

  /// <summary>Automap guessed right: the guess is put away.</summary>
  public void AcceptArrival()
  {
    if (_arrival != null) _arrival = _arrival with { Assumed = false };
  }

  /// <summary>
  ///   The room the player came into isn't the one automap took it for: asks which it is, of the other rooms with its
  ///   name and description, or a new one, and moves the way in there. One undo step. False when cancelled.
  /// </summary>
  public async Task<bool> CorrectArrivalAsync(CancellationToken token = default)
  {
    if (!CanCorrectArrival) return false;
    var here = CurrentRoom;
    var arrival = _arrival;
    // a new room: any other with its name may be it, described differently now; one on the map: the others alike
    var others = Named(here.Name).Where(room => room != here && (arrival.New ||
      string.IsNullOrWhiteSpace(arrival.Description) || room.Descriptions.Count == 0 ||
      room.Descriptions.Any(description => SameFirstSentence(description, arrival.Description)))).ToList();
    RoomDisambiguation choice;
    _correcting = arrival;
    try
    {
      choice = await Prompts.DisambiguateRoomAsync(here.Name, arrival.Description, others, token);
    }
    finally
    {
      _correcting = null;
    }

    token.ThrowIfCancellationRequested();
    if (choice.Skip) return false;
    // a new room it is: as automap had it
    if (arrival.New && (choice.NewRoom || choice.Chosen == null)) return false;
    if (choice.NewRoom || choice.Chosen == null) return await SplitCurrentRoomAsync();

    var to = _canvas.ResolveRoom(choice.Chosen);
    here = _canvas.ResolveRoom(here);
    var from = _canvas.ResolveRoom(arrival.From);
    if (to == null || here == null || from == null || to == here) return false;
    using (await BeginBatchAsync(new UiText("undo.automapYoureIn", to.Name), CancellationToken.None))
    {
      if (arrival.New)
      {
        // the room made for it goes: it's the room picked, described differently now
        var project = Trizbort.Domain.Application.Project.Current;
        foreach (var join in here.GetConnections().Distinct().ToList()) project.Elements.Remove(join);
        _canvas.RemoveRoom(here);
        if (!string.IsNullOrWhiteSpace(arrival.Description)) to.AddDescription(arrival.Description);
        if (arrival.Direction is { } way) _canvas.Connect(from, way, to, _settings.AssumeTwoWayConnections);
        else _canvas.ConnectByCommand(from, to, arrival.Journey);
      }
      else if (arrival.Direction is { } direction)
      {
        _canvas.ForgetWay(from, direction, here);
        DropJoinIfNothingSeen(from, here);
        _canvas.Connect(from, direction, to, _settings.AssumeTwoWayConnections);
      }
      else
      {
        foreach (var join in JoinsBetween(from, here))
          if (JoinWays.Of(join).All(way => !way.Seen || (way.IsCommand && string.Equals(way.Text?.Trim(),
                arrival.Journey?.Trim(), StringComparison.OrdinalIgnoreCase))))
            Trizbort.Domain.Application.Project.Current.Elements.Remove(join);
        _canvas.ConnectByCommand(from, to, arrival.Journey);
      }
    }

    _arrival = arrival with { To = to, Assumed = false };
    _lastKnownRoom = to;
    _doneHere.Clear();
    _pendingStubRemoval = null;
    _canvas.FollowRoom(to);
    Status = new UiText("automap.status.youreInNotTaken", to.Name);
    return true;
  }

  /// <summary>
  ///   The name for the other of two places with one name: the same name, as the game calls it ("Maze"), so automap
  ///   knows it by its name when the player comes back. Lee, 21 Nov 2026: "Maze (2)" isn't the name of the location.
  /// </summary>
  private static string SplitName(string name) => name;

  /// <summary>
  ///   The room at the other end of a join labelled with the last command: the player is there once the game has
  ///   replied, unless the reply shows them somewhere else.
  /// </summary>
  private List<Room> _followTo;

  /// <summary>
  ///   Of the rooms a way leads to that the heading names, the one the player is in: the only one, or the one whose
  ///   description starts the same way. With several and no description, the first; with several and a description
  ///   none of them has, null (it's worked out as for any heading, asking if need be).
  /// </summary>
  private static Room OneOf(IReadOnlyList<Room> rooms, string description)
  {
    if (rooms.Count <= 1) return rooms.FirstOrDefault();
    if (string.IsNullOrWhiteSpace(description)) return rooms[0];
    return rooms.FirstOrDefault(room => room.Descriptions.Any(known => SameFirstSentence(known, description)));
  }

  private async Task FollowAsync(Room room, CancellationToken token)
  {
    using (await BeginBatchAsync(new UiText("undo.automapRoom", room.Name), token))
    {
      NowInRoom(room);
    }

    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    _pendingStubRemoval = null;
    Trace("Automap: followed the join labelled \"{0}\" to {1}.", _lastCommand, room.Name);
  }

  /// <summary>
  ///   A join from where the player is, labelled with the command they typed (or with it and the command it answers,
  ///   "pull peg" then "first" for "pull first peg"): the user drew it for a way automap can't see, such as a lift.
  ///   Returns the rooms at the other ends of all such joins (one label can lead to different rooms at different
  ///   times), or null. Words count in any order, and "the", "a" and "an" don't count.
  /// </summary>
  private List<Room> LabelledJoinEnd(string command, string asked)
  {
    RefreshLastKnownRoom();
    var here = _lastKnownRoom;
    if (here == null) return null;
    var tries = new List<string> { command };
    if (asked != null) tries.Add(asked + " " + command);
    var ends = new List<Room>();

    foreach (var connection in here.GetConnections())
    {
      var to = OtherEnd(connection, here);
      if (to == null || to == here) continue;
      if (connection.Flow == ConnectionFlow.OneWay && connection.GetSourceRoom() != here) continue;
      var labels = new[] { connection.MidText, connection.GetSourceRoom() == here ? connection.StartText : connection.EndText };
      var match = labels.Where(label => !string.IsNullOrWhiteSpace(label))
        .SelectMany(label => label.Split('/'))
        .FirstOrDefault(label => tries.Any(attempt => SameWords(label, attempt)));
      if (match != null && !ends.Contains(Real(to))) ends.Add(Real(to));
    }

    return ends.Count == 0 ? null : ends;
  }

  private static readonly string[] _articles = { "the", "a", "an" };

  /// <summary>The same words, in any order, leaving out "the", "a" and "an".</summary>
  private static bool SameWords(string a, string b)
  {
    static List<string> Words(string text) => text.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)
      .Select(word => word.ToLowerInvariant()).Where(word => !_articles.Contains(word)).OrderBy(word => word).ToList();
    var first = Words(a);
    return first.Count > 0 && first.SequenceEqual(Words(b));
  }

  private static readonly string[] _notJourneys =
  {
    "undo", "restore", "load", "restart", "quit", "q", "save", "look", "l", "again", "g", "oops", "script", "unscript",
    "transcript",
    // answers to the game's questions ("Do you want to be reincarnated?", "Are you sure you want to quit?")
    "yes", "y", "no"
  };

  /// <summary>
  ///   The game says the player died, or the game is over ("You have died", "You are dead", "*** You have won ***").
  ///   What follows (a reincarnation, a restart) is no journey from the room they were in.
  /// </summary>
  public static bool IsDeathOrEnd(string line)
  {
    if (string.IsNullOrWhiteSpace(line)) return false;
    return _deathOrEnd.IsMatch(line);
  }

  private static readonly System.Text.RegularExpressions.Regex _deathOrEnd = new(
    @"\byou(?: have|'ve| are|'re)? (?:died|dead|been killed)\b|\byou die\b|^\s*\*{2,}.*\*{2,}\s*$",
    System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

  /// <summary>
  ///   A command that could take the player to another room without a compass direction. Not the automap commands,
  ///   and not undo/restore/restart and the like, which move the player without a journey.
  /// </summary>
  private bool IsPossibleJourney(string command)
  {
    if (string.IsNullOrWhiteSpace(command)) return false;
    var trimmed = command.Trim();
    if (trimmed.StartsWith(_settings.AddRegionCommand, StringComparison.OrdinalIgnoreCase) ||
        trimmed.StartsWith(_settings.AddObjectCommand, StringComparison.OrdinalIgnoreCase))
      return false;
    var firstWord = trimmed.Split(_wordSeparators, StringSplitOptions.RemoveEmptyEntries)[0];
    return !_notJourneys.Contains(firstWord, StringComparer.OrdinalIgnoreCase);
  }

  private void ProcessPromptCommandCore(string command)
  {
    // unless we find one, this command does not involve moving in a given direction
    _lastMoveDirection = null;

    // first process trizbort commands
    if (command.ToUpper().StartsWith(_settings.AddRegionCommand.ToUpper()))
    {
      var regionName = command.Substring(_settings.AddRegionCommand.Length).Trim();

      // tracking only: the map stays as it is
      if (!string.IsNullOrEmpty(regionName) && _lastKnownRoom != null && !_suspended)
      {
        // region already exists, just set the room to it
        if (Settings.Regions.Find(p => p.RegionName.Equals(regionName, StringComparison.OrdinalIgnoreCase)) == null)
          Settings.Regions.Add(
            new Region { RegionName = regionName, TextColor = Settings.Color[Colors.Subtitle], RColor = Color.White });
        _lastKnownRoom.Region = regionName;
      }

      return;
    }

    if (command.ToUpper().StartsWith(_settings.AddObjectCommand.ToUpper()))
    {
      // the user wants to add an object to the map
      var objectName = command.Substring(_settings.AddObjectCommand.Length).Trim();

      // tracking only: the map stays as it is
      if (!string.IsNullOrEmpty(objectName) && _lastKnownRoom != null && !_suspended)
      {
        if (!string.IsNullOrEmpty(_lastKnownRoom.Objects))
        {
          var alreadyExists = false;
          foreach (var line in _lastKnownRoom.Objects.Replace("\r", string.Empty).Split(
                     new[] { '\n' },
                     StringSplitOptions.RemoveEmptyEntries))
            if (StringComparer.InvariantCultureIgnoreCase.Compare(line.Trim(), objectName) == 0)
            {
              alreadyExists = true;
              break;
            }

          if (!alreadyExists) _lastKnownRoom.Objects += "\r\n" + objectName;
        }
        else
        {
          _lastKnownRoom.Objects = objectName;
        }
      }

      return;
    }


    // TODO: We entirely don't handle "go east. n. s then w." etc. and I don't see an easy way of doing so.

    // split the command into individual words
    var parts = command.Split(_wordSeparators, StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 0)
      // there's no command left over
      return;

    // strip out words we consider fluff, like "to".
    var words = new List<string>();
    foreach (var word in parts)
    {
      var stripWord = false;
      foreach (var strippable in _wordsToStripFromCommands)
        if (StringComparer.InvariantCultureIgnoreCase.Compare(word, strippable) == 0)
        {
          stripWord = true;
          break;
        }

      if (word[0] == '[')
        for (var temp = 1; temp < word.Length; temp++)
        {
          if (word[temp] == ']')
          {
            stripWord = true;
            break;
          }

          if (word[temp] < '0' || word[temp] > '9') break;
        }

      if (stripWord) continue;

      words.Add(word);
    }

    // if the command starts with a word meaning "go", remove it.
    if (words.Count > 0)
      foreach (var wordMeaningGo in _wordsMeaningGo)
        if (StringComparer.InvariantCultureIgnoreCase.Compare(words[0], wordMeaningGo) == 0)
        {
          words.RemoveAt(0);
          break;
        }

    if (words.Count == 2 && words[0].Equals("trypush"))
      foreach (var pair in _namesForMovementCommands)
      {
        var direction = pair.Key;
        var wordsForDirection = pair.Value;
        foreach (var wordForDirection in wordsForDirection)
          if (StringComparer.InvariantCultureIgnoreCase.Compare(words[1], wordForDirection) == 0)
          {
            if (_lastKnownRoom == null) continue;
            var delta = CompassPointHelper.GetAutomapDirectionVector(CompassPointHelper.GetCompassDirection(direction));
            delta.X *= _lastKnownRoom.Width + Settings.PreferredDistanceBetweenRooms;
            delta.X += _lastKnownRoom.X;
            delta.Y *= _lastKnownRoom.Height + Settings.PreferredDistanceBetweenRooms;
            delta.Y += _lastKnownRoom.Y;
            _lastKnownRoom.Position = Settings.Snap(delta);
          }
      }

    // look for custom tb trizbort commands
    if (words.Count > 0)
      if (words[0].Equals("tb", StringComparison.OrdinalIgnoreCase))
        if (words.Count > 1)
        {
          if (words[1].Equals("dotted", StringComparison.OrdinalIgnoreCase)) UseDottedConnection = true;

          if (words[1].Equals("exit", StringComparison.OrdinalIgnoreCase))
            if (words.Count > 2)
            {
              var direction = GetDirection(words[2]);
              if (direction != MappableDirection.None)
                _canvas.AddExitStub(_lastKnownRoom, direction);
            }

          if (words[1].Equals("noexit", StringComparison.OrdinalIgnoreCase))
            if (words.Count > 2)
            {
              var direction = GetDirection(words[2]);
              if (direction != MappableDirection.None)
                _canvas.RemoveExitStub(_lastKnownRoom, direction);
            }
        }


    // we should have just one word left
    if (words.Count != 1)
      // we have no words left, or more than one
      return;

    // the word we have left is hopefully a direction
    var possibleDirection = words[0];

    // work out which direction it is, if any
    foreach (var pair in _namesForMovementCommands)
    {
      var direction = pair.Key;
      var wordsForDirection = pair.Value;
      foreach (var wordForDirection in wordsForDirection)
        if (StringComparer.InvariantCultureIgnoreCase.Compare(possibleDirection, wordForDirection) == 0)
        {
          // aha, we know which direction it was
          _lastMoveDirection = direction;

          // remove any stub exit in this direction: we'll either add a proper connection shortly, or the player
          // can't go that way. Done with the response, so the move is one undo step.
          if (_lastKnownRoom != null) _pendingStubRemoval = (_lastKnownRoom, _lastMoveDirection.Value);

          return;
        }
    }

    // the word wasn't for a direction after all.
  }

  private MappableDirection GetDirection(string possibleDirection)
  {
    foreach (var pair in _namesForMovementCommands)
    {
      var direction = pair.Key;
      var wordsForDirection = pair.Value;
      foreach (var wordForDirection in wordsForDirection)
        if (StringComparer.InvariantCultureIgnoreCase.Compare(possibleDirection, wordForDirection) == 0)
          return direction;
    }

    return MappableDirection.None;
  }


  #region Private Member Variables

  private Room _lastKnownRoom;
  private bool _seenCommand;
  private string _lastJourneyCommand;
  private Room _startRoom;

  /// <summary>The last command typed at a prompt.</summary>
  private string _lastCommand;

  /// <summary>
  ///   The exit stub to remove for the direction the player just tried. It is removed with the response, so a move
  ///   and its stub are one undo step; if no room follows (the way is blocked) it goes at the next command.
  /// </summary>
  private (Room Room, MappableDirection Direction)? _pendingStubRemoval;
  private string _gameName = string.Empty;

  private MappableDirection? _lastMoveDirection;

  private IAutomapCanvas _canvas;

  private AutomapSettings _settings;
  private volatile bool _stepNow;
  private volatile bool _moveByMove;
  private int _movesToPlay;
  private readonly List<string> _screen = new();
  private string _failureReason = string.Empty;

  private CancellationTokenSource _tokenSource;

  private static readonly char[] _wordSeparators = { ' ' };
  private static readonly string[] _roomDecorativeSuffixMarkers = { ",", "(", "[", "{", " - " };
  private static readonly string[] _promptMarkers = { ">" };
  private const int MaxCharactersBeforePrompt = 42;

  //static readonly string[] s_commandSeparators = { ".", " then " };
  private static readonly string[] _wordsToStripFromCommands = { "the", "a", "to", "on" };
  private static readonly string[] _wordsMeaningGo = { "go", "walk", "move" };

  private static readonly Dictionary<MappableDirection, List<string>> _namesForMovementCommands = new() {
    { MappableDirection.North, new List<string> { "north", "n", "fore", "f" } },
    { MappableDirection.South, new List<string> { "south", "s", "aft", "a" } },
    { MappableDirection.East, new List<string> { "east", "e", "starboard", "sb" } },
    { MappableDirection.West, new List<string> { "west", "w", "port", "p" } },
    { MappableDirection.NorthEast, new List<string> { "northeast", "ne" } },
    { MappableDirection.SouthEast, new List<string> { "southeast", "se" } },
    { MappableDirection.SouthWest, new List<string> { "southwest", "sw" } },
    { MappableDirection.NorthWest, new List<string> { "northwest", "nw" } },
    { MappableDirection.Up, new List<string> { "up", "u" } },
    { MappableDirection.Down, new List<string> { "down", "d" } },
    { MappableDirection.In, new List<string> { "in", "inside" } },
    { MappableDirection.Out, new List<string> { "out", "outside" } }
  };

  private static readonly Dictionary<List<MappableDirection>, List<string>> _namesForExitsInRoomDescriptions = new() {
    {
      new List<MappableDirection> { MappableDirection.North },
      new List<string> { "north", "northward", "fore", "northern" }
    }, {
      new List<MappableDirection> { MappableDirection.South },
      new List<string> { "south", "southward", "aft", "southern" }
    }, {
      new List<MappableDirection> { MappableDirection.East },
      new List<string> { "east", "eastward", "starboard", "eastern" }
    }, {
      new List<MappableDirection> { MappableDirection.West }, new List<string> { "west", "westward", "port", "western" }
    }, {
      new List<MappableDirection> { MappableDirection.NorthEast },
      new List<string> { "northeast", "northeastward", "northeastern" }
    }, {
      new List<MappableDirection> { MappableDirection.SouthEast },
      new List<string> { "southeast", "southeastward", "southeastern" }
    }, {
      new List<MappableDirection> { MappableDirection.SouthWest },
      new List<string> { "southwest", "southwestward", "southwestern" }
    }, {
      new List<MappableDirection> { MappableDirection.NorthWest },
      new List<string> { "northwest", "northwest", "northwestern" }
    }, {
      new List<MappableDirection> { MappableDirection.Up },
      new List<string> { "up", "upward", "upwards", "ascend", "above" }
    }, {
      new List<MappableDirection> { MappableDirection.Down },
      new List<string> { "down", "downward", "downwards", "descend", "below" }
    }, {
      new List<MappableDirection> {
        MappableDirection.North, MappableDirection.South, MappableDirection.East, MappableDirection.West,
        MappableDirection.NorthEast, MappableDirection.NorthWest, MappableDirection.SouthEast,
        MappableDirection.SouthWest
      },
      new List<string> { "all directions", "every direction" }
    }
  };

  #endregion

  #region Static Initialization

  // This implements the static initialization design pattern for a singleton.
  // It prevents having two automap instances trying to write to the map simultaneously.

  /// <summary>
  ///   Deprecated adapter kept for tests: called (message, title) in addition to
  ///   <see cref="IEditorPrompts.ShowMessageAsync" />. The app reports errors through the prompts only.
  /// </summary>
  public static Action<UiText, UiText> ErrorReporter { get; set; }

  public IEditorPrompts Prompts { get; set; } = NonInteractiveEditorPrompts.Instance;

  public Automap() : this((msg, title) => ErrorReporter?.Invoke(msg, title), NonInteractiveEditorPrompts.Instance)
  {
  }

  public Automap(Action<UiText, UiText> reportError, IEditorPrompts prompts)
  {
    _reportError = reportError;
    Prompts = prompts ?? NonInteractiveEditorPrompts.Instance;
    Status = new UiText("automap.status.notRunning");
  }

  private void InitializeRun(IAutomapCanvas canvas, AutomapSettings settings)
  {
    _canvas = canvas;
    _settings = settings;
    _canvas.BeginRun();
    _canvas.MakeSpaceForNewRooms = settings.AutoTidy;
    _canvas.AbbreviateDirections = settings.AbbreviateDirections;
    _seenCommand = false;
    _startRoom = null;
    _lastCommand = null;
    _pendingStubRemoval = null;
    _lastKnownRoom = null;
    _notOnMap = null;
    _lastMoveDirection = null;
    _lastJourneyCommand = null;
    _gameName = string.Empty;
    _stepNow = false;
    _moveByMove = settings.MoveByMove;
    _waitedForGame = false;
    GameWentOn = false;
    _suspended = false;
    _pausedFrom = null;
    _dark = null;
    _seenInTheDark = false;
    _askedAbout = null;
    _followTo = null;
    _doneHere.Clear();
    Volatile.Write(ref _movesToPlay, 0);
    Volatile.Write(ref _movesBack, 0);
    _movePoints.Clear();
    _linesRead = 0;
    NextCommand = null;
    lock (_screen) _screen.Clear();
    ScreenChanged?.Invoke();
    UseDottedConnection = false;
  }

  public static Automap Instance { get; } = new();

  #region A way that now leads somewhere new

  /// <summary>
  ///   The way the player went was seen leading to <paramref name="existing" />, and now leads to
  ///   <paramref name="roomName" />. Both are real, so both are kept, unless the user says the room they left moves (a
  ///   lift) or was another room with its name (a maze). The app asks (the move waits for the answer); tests and
  ///   headless runs keep both.
  /// </summary>
  private Task<AutomapSameDirectionResult> AnswerSameWayAsync(Room existing, string roomName, CancellationToken token)
  {
    return Prompts.ChooseSameWayAsync(_lastKnownRoom, WayWord(), existing, roomName, token);
  }

  private UiText WayWord() =>
    _lastMoveDirection is { } direction ? new UiText("direction." + direction.ToString().ToLowerInvariant())
    : _lastJourneyCommand != null ? UiText.Plain(_lastJourneyCommand)
    : new UiText("automap.thatWay");

  #endregion

  #endregion

  #region Public Interface

  public void Step()
  {
    _stepNow = true;
  }

  /// <summary>The transcript automap is reading (the full path), or empty when it isn't running.</summary>
  public string TranscriptPath => Running ? _settings.FileName ?? string.Empty : string.Empty;

  public void RunToCompletion()
  {
    _settings.SingleStep = false;
    Step();
    PlayToEnd();
  }

  /// <summary>The room automap thinks the player is in, as it is on the map now; null when it doesn't know.</summary>
  public Room CurrentRoom => _lastKnownRoom == null ? null : _canvas?.ResolveRoom(_lastKnownRoom);

  /// <summary>True while the run waits before each move (see <see cref="AutomapSettings.MoveByMove" />).</summary>
  public bool MoveByMove => _moveByMove;

  /// <summary>
  ///   Whether automap tidies the rooms around the player as it goes (and makes space for new rooms), or leaves
  ///   rooms where they are put. Can be switched while automap runs; takes effect from the next move.
  /// </summary>
  public bool AutoTidy
  {
    get => _settings.AutoTidy;
    set
    {
      _settings.AutoTidy = value;
      if (_canvas != null) _canvas.MakeSpaceForNewRooms = value;
    }
  }

  /// <summary>
  ///   Whether "which room?" gets a best guess (by the description) instead of being asked. Turned on by "Don't ask
  ///   again" in the question; can be switched while automap runs, taking effect from the next heading.
  /// </summary>
  public bool BestGuessWhichRoom
  {
    get => _settings.BestGuessWhichRoom;
    set => _settings.BestGuessWhichRoom = value;
  }

  /// <summary>
  ///   Automap Settings changed while automap runs (the automap panel's settings): the options that can change part
  ///   way through take effect from the next move. The transcript, and how the run started (from the end, move by
  ///   move, single step), stay as they are.
  /// </summary>
  public void ChangeSettings(AutomapSettings settings)
  {
    _settings.VerboseTranscript = settings.VerboseTranscript;
    _settings.GuessExits = settings.GuessExits;
    _settings.AssumeTwoWayConnections = settings.AssumeTwoWayConnections;
    _settings.BestGuessWhichRoom = settings.BestGuessWhichRoom;
    _settings.AddObjectCommand = settings.AddObjectCommand;
    _settings.AddRegionCommand = settings.AddRegionCommand;
    _settings.AbbreviateDirections = settings.AbbreviateDirections;
    if (_canvas != null) _canvas.AbbreviateDirections = settings.AbbreviateDirections;
    AutoTidy = settings.AutoTidy;
  }

  /// <summary>The command automap is paused before, while playing move by move; otherwise null.</summary>
  public string NextCommand { get; private set; }

  /// <summary>
  ///   Paused move by move before a command the game wrote while automap waited at the end of the transcript: the
  ///   game is being played now, and automap won't map it until told to go on (Play to the End follows it live).
  /// </summary>
  public bool GameWentOn { get; private set; }

  /// <summary>Automap waited at the end of the transcript for the game to go on (since the last move it paused before).</summary>
  private volatile bool _waitedForGame;

  /// <summary>Play the next move of the transcript, then pause again.</summary>
  public void PlayNextMove()
  {
    _moveByMove = true;
    Interlocked.Increment(ref _movesToPlay);
  }

  /// <summary>Play the rest of the transcript without pausing (and keep following it as the game goes on).</summary>
  public void PlayToEnd()
  {
    _moveByMove = false;
    Volatile.Write(ref _movesToPlay, 0);
    // and no more single stepping (the debug option), as F5 does
    _settings.SingleStep = false;
    _stepNow = true;
  }

  /// <summary>
  ///   Go back a move in the transcript (again to go further), and wait there; the map is left as it is, and playing
  ///   on walks through what's already mapped, putting back anything that's missing.
  /// </summary>
  public void GoBack()
  {
    Interlocked.Increment(ref _movesBack);
  }

  /// <summary>Whether there is a move to go back to.</summary>
  public bool CanGoBack => _movePoints.Count > 1 || (_movePoints.Count == 1 && NextCommand == null);

  /// <summary>How many transcript lines automap has read in this run, as <see cref="ScreenLines" /> holds them.</summary>
  public int ScreenLineCount
  {
    get
    {
      lock (_screen) return _screen.Count;
    }
  }

  /// <summary>
  ///   How many moves are left to play in the transcript as it is now: the command automap is paused before, if
  ///   any, and each command typed after it. Reads the transcript again, so call it once, not on a timer.
  /// </summary>
  public int MovesAhead()
  {
    var fileName = _settings.FileName;
    if (!Running || string.IsNullOrEmpty(fileName)) return 0;
    var skip = _linesRead;
    var moves = string.IsNullOrWhiteSpace(NextCommand) ? 0 : 1;
    try
    {
      using var stream = File.Open(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
      using var reader = new StreamReader(stream);
      var index = 0;
      while (reader.ReadLine() is { } line)
      {
        if (index++ < skip) continue;
        if (IsPrompt(line, out var command) && !string.IsNullOrWhiteSpace(command)) moves++;
      }
    }
    catch (IOException)
    {
    }
    catch (UnauthorizedAccessException)
    {
    }

    return moves;
  }

  /// <summary>
  ///   Where automap is in the transcript: the moves (commands typed at a prompt) played so far, and the moves in the
  ///   transcript as it is now. The transcript is read again only when it has changed, so this is cheap enough for a
  ///   timer even on a long game.
  /// </summary>
  public (int Played, int Total) MoveCount()
  {
    var fileName = _settings.FileName;
    if (!Running || string.IsNullOrEmpty(fileName)) return (0, 0);
    var moves = TranscriptMoveLines(fileName);
    var read = _linesRead;
    // moves whose prompt has been read; the one automap is paused before hasn't been played yet
    var lo = 0;
    var hi = moves.Count;
    while (lo < hi)
    {
      var mid = (lo + hi) / 2;
      if (moves[mid] < read) lo = mid + 1;
      else hi = mid;
    }

    var played = Math.Max(0, lo - (string.IsNullOrWhiteSpace(NextCommand) ? 0 : 1));
    return (played, Math.Max(moves.Count, played));
  }

  /// <summary>Whether there's a move to play after where automap is in the transcript.</summary>
  public bool HasNextMove
  {
    get
    {
      var (played, total) = MoveCount();
      return played < total;
    }
  }

  private string _movesFile;
  private long _movesFileLength = -1;
  private DateTime _movesFileWritten;
  private List<int> _moveLines = new();

  /// <summary>The line numbers of the transcript's moves (prompts with a command), kept until the file changes.</summary>
  private List<int> TranscriptMoveLines(string fileName)
  {
    try
    {
      var info = new FileInfo(fileName);
      if (!info.Exists) return _moveLines;
      if (fileName == _movesFile && info.Length == _movesFileLength && info.LastWriteTimeUtc == _movesFileWritten)
        return _moveLines;

      var lines = new List<int>();
      using (var stream = File.Open(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
      using (var reader = new StreamReader(stream))
      {
        var index = 0;
        while (reader.ReadLine() is { } line)
        {
          if (IsPrompt(line, out var command) && !string.IsNullOrWhiteSpace(command)) lines.Add(index);
          index++;
        }
      }

      _moveLines = lines;
      _movesFile = fileName;
      _movesFileLength = info.Length;
      _movesFileWritten = info.LastWriteTimeUtc;
    }
    catch (IOException)
    {
    }
    catch (UnauthorizedAccessException)
    {
    }

    return _moveLines;
  }

  /// <summary>Whether line <paramref name="index" /> of the transcript (from 0) is a prompt with a command on it.</summary>
  private bool PromptHoldsCommand(int index)
  {
    var fileName = _settings.FileName;
    return index >= 0 && !string.IsNullOrEmpty(fileName) && TranscriptMoveLines(fileName).BinarySearch(index) >= 0;
  }

  /// <summary>Pause before the next move.</summary>
  public void Pause()
  {
    Volatile.Write(ref _movesToPlay, 0);
    _moveByMove = true;
  }

  /// <summary>
  ///   The transcript lines automap has read in this run, from <paramref name="from" /> on: what the game window
  ///   showed up to this point.
  /// </summary>
  public IReadOnlyList<string> ScreenLines(int from = 0)
  {
    lock (_screen)
      return from >= _screen.Count ? Array.Empty<string>() : _screen.GetRange(Math.Max(0, from), _screen.Count - Math.Max(0, from));
  }

  /// <summary>Raised when automap reads another line of the transcript, or a run starts. May be raised off the UI thread.</summary>
  public event Action ScreenChanged;

  /// <summary>What automap is doing, for the status bar: the app words it.</summary>
  public UiText Status
  {
    get => _status;
    private set
    {
      _status = value;
      StatusChanged?.Invoke(value);
    }
  }

  private UiText _status;

  public event Action<UiText> StatusChanged;

  public event Action<Exception> AutomapFailed;

  public bool IsRunning => Running;

  public bool SingleStep => _settings.SingleStep;

  public bool Running => _tokenSource != null && !_tokenSource.IsCancellationRequested;

  public void Stop()
  {
    if (_tokenSource != null)
      try
      {
        _tokenSource.Cancel();
      }
      catch (ObjectDisposedException)
      {
        _tokenSource = null;
      }

    Status = new UiText("automap.status.notRunning");
  }


  private static readonly UiText _accessErrorMessage = new("automap.error.access");

  /// <summary>
  ///   Writes an error log (the error, the transcript, the settings and automap's reasoning for the last lines) and
  ///   returns a plain message for the player that says where the log is. No .NET wording: it means nothing to them.
  /// </summary>
  private UiText UnexpectedErrorMessage(Exception ex)
  {
    var details = new System.Text.StringBuilder();
    details.AppendLine("Automap error");
    details.AppendLine("Transcript: " + _settings.FileName);
    details.AppendLine(
      $"Settings: verbose transcript {_settings.VerboseTranscript}, " +
      $"two-way connections {_settings.AssumeTwoWayConnections}, guess exits {_settings.GuessExits}, " +
      $"continue transcript {_settings.ContinueTranscript}, single step {_settings.SingleStep}");
    details.AppendLine("Current room: " + (_lastKnownRoom?.Name ?? "(none)"));
    details.AppendLine();
    details.AppendLine($"Automap's reasoning for the last {RecentTraceLines} lines (most recent last):");
    details.AppendLine(RecentTrace());

    var logPath = Trizbort.Domain.Recovery.RecoveryStore.WriteCrashLog(ex, AppVersion(), details: details.ToString());
    return logPath == null
      ? new UiText("automap.error.unexpectedNoLog")
      : new UiText("automap.error.unexpected", logPath, IssuesUrl);
  }

  private const string IssuesUrl = "https://github.com/leeoades/trizbort/issues";

  private static string AppVersion()
  {
    var assembly = System.Reflection.Assembly.GetEntryAssembly() ?? typeof(Automap).Assembly;
    var version = System.Reflection.CustomAttributeExtensions
                    .GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(assembly)
                    ?.InformationalVersion
                  ?? assembly.GetName().Version?.ToString()
                  ?? "unknown";
    var plus = version.IndexOf('+');
    return (plus > 0 ? version[..plus] : version) + " (" + assembly.GetName().Name + ")";
  }

  /// <summary>
  ///   Stops the run after an error: marks it finished, sets the status, raises <see cref="AutomapFailed" /> and shows
  ///   one message. Never throws.
  /// </summary>
  private async Task FailAsync(CancellationTokenSource tokenSource, Exception exception, UiText title, UiText message)
  {
    if (ReferenceEquals(_tokenSource, tokenSource)) _tokenSource = null;
    Status = new UiText("automap.status.halted");
    try
    {
      AutomapFailed?.Invoke(exception);
    }
    catch (Exception)
    {
      // a faulty subscriber must not mask the original error
    }

    _reportError?.Invoke(message, title);
    try
    {
      await Prompts.ShowMessageAsync(title, message);
    }
    catch (Exception)
    {
      // reporting is best effort
    }
  }

  internal async Task StartCl(IAutomapCanvas canvas, AutomapSettings settings)
  {
    if (Running) Stop();
    InitializeRun(canvas, settings);
    using var tokenSource = new CancellationTokenSource();
    _tokenSource = tokenSource;
    Status = new UiText("automap.status.started");
    var ownsRun = false;
    try
    {
      List<string> lines;
      using (var stream = File.Open(_settings.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
      using (var reader = new StreamReader(stream))
      {
        lines = new List<string>();
        while (await reader.ReadLineAsync(tokenSource.Token) is { } line)
          lines.Add(line);
      }
      
      // keep track of lines we read between here and the next prompt
      var linesBetweenPrompts = new List<string>();
      Status = new UiText("automap.status.processing");

      foreach (var line in lines)
      {
        tokenSource.Token.ThrowIfCancellationRequested();
        string command;
        if (IsPrompt(line, out command))
        {
          // this is a prompt line

          // let's process everything leading up to it since the last prompt, but not necessarily this new prompt itself
          await ProcessTranscriptText(linesBetweenPrompts, tokenSource.Token);
          tokenSource.Token.ThrowIfCancellationRequested();

          // we've now dealt with all lines to this point
          linesBetweenPrompts.Clear();

          // the reply is all in: a direction tried that led nowhere loses its stub now, not when the player types
          // the next command (playing live, or move by move, the map would show the stub until then)
          await FlushPendingStubRemoval(tokenSource.Token);

          // process the next command
          await ProcessPromptCommand(command, tokenSource.Token);

          Trace(
            "{0}: {1}{2}",
            FormatTranscriptLineForDisplay(line),
            _lastMoveDirection != null ? "GO " : string.Empty,
            _lastMoveDirection != null ? _lastMoveDirection.Value.ToString().ToUpperInvariant() : string.Empty);
        }
        else
        {
          // this line isn't a prompt;
          // hang onto it for now in case we meet a prompt shortly.
          linesBetweenPrompts.Add(line);
        }
      }

      await ProcessTranscriptText(linesBetweenPrompts, tokenSource.Token);
    }
    catch (OperationCanceledException) when (tokenSource.IsCancellationRequested)
    {
      if (ReferenceEquals(_tokenSource, tokenSource)) Status = new UiText("automap.status.notRunning");
      return;
    }
    catch (IOException ex)
    {
      // couldn't read from the file
      Trace("Automap: Error reading line in file.\nError message: " + ex.Message);
      await FailAsync(tokenSource, ex, new UiText("automap.error.fileTitle"), new UiText("automap.error.file", ex.Message));
      return;
    }
    catch (UnauthorizedAccessException ex)
    {
      await FailAsync(tokenSource, ex, new UiText("automap.error.accessTitle"), _accessErrorMessage);
      return;
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      await FailAsync(tokenSource, ex, new UiText("automap.error.title"), UnexpectedErrorMessage(ex));
      return;
    }
    finally
    {
      ownsRun = ReferenceEquals(_tokenSource, tokenSource);
      if (ownsRun) _tokenSource = null;
    }

    Trace("Automap: Gentle thread exit.");
    if (ownsRun) Status = new UiText("automap.status.completed");
  }

  private List<string> GetTextToNextPrompt(PeekingStreamReader reader)
  {
    var line = reader.PeekReadLine();
    string command;
    var list = new List<string>();
    while (!IsPrompt(line, out command))
    {
      list.Add(line);
      line = reader.PeekReadLine();
    }

    return list;
  }


  public async Task Start(IAutomapCanvas canvas, AutomapSettings settings)
  {
    if (Running) Stop();

    InitializeRun(canvas, settings);
    using var tokenSource = new CancellationTokenSource();
    _tokenSource = tokenSource;
    Status = new UiText("automap.status.started");

    // the transcript, reopened when automap goes back a move
    Stream stream = null;
    PeekingStreamReader reader = null;
    try
    {
      stream = File.Open(_settings.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
      reader = new PeekingStreamReader(stream);
      var lastline = "";

      if (_settings.ContinueTranscript)
      {
        // carrying on from the end: the moves before it are noted on the way, so Previous Move (F9) can go back into
        // them, and shown on the transcript monitor (all but the last line, which is read below)
        string next;
        var skipped = new List<string>();
        while ((next = await reader.ReadLineAsync(tokenSource.Token)) != null)
        {
          if (_linesRead > 0) skipped.Add(lastline);
          lastline = next;
          _linesRead++;
          if (IsPrompt(next, out var typed) && !string.IsNullOrWhiteSpace(typed))
            // the room isn't known yet: found from the transcript if automap goes back here
            _movePoints.Add(new MovePoint(_linesRead, _linesRead, null, typed, true, Array.Empty<DoneInRoom>(), null));
        }

        lock (_screen) _screen.AddRange(skipped);
        ScreenChanged?.Invoke();

        // the player is where the transcript last named a room, when only one room on the map has that name
        if (_lastKnownRoom == null)
        {
          _lastKnownRoom = RoomOnScreenBefore(int.MaxValue);
          if (_lastKnownRoom != null) _canvas.FollowRoom(_lastKnownRoom);
        }
      }

      // keep track of lines we read between here and the next prompt
      var linesBetweenPrompts = new List<string>();
      Status = new UiText("automap.status.processing");

      var promptLine = string.Empty;
      var line = string.Empty;
      var atFileEnd = false;
      // loop until cancelled
      while (true)
      {
        tokenSource.Token.ThrowIfCancellationRequested();
        string command = null;
        var wentBack = false;
        if (_settings.ContinueTranscript)
        {
          // carrying on from the end of a game still running: the last line is usually its prompt, waiting for the
          // player's next command, which is read as the command when it's typed
          line = lastline;
          _settings.ContinueTranscript = false;
          atFileEnd = await reader.IsAtEndAsync(tokenSource.Token);
        }
        else
        {
          // ...read a line of text
          line = await WaitForNewLine(reader, tokenSource.Token);
          if (line == null)
          {
            // went back a move while waiting at the end of the transcript (after playing to the end)
            (command, reader, stream) = await GoBackAsync(reader, stream, tokenSource.Token, true);
            linesBetweenPrompts.Clear();
            wentBack = true;
          }
          else
          {
            atFileEnd = await reader.IsAtEndAsync(tokenSource.Token); // store this now so that it's still valid when we use it below
          }
        }

        if (!wentBack) AddScreenLine(line);

        //Trace("[" + line + "]");
        if (wentBack || IsPrompt(line, out command))
        {
          // this is a prompt line

          if (!wentBack)
          {
            // let's process everything leading up to it since the last prompt, but not necessarily this new prompt itself
            await ProcessTranscriptText(linesBetweenPrompts, tokenSource.Token);
            tokenSource.Token.ThrowIfCancellationRequested();

            // we've now dealt with all lines to this point
            linesBetweenPrompts.Clear();

            // the reply is all in: a direction tried that led nowhere loses its stub now, not when the player types
            // the next command (playing live, or move by move, the map would show the stub until then)
            await FlushPendingStubRemoval(tokenSource.Token);
          }

          // handle the case where we're at the end of the file, waiting for user input: the prompt has been
          // written but the command hasn't. When the prompt line already holds the command (">north"), keep it: an
          // interpreter writes that before the game's reply, so the next line is the reply, not the command.
          if (!wentBack && atFileEnd && string.IsNullOrWhiteSpace(command))
            // we've already read the prompt, now just read the command when the player enters it
          {
            var typed = await WaitForNewLine(reader, tokenSource.Token);
            if (typed == null)
            {
              // went back a move while waiting for the player's next command
              (command, reader, stream) = await GoBackAsync(reader, stream, tokenSource.Token, true);
              linesBetweenPrompts.Clear();
              atFileEnd = false;
            }
            else
            {
              AddScreenLine(typed);
              command = typed.Trim();
              // the game wrote the prompt and, when the player typed it, the command: one line of the transcript
              // (">north"), read in two halves. Count it once, so going back a move finds the right place in the
              // transcript and the move count matches it.
              if (PromptHoldsCommand(_linesRead - 2)) _linesRead--;
            }
          }

          //                  var nextParagraph = getTextToNextPrompt(reader);

          // playing move by move: wait here, with the game's reply to the last move mapped; going back reads the
          // transcript again from an earlier move and waits there
          NoteMovePoint(command);
          while (await WaitForNextMove(command, tokenSource.Token))
          {
            (command, reader, stream) = await GoBackAsync(reader, stream, tokenSource.Token);
            linesBetweenPrompts.Clear();
            atFileEnd = false;
          }

          // process the next command
          tokenSource.Token.ThrowIfCancellationRequested();
          await ProcessPromptCommand(command, tokenSource.Token);

          //                  if (command.ToUpper().Equals("EXITS"))
          //                  {
          //                    // parse the exits command.
          //                    DeduceExitsFromDescription(m_lastKnownRoom, String.Join(" ", nextParagraph));
          //                  }

          // (going back a move while waiting for the game's next line leaves no line read: show the command)
          Trace(
            "{0}: {1}{2}",
            FormatTranscriptLineForDisplay(line ?? ">" + command),
            _lastMoveDirection != null ? "GO " : string.Empty,
            _lastMoveDirection != null ? _lastMoveDirection.Value.ToString().ToUpperInvariant() : string.Empty);
        }
        else
        {
          // this line isn't a prompt;
          // hang onto it for now in case we meet a prompt shortly.
          linesBetweenPrompts.Add(line);
        }
      }
    }
    catch (OperationCanceledException) when (tokenSource.IsCancellationRequested)
    {
      if (ReferenceEquals(_tokenSource, tokenSource)) Status = new UiText("automap.status.notRunning");
    }
    catch (IOException ex)
    {
      // couldn't read from the file
      Trace("Automap: Error reading line in file.\nError message: " + ex.Message);
      await FailAsync(tokenSource, ex, new UiText("automap.error.fileTitle"), new UiText("automap.error.file", ex.Message));
    }
    catch (UnauthorizedAccessException ex)
    {
      await FailAsync(tokenSource, ex, new UiText("automap.error.accessTitle"), _accessErrorMessage);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
      await FailAsync(tokenSource, ex, new UiText("automap.error.title"), UnexpectedErrorMessage(ex));
    }
    finally
    {
      reader?.Dispose();
      stream?.Dispose();
      if (ReferenceEquals(_tokenSource, tokenSource)) _tokenSource = null;
    }
  }

  #endregion

  #region Debugging

  [Conditional("DEBUG")]
  private void SetFailureReason(string format, params object[] args)
  {
    _failureReason = string.Format(format, args);
  }

  [Conditional("DEBUG")]
  private void ClearFailureReason()
  {
    _failureReason = string.Empty;
  }

  private string GetFailureReason()
  {
    return _failureReason;
  }

  private bool HaveFailureReason()
  {
    return !string.IsNullOrEmpty(_failureReason);
  }

  private const int RecentTraceLines = 200;
  private static readonly Queue<string> _recentTrace = new();

  /// <summary>
  ///   Explains what automap made of each transcript line. Written to debug output in Debug builds, and the last
  ///   <see cref="RecentTraceLines" /> lines are always kept for the error log, in every build.
  /// </summary>
  private static void Trace(string format, params object[] args)
  {
    string text;
    try
    {
      text = args == null || args.Length == 0 ? format : string.Format(format, args);
    }
    catch (FormatException)
    {
      text = format;
    }

    lock (_recentTrace)
    {
      _recentTrace.Enqueue(text);
      while (_recentTrace.Count > RecentTraceLines) _recentTrace.Dequeue();
    }

    Debug.WriteLine(text);
  }

  private static string RecentTrace()
  {
    lock (_recentTrace)
    {
      return string.Join(Environment.NewLine, _recentTrace);
    }
  }

  #endregion
}

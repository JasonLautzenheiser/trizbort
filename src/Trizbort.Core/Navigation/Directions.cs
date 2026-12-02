using System;
using System.Collections.Generic;
using System.Linq;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;

namespace Trizbort.Navigation;

/// <summary>
///   The directions panel: a route from one room to another (<see cref="RouteFinder" />). Navigate to Here from where
///   automap has the player follows them as they play: the steps taken drop off the top, and going another way
///   reroutes from wherever they are.
/// </summary>
public sealed class Directions
{
  private Room _followed;

  /// <summary>Where the directions start.</summary>
  public Room From { get; private set; }

  /// <summary>Where they lead.</summary>
  public Room To { get; private set; }

  /// <summary>The directions start where automap has the player, and follow them as they play.</summary>
  public bool FromWhereYouAre { get; private set; }

  /// <summary>The directions panel is showing.</summary>
  public bool IsOpen { get; private set; }

  /// <summary>The commands to type, in order.</summary>
  public IReadOnlyList<RouteStep> Steps { get; private set; } = Array.Empty<RouteStep>();

  /// <summary>Directions have been worked out (or found to be impossible) for the rooms chosen.</summary>
  public bool HasRoute { get; private set; }

  /// <summary>What the panel says: how many moves, arrived, rerouted, or that no way is known.</summary>
  public UiText Status
  {
    get => _status;
    private set
    {
      _status = value;
      _noWay = false;
    }
  }

  private UiText _status = UiText.Plain(string.Empty);

  /// <summary>
  ///   Ways the user has said to avoid ("plover" from the Plover Room, to get back without the spell): routes go round
  ///   them, until they're allowed again. They stay when the rooms change, until allowed.
  /// </summary>
  public IReadOnlyList<RouteStep> Avoiding => _avoiding;

  private readonly List<RouteStep> _avoiding = new();

  /// <summary>Avoid this route: the directions go round <paramref name="step" />, worked out again from where they start.</summary>
  public void Avoid(RouteStep step)
  {
    if (step == null || _avoiding.Any(avoided => RouteFinder.SameWay(step, avoided))) return;
    _avoiding.Add(step);
    if (HasRoute) Route(new UiText("directions.avoiding", step.Command, step.From.Name));
    else Raise();
  }

  /// <summary>Allow a way avoided again; the directions are worked out again if they're showing.</summary>
  public void Allow(RouteStep step)
  {
    if (_avoiding.RemoveAll(avoided => RouteFinder.SameWay(step, avoided)) == 0) return;
    // showing directions, or that there's no way without it: worked out again
    var noWay = _noWay;
    if (HasRoute || noWay) Route(null);
    else Raise();
  }

  /// <summary>The map shows no way (without the ways avoided).</summary>
  private bool _noWay;

  /// <summary>Anything above changed.</summary>
  public event Action Changed;

  private static IEnumerable<Element> Elements => Project.Current?.Elements ?? Enumerable.Empty<Element>();

  private static bool OnTheMap(Room room) => room != null && Elements.Contains(room);

  public void Open()
  {
    IsOpen = true;
    if (!HasRoute) Status = Prompt();
    Raise();
  }

  public void Close()
  {
    IsOpen = false;
    FromWhereYouAre = false;
    Raise();
  }

  /// <summary>Clear every route and choice when the current map is replaced or closed.</summary>
  public void Reset()
  {
    From = null;
    To = null;
    FromWhereYouAre = false;
    IsOpen = false;
    HasRoute = false;
    Steps = Array.Empty<RouteStep>();
    _avoiding.Clear();
    _noWay = false;
    Status = UiText.Plain(string.Empty);
    Raise();
  }

  /// <summary>
  ///   Navigate to Here: directions to <paramref name="room" />, from where automap has the player
  ///   (<paramref name="whereYouAre" />, followed as they play) or, without automap, from the room chosen with Navigate
  ///   from Here.
  /// </summary>
  public void NavigateTo(Room room, Room whereYouAre)
  {
    To = room;
    IsOpen = true;
    if (whereYouAre != null)
    {
      From = whereYouAre;
      FromWhereYouAre = true;
      _followed = whereYouAre;
    }

    if (From != null) Go();
    else
    {
      HasRoute = false;
      Steps = Array.Empty<RouteStep>();
      Status = Prompt();
      Raise();
    }
  }

  /// <summary>Navigate from Here: the directions start at <paramref name="room" />.</summary>
  public void NavigateFrom(Room room)
  {
    From = room;
    FromWhereYouAre = false;
    IsOpen = true;
    HasRoute = false;
    Steps = Array.Empty<RouteStep>();
    Status = Prompt();
    Raise();
  }

  /// <summary>Start from where automap has the player, and follow them.</summary>
  public void FromHere(Room whereYouAre)
  {
    if (whereYouAre == null) return;
    From = whereYouAre;
    FromWhereYouAre = true;
    _followed = whereYouAre;
    if (To != null) Go();
    else
    {
      Status = Prompt();
      Raise();
    }
  }

  /// <summary>Directions back the other way.</summary>
  public void Swap()
  {
    (From, To) = (To, From);
    FromWhereYouAre = false;
    if (From != null && To != null) Go();
    else
    {
      HasRoute = false;
      Steps = Array.Empty<RouteStep>();
      Status = Prompt();
      Raise();
    }
  }

  /// <summary>Works the directions out.</summary>
  public void Go() => Route(null);

  /// <summary>
  ///   Stop: the directions go (and the route stops glowing), but From and To stay, so Go works them out again.
  ///   Following where automap has the player carries on, so From is still where they are.
  /// </summary>
  public void Stop()
  {
    HasRoute = false;
    Steps = Array.Empty<RouteStep>();
    Status = Prompt();
    Raise();
  }

  /// <summary>Whether there's what's needed to work out directions.</summary>
  public bool CanGo => OnTheMap(From) && OnTheMap(To);

  /// <summary>
  ///   Automap has the player in <paramref name="whereYouAre" /> now: steps taken drop off the top; somewhere off the
  ///   route, the directions start again from there ("rerouting"); at the end, they've arrived, and the directions
  ///   stop.
  /// </summary>
  public void Follow(Room whereYouAre)
  {
    if (!IsOpen || !FromWhereYouAre || To == null || whereYouAre == _followed) return;
    _followed = whereYouAre;
    if (whereYouAre == null)
    {
      Status = new UiText("directions.lost");
      Raise();
      return;
    }

    var here = RouteFinder.Place(whereYouAre);
    From = whereYouAre;
    // stopped: no directions to follow, but From keeps up with where they are, ready for Go
    if (!HasRoute)
    {
      Status = Prompt();
      Raise();
      return;
    }

    if (here == RouteFinder.Place(To))
    {
      // arrived: the directions stop (the route stops glowing, Stop goes back to Go), as they would at Stop
      Steps = Array.Empty<RouteStep>();
      HasRoute = false;
      Status = new UiText("directions.arrived", To.Name);
      Raise();
      return;
    }

    var reached = Steps.ToList().FindIndex(step => step.To == here);
    if (reached >= 0)
    {
      Steps = Steps.Skip(reached + 1).ToList();
      Status = Summary();
      Raise();
      return;
    }

    if (Steps.Count > 0 && Steps[0].From == here) return;
    Route(new UiText("directions.rerouting", whereYouAre.Name));
  }

  private void Route(UiText reason)
  {
    if (!CanGo)
    {
      HasRoute = false;
      Steps = Array.Empty<RouteStep>();
      Status = Prompt();
      Raise();
      return;
    }

    var route = RouteFinder.Find(Elements, From, To,
      _avoiding.Count == 0 ? null : step => _avoiding.Any(avoided => RouteFinder.SameWay(step, avoided)));
    // already there: nothing to follow, so nothing to stop
    HasRoute = route is not { Count: 0 };
    Steps = route ?? Array.Empty<RouteStep>();
    var said = route == null
      ? new UiText(_avoiding.Count == 0 ? "directions.noWay" : "directions.noWayAvoiding", From.Name, To.Name)
      : route.Count == 0
        ? new UiText("directions.youreAt", To.Name)
        : Summary();
    Status = reason == null ? said : new UiText("common.sentences", reason, said);
    _noWay = route == null;
    Raise();
  }

  private UiText Summary()
  {
    var moves = Steps.Count == 1 ? new UiText("directions.oneMove") : new UiText("directions.moves", Steps.Count);
    var assumed = Steps.Count(step => step.Assumed);
    var note = assumed == 0 ? UiText.Plain(string.Empty)
      : assumed == 1 ? new UiText("directions.oneAssumed")
      : new UiText("directions.assumed", assumed);
    var avoiding = _avoiding.Count == 0 ? UiText.Plain(string.Empty)
      : _avoiding.Count == 1 ? new UiText("directions.avoidingOne")
      : new UiText("directions.avoidingMany", _avoiding.Count);
    return new UiText("directions.summary", moves, To.Name, note, avoiding);
  }

  private UiText Prompt()
  {
    if (From != null && !OnTheMap(From)) return new UiText("directions.fromGone", From.Name);
    if (To != null && !OnTheMap(To)) return new UiText("directions.fromGone", To.Name);
    if (From == null && To == null)
      return new UiText("directions.howTo");
    if (From == null) return new UiText("directions.whereFrom");
    if (To == null) return new UiText("directions.whereTo");
    return new UiText("directions.pressGo");
  }

  private void Raise() => Changed?.Invoke();
}

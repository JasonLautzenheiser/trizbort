# Automap layout: what the research says (7 Nov 2026)

> Background research for [`automap-layout.md`](automap-layout.md) and [`tidy-neatness-rules.md`](tidy-neatness-rules.md).

## What kind of problem this is
Trizbort's auto-tidy is a known problem with a name: **octilinear (metro-map) layout**. Rooms sit on a grid; joins should run horizontally, vertically or at 45°; and a join's direction (n, ne...) says which of those it should be. Ours has two extra twists:
- **Incremental ("online"):** rooms arrive one move at a time.
- **Keep the user's picture of the map ("mental map preservation"):** the existing layout should stay recognisable as rooms are added.

## Main approaches
- **Multicriteria hill climbing (Stott & Rodgers 2004; Stott et al. 2011).**
  - A weighted sum of layout metrics gives a score; a hill climber moves stations on a grid to lower it.
  - Metrics include 45°-angle lines, edge length, crossings, and lines running through stations.
  - To avoid getting stuck in a local minimum, it also moves *clusters* of stations, not just single ones.
  - This is essentially what LayoutTidy already does, groups included.
  - Chivers' thesis (Kent) extends it. It also preserves the mental map by keeping *proximity relations* rather than absolute positions.
- **Mixed-integer programming (Nöllenburg & Wolff 2006, 2011).**
  - Exact and optimal: hard constraints (direction sector per edge, no overlaps) plus a weighted sum of soft costs (bends, length...).
  - Much slower; meant for whole-map drawing. Needs a solver (e.g. OR-Tools CP-SAT in .NET).
  - Crossing-free embedding is the hard part. Their input graph is planar, and crossings are kept as dummy vertices.
- **Constrained stress majorization.** IPSep-CoLa (Dwyer, Koren & Marriott 2006); Wang et al. 2018, which adds *directional* constraints on edge vectors.
  - Continuous, force-like layout with separation and direction constraints, then snapped to the grid.
  - Fast and smooth. Less natural for a strict grid.
- **Incremental / dynamic graph drawing.**
  - Survey area: Frishman & Tal; Crnovrsanin et al.; Purchase et al. on whether the mental map matters.
  - Main lesson: keep relative positions stable and only refine the neighbourhood of a change. That's what TidyAround does.
- **IF mappers.**
  - IFM: square grid, eight directions; the author places rooms.
  - zmap: a spring layout that follows link directions with some "give".
  - Nothing found that does better than a local optimiser.

## Recommendation
1. Keep the hill climber. It is the established heuristic for this exact problem. Restructure it explicitly after Stott et al.: a clear list of weighted criteria, single-room and cluster moves, and a time budget.
2. Add an occasional *global* pass ("Tidy Map", or after N moves). Use simulated annealing, or a CP-SAT model of the Nöllenburg & Wolff kind, to escape local minima that move-by-move tidying can't.
3. Spike first: a CP-SAT "Tidy whole map" run on the Colossal Cave maps. It shows whether an exact solver gives clearly better maps at acceptable speed.

## Sources
- [Stott & Rodgers 2004](https://www.cs.kent.ac.uk/pubs/2004/1925/index.html)
- [Stott et al. 2011 (TVCG)](https://www.cs.kent.ac.uk/pubs/2011/2963)
- [Chivers thesis](https://kar.kent.ac.uk/50750/)
- [Nöllenburg & Wolff 2006](https://i11www.iti.kit.edu/extra/publications/nw-amipd-06.pdf)
- [Nöllenburg & Wolff 2011](https://i11www.iti.kit.edu/extra/publications/nw-dlhqm-10.pdf)
- [IPSep-CoLa](https://manuscript.isc.ac/Inventory/49/831754.htm)
- [Wang et al. 2018](https://cfcs.pku.edu.cn/baoquan/docs/20180622095316192650.pdf)
- [Frishman & Tal](https://typeset.io/pdf/online-dynamic-graph-drawing-3pwulxc1iz.pdf)
- [Crnovrsanin et al.](https://jgaa.info/index.php/jgaa/article/download/paper406/2552)
- [IFM maps](https://ifm.readthedocs.io/en/latest/_sources/maps.txt)
- [zmap thread](https://intfiction.org/t/parser-map-sanity-checker/74267)

# Agent instructions for this repository

**Start with [`agent-docs/working-setup.md`](agent-docs/working-setup.md)**: Lee's standing instructions and where
everything is (his PC, worktrees, CI). Ideas he has parked are in [`agent-docs/ideas.md`](agent-docs/ideas.md), and
design notes in [`agent-docs/plans/`](agent-docs/plans/). These are for every agent (Claude, Copilot, others).

Before working on a non-trivial change, read [`agent-docs/README.md`](agent-docs/README.md) —
it's a layered technical reference (architecture, domain model, persistence, UI/Canvas,
Automap, Export, CLI, build/test/.NET-8-port notes) written specifically so an agent doesn't
have to re-derive the codebase from scratch each session. Open only the sub-document(s)
relevant to your task; don't load the whole set into context unless you're doing a broad
architectural change.
For repository layout, build/test commands and release basics, see
[`notes-for-developers.md`](notes-for-developers.md).

If your change invalidates something documented there (new file format, new exporter, changed
settings system, restructured controllers, etc.), update the relevant sub-document as part of
the same change.

## Keep the changelog up to date

Every change a user would notice (a feature, a behaviour change, a fix) gets a line in the root
[`changelog.md`](changelog.md) **in the same commit**, under `## [Unreleased]` in the right
`### Added` / `### Changed` / `### Fixed` section (add the section if it's missing). Write for
people using the app: what they'll see and how to use it, not class names. Internal refactors,
tests and docs-only changes don't need an entry. When a change is about how to use the app, also
update the user guide: the short pages in [`Docs/`](Docs/index.md), one per topic (map, labels, automap,
settings, exporting, keyboard), with pictures from `Docs/images`. Keep the text short. The pictures are drawn by
the app in a test run: `scripts/update-docs-images.ps1` (or `.sh`) runs `DocsCaptureTests` and the dialog captures
and copies the ones listed in `scripts/docs-images.txt`; add a scene there for a new picture rather than a hand-made
screenshot. Notable features also go in [`Docs/whats-new.md`](Docs/whats-new.md) under "Coming next", which
becomes the version at release (re-run the pictures script then too). Give each item in What's new and the
changelog a picture where there's something to see (Lee, 1 Dec 2026): pictures are quick to look at. Put it under the
item, indented (4 spaces in What's new, 2 in the changelog). In the changelog use the full
`https://raw.githubusercontent.com/leeoades/trizbort/master/Docs/images/...` address, as the release notes are built
from it and a relative path doesn't show there. The guide is also a website, https://leeoades.github.io/trizbort/ (Help > Online Help opens it), built from the user
guide source in `Docs/`: `zensical.yml` and
`scripts/build-docs-site.py` build it, and `.github/workflows/docs-site.yml` publishes it at each release (or by hand).
A new page goes in `nav` in `zensical.yml` too. The old guide in `legacy/Docs/` is for the
legacy app: leave it alone. At release time `[Unreleased]` becomes
the version heading (e.g. `## [0.12.0-beta] - 2026-11-20`); the release workflow uses that section
as the release notes. Legacy (WinForms) changes go in [`legacy/changelog.md`](legacy/changelog.md).

## How Lee works (pull requests, merging, releases)

- **One branch and pull request per piece of work**, from `master`, squash-merged. Commit and push as you go: don't
  sit on unpushed work. The changelog, the user guide (with its pictures), What's new and `agent-docs` change in the
  **same** PR as the code: no separate docs PRs. Updating the docs needs no extra approval.
- **Merge only when Lee says so** (a "merge it", "release it", "yes please" to an offer to merge). Wait for the tests
  to pass on all three platforms first. Delete merged branches and worktrees afterwards.
- **Never force-push or rewrite pushed commits.**
- **Changelog and guide** describe what a user of a release sees. A change made and then reverted before a release
  isn't mentioned, and a fix to a feature that hasn't been released yet is part of that feature, not a "Fixed" line.
- **Releases** (when Lee asks): a `release/X.Y.Z-beta` PR that sets `<Version>` in `Trizbort.Avalonia.csproj`, turns
  `## [Unreleased]` into `## [X.Y.Z-beta] - <date>`, moves What's new's "Coming next" under the version, updates the
  tag in `README.md` and redraws the pictures (commit only the ones that really changed: `backgrounds`, `directions`
  and `guessed-exits` change by noise every run). Merge it, then tag `recast-vX.Y.Z-beta` on that commit and push the
  tag: the workflow does the rest (see `agent-docs/09-build-test-and-dotnet8-port.md`, Release process). A version
  whose release never published isn't reused: bump the patch number and say so in the changelog.
- **Pictures in What's new and the changelog**: see above.
- Leave `legacy/Docs` alone.

## Quick facts
- The Avalonia app is **Trizbort: Recast** ("Recast" for short; and file names keep `TrizbortRecast` / `trizbort-recast` / `Trizbort Recast.app` as colons aren't allowed in file names); the WinForms app in `legacy/` is "Trizbort" / the reference. See decision D5 in `agent-docs/plans/avalonia-parity/decisions.md`.
- Projects:
  - `src/Trizbort.Core/` (`net10.0`): Portable domain logic, automap, geometry, exporters, settings, and persistence without WinForms or GDI+ dependencies. Cross-platform.
  - `src/Trizbort.Core.Tests/` (`net10.0`): Headless cross-platform unit tests. Run with `./scripts/run-core-tests.sh` or `dotnet test src/Trizbort.Core.Tests/Trizbort.Core.Tests.csproj`.
  - `legacy/` — the **original WinForms app** (tag `v2.3.1-beta.2`) with its own `legacy/Trizbort.Legacy.sln`
    (`net8.0-windows`, Windows-only). Used for hotfixes and as the reference for the Avalonia port. Independent of
    everything under `src/`. Read `legacy/README.md` before changing anything there.
  - `src/Trizbort.Avalonia/` (`net10.0`): Cross-platform Avalonia UI client (Linux/macOS/Windows).
  - `src/Trizbort.Avalonia.Tests/` (`net10.0`): Headless Avalonia unit tests. Run with `dotnet test src/Trizbort.Avalonia.Tests/Trizbort.Avalonia.Tests.csproj`.
- Build:
  - Core only (cross-platform): `dotnet build src/Trizbort.Core/Trizbort.Core.csproj`
  - New app (cross-platform): `dotnet build Trizbort.sln -c Debug`
  - Legacy app (Windows): `dotnet build legacy/Trizbort.Legacy.sln -c Debug`
- Test:
  - Core tests (cross-platform): `dotnet test src/Trizbort.Core.Tests/Trizbort.Core.Tests.csproj`
  - Avalonia tests (cross-platform): `dotnet test src/Trizbort.Avalonia.Tests/Trizbort.Avalonia.Tests.csproj`
  - New app, all tests (any OS): `dotnet test Trizbort.sln -c Debug`
  - Legacy app tests (Windows): `dotnet test legacy/Trizbort.Legacy.sln -c Debug`
- Immediate Commit Rule:
  - When making a change, once it is fixed up, building, and tests pass, **commit those changes immediately**.
  - **Do NOT** accumulate a working directory of unrelated changes across different components or domains.
  - Exclude `.junie/` and user-specific files (`*.DotSettings.user`) from git commits.
- Layout: new-app projects under `src/` (`Trizbort.Core`, `Trizbort.Core.Tests`, `Trizbort.Avalonia`, `Trizbort.Avalonia.Tests`), legacy app under `legacy/`, manual map fixtures and runners in `tests/manual/` (shared).
- Avalonia parity work: follow `agent-docs/plans/avalonia-parity-review.md` (one task card per session).
- Text the user sees goes through the language packs (`lang/`): `{l:T key}` in XAML, `Strings.Get("key", "English")`
  in the app's code. **Core has no displayable text**: it gives keys (a command's `TitleKey`, menu ids, `UiText`) and
  the app words them, so add the English for a new key to `lang/en-GB.json`; then run the tests with `TRIZBORT_WRITE_LANG=1` to update `lang/en-GB.json`, `lang/en-US.json` and
  `lang/context.csv`. See `lang/README.md`.
- Undo/redo: `UndoStack` (Core, `EditorSession.Undo`). All map edits must go through `EditorSession.Execute`/`BeginTransaction` so each is one undo step; keep to the undo performance gate in `UndoPerformanceTests`.

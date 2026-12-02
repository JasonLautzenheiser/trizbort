# Notes for developers

This file is the starting point for people working on Trizbort: Recast. The user guide is published at
[leeoades.github.io/trizbort](https://leeoades.github.io/trizbort/) and its source pages are in [`Docs/`](Docs/index.md).
The [`agent-docs/`](agent-docs/README.md) folder is the detailed technical reference for contributors and coding agents.

## Repository layout

- `Trizbort.sln`: Trizbort: Recast (Core, Avalonia and tests), **.NET 10 LTS**.
- `src/Trizbort.Core/`: the map model, editing, Automap, exporters, geometry and file handling, with no UI (`net10.0`).
- `src/Trizbort.Core.Tests/`: headless unit tests (`net10.0`).
- `src/Trizbort.Avalonia/`: the Avalonia app (`net10.0`).
- `src/Trizbort.Avalonia.Tests/`: headless Avalonia tests (`net10.0`).
- `legacy/`: the Windows Forms Trizbort 2.x (`v2.3.1-beta.2`) with its own `Trizbort.Legacy.sln`, kept for hotfixes
  and as the reference for Recast's behaviour; see [legacy/README.md](legacy/README.md).
- `packaging/`: app icon, macOS app bundle, and file association for Linux and Windows.
- `scripts/`: developer scripts, including the export comparison between the two apps.
- `tests/manual/`: manual map fixtures and test scripts (not run by `dotnet test`).
- `samples/`: sample maps and transcripts.
- `Docs/`: the Recast user guide and its pictures in `Docs/images` (drawn by `scripts/update-docs-images`).
- `agent-docs/`: layered technical reference for contributors and coding agents.

## Building and testing

Prerequisites: **.NET 10 SDK** (10.0.x or later).

### Trizbort: Recast (Windows, Linux, macOS)

```bash
dotnet build Trizbort.sln -c Debug
dotnet test Trizbort.sln -c Debug
dotnet run --project src/Trizbort.Avalonia
```

### Trizbort 2.x, the Windows Forms app (Windows only, .NET 8)

```bash
dotnet test legacy/Trizbort.Legacy.sln -c Debug
dotnet run --project legacy/src/Trizbort
```

## Releasing

Pushing a tag starts a release build on GitHub Actions. Every Recast release, beta or full, needs a changelog entry
under a heading without the prefix, such as `## [0.15.0-beta]` or `## [1.0.0]`: it becomes the release notes. Recast
betas are `-beta` or `-beta.N`. The legacy app needs one for a beta tag, and accepts `-beta.N`.

Before tagging a Recast release, redraw the guide's pictures with `scripts/update-docs-images.ps1` (Windows) or
`scripts/update-docs-images.sh`, and add the release's highlights to [Docs/whats-new.md](Docs/whats-new.md).
For the full release process, see [agent-docs/09-build-test-and-dotnet8-port.md](agent-docs/09-build-test-and-dotnet8-port.md).

| Tag | Builds | Changelog |
|---|---|---|
| `recast-v0.17.2-beta` | Trizbort: Recast for Windows x64, Linux x64 and macOS (Apple Silicon and Intel) | [changelog.md](changelog.md) |
| `legacy-v2.3.2` | Trizbort 2.x for Windows x64 | [legacy/changelog.md](legacy/changelog.md) |

# Working setup: read this first

For any agent (Claude, Copilot, others) working on Trizbort with Lee. The rules for pull requests, merging, the
changelog and releases are in [`AGENTS.md`](../AGENTS.md), "How Lee works"; the technical reference is the rest of
`agent-docs/` (start at [`README.md`](README.md)). This page is the rest: Lee's standing instructions and where things
are.

## Lee's standing instructions

- Always push. Merge only when Lee says so. Never force-push or rewrite pushed commits.
- Update the docs (changelog, guide, pictures, What's new, `agent-docs`) in the same PR, without asking first.
- Ask Lee before changing anything public (releases, repository settings) beyond what he asked for, and before
  taking over his screen.
- Ideas Lee parks go in [`ideas.md`](ideas.md) ("To fix next" at the top). Design notes go in [`plans/`](plans/).
- Say who wrote a commit or PR in the way your tool does (Claude: the attribution lines its session gives).

## The repository

- GitHub: `leeoades/trizbort`, default branch `master`, squash merges. GitHub deletes merged branches itself.
- Pushing a `recast-v…` tag starts a release (see `AGENTS.md` and `09-build-test-and-dotnet8-port.md`).

## Lee's PC (Windows)

- Repo: `D:\develop\trizbort` (on `master`, remote `leeoades`). Worktrees: `D:\develop\trizbort.worktrees\<name>`.
  Make one per branch you need to build on the PC and remove it (and its local branch) when the PR merges.
- Build and test: `dotnet test src/Trizbort.Core.Tests` and `dotnet test src/Trizbort.Avalonia.Tests`.
  **Check the totals** (about 1856 Core and 590 app tests at 0.17): a crash can stop a run early and still print
  "Passed!" for the part that ran.
- Pictures: `scripts/update-docs-images.ps1`. Commit only the pictures that really changed: `backgrounds`,
  `directions` and `guessed-exits` change by noise every run.
- Language packs: run the app tests with `TRIZBORT_WRITE_LANG=1` to write `lang/en-GB.json`, `en-US.json` and
  `context.csv` (LF line endings), then fill in `where`/`notes` for new rows. See `lang/README.md`.
- PowerShell prints a posh-git "CheckVersion.ps1 is not recognized" error at the start of each command: harmless.
- Don't discard or delete work on the PC without saying so (stash rather than `git checkout -- .`).

## CI

- Tests: `.github/workflows/tests.yml` on Linux, Windows and `macos-15-intel`. Release: `release.yml`, started by
  pushing a `recast-v…` tag; its Mac job is on `macos-15-intel` too. Apple Silicon (`macos-latest`) runners kept
  getting stuck in GitHub's queue (cancelled after 15 minutes) in Nov–Dec 2026; GitHub keeps Intel Macs until about
  August 2027.
- Waiting for a build costs a step per check, not per minute: check a few times, not often.

## Claude in the cloud

When Claude works from its cloud workspace with Lee's PC linked:

- Clone or worktrees under `/home/claude/` (remote usually named `github`). Use `gh` as `env -u GH_TOKEN gh ...`.
  The permission check sometimes refuses merges and re-runs; if Lee has said to merge, say what was refused.
- Pushing tags and editing GitHub releases are done **from Lee's PC**, with Desktop Commander `start_process`
  (PowerShell), not from the cloud. Builds and tests that need Windows run there too.
- Moving files: the PC's connected folder is `D:\develop\trizbort`. Copy files into `D:\develop\trizbort\artifacts\`,
  then `device_stage_files` (they appear under `/mnt/user-data/uploads/trizbort/artifacts/`). The other way: write to
  `/mnt/user-data/outputs/` and `device_commit_files` to `D:\develop\trizbort\artifacts\`.
- Language pack files written on the PC have CRLF line endings: strip them when bringing them back.
- Commits end with `Co-Authored-By:` and `Claude-Session:` lines, and PR bodies with "Generated with Claude Code" and
  the session address, as the session's reminder gives them.

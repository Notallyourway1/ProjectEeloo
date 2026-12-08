# Handoff

Updated 8 December 2026, for picking this project back up in a fresh session. Read this
first, then `FLIGHT-MANUAL.md` for how the mod itself behaves.

## What this is

**Project Eeloo** (formerly **Project Pluto**) — a Kerbal Space Program 1.12.x mod: the
**SLAM**, a nuclear ramjet cruise missile, as one part with boosters, reactor, warheads,
probe core and a bombing-run autopilot, plus a ground launcher. It depicts the real
1957–1964 U.S. Air Force **Project Pluto**/SLAM program (kept as the real historical name
throughout — only the mod's own brand changed).

## Links

- **GitHub (current):** https://github.com/Notallyourway1/ProjectEeloo (the old
  `.../ProjectPluto` URL/clone still works; GitHub redirects it)
- **SpaceDock:** https://spacedock.info/mod/4919/Project%20Eeloo
- **Discord:** https://discord.gg/hJWrPhXcP
- **Latest published release:** `V0.5` on GitHub and SpaceDock. Release assets are named
  `ProjectPluto-<version>-<commit>.zip` and hold `INSTALL.txt`, `FLIGHT-MANUAL.md` and
  `GameData/ProjectPluto`.

## Rename decisions (Pluto → Eeloo) — so this doesn't get re-litigated

The user renamed the repo/SpaceDock listing to "Project Eeloo" (Eeloo is a real KSP dwarf
planet; a thematic choice). A later rename to "Project Plock" was tried and reverted.
Matched everywhere **except**, kept as "Pluto" on purpose:

- The installed folder `GameData/ProjectPluto`, the plugin filenames `ProjectPluto.dll` /
  `ProjectPlutoClouds.dll`, and the KSP part IDs `projectPlutoSLAM` /
  `projectPlutoLaunchPad` — these are what's actually saved inside players' existing
  installs and `.craft`/persistent save files.
- The `KSPAssembly`/`KSPAssemblyDependency` identity strings (`PlutoAssembly.cs`,
  `SourceClouds/AssemblyInfo.cs`) and the ModuleManager `:NEEDS[]`/`:AFTER[]` directives
  keyed off them (`PlutoWaterfall.cfg`) — renaming these risks silently breaking those
  patches.
- A few internal, never-shown-to-players strings: the `[ProjectPluto]`/
  `[ProjectPlutoClouds]` log tags, the `Pluto-mushroom`/`-stem` EVE cloud layer names, the
  `PlutoTrueVolumetrics` ModuleManager tag.
- The source file names (`Pluto*.cs`).
- The real history: "Project Pluto (1957–1964)" in the part's flavour text and the
  README's "Historical background" section.

Renamed to Eeloo: the C# namespaces (`ProjectEeloo`, `.Tests`, `ProjectEelooClouds`), every
class name (`ModulePluto*` → `ModuleEeloo*`, `Pluto*` → `Eeloo*`), the part `title`/
`author` fields, the Difficulty Options section name, self-referential screen text, the
docs, and the VAB search tags (added `eeloo`, kept `pluto` too so old muscle memory still
finds it).

## BDArmory (removed in V0.4, back in V0.5)

- `PlutoBDArmory.cfg` gives the missile fixed hit points. The weapon manager is **not** in
  that patch: it force-activates its part when it starts, which lit the boosters at scene
  load, so `PlutoBda.cs` adds it at launch (and again after a reload).
- A module added at runtime gets no empty lists from Unity, and BDArmory never creates some
  of its own. `EelooSerializedFields.FillEmpty` does it; without it BDArmory threw on every
  physics step.
- Written against BDArmory 1.13.1.

## Open problem

The volumetric mushroom cloud was seen about 560 m to one side of its blast. The cause has
not been found. The add-on logs two `Placement check` lines in `KSP.log` when a single
volumetric cloud is up: read those from the next flight.

## Standing instructions to carry forward

- **Malware check:** full check once per new file/dependency/downloaded code; after that,
  scan only new/changed lines and say briefly what was checked. Keep checks local — never
  upload the user's files to outside scanners.
- **Commits:** author `Notallyourway1 <359864114+Notallyourway1@users.noreply.github.com>`
  via `git -c user.name=... -c user.email=...`; conventional prefixes
  (`feat`/`fix`/`chore`/`docs`/`remove`); end messages with whatever attribution line the
  *current* system reminder specifies (it's changed between Sonnet 5 and 5.5 a few times
  this session — use the live one, don't assume).
- **Workflow:** for `Source/Core` maths, write the test first, watch it fail, then
  implement. Build (`build-mono.sh`) → test (`run-tests.sh`) → install into the local KSP
  `GameData` → commit/push → tell the user plainly it hasn't been tried in game.
- **Publishing/`main`:** only touch `main` or publish a GitHub release/SpaceDock version
  after the user's clear yes. Publishing is done via Claude in Chrome (the user's real,
  already-signed-in browser), not the built-in browser pane — ask first if unsure which.
- **Privacy:** never put the user's email or local file paths in anything public.
- Report outcomes plainly — if something's untested, say so; don't hedge or oversell.

## Building

- Mono (`mcs`) may not be on PATH in Bash: add its `bin` folder first.
- Build: `bash build-mono.sh "<KSP folder>/KSP_x64_Data/Managed"`
  → `GameData/ProjectPluto/Plugins/ProjectPluto.dll` and `ProjectPlutoClouds.dll`
- Install: copy `GameData/ProjectPluto` into `<KSP folder>/GameData`.
- Tests (game-independent Core logic, plain Mono, no KSP needed): `bash run-tests.sh` — 264
  passing at `V0.5`.
- `gh` (GitHub CLI) is **not installed** on the machine used so far; raw `git` plus
  unauthenticated `curl` against the GitHub REST API served for read-only checks.

## Not yet confirmed in game

The list is in `FLIGHT-MANUAL.md` under the same heading.

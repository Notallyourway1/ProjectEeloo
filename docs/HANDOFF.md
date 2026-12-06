# Handoff

Written 6 December 2026, for picking this project back up in a fresh session. Read this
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
- **Latest published release:** GitHub `V0.3` / SpaceDock `V0.3` (commit `ddd7910`). This
  does **not** include the Eeloo rename, the BDArmory removal, or the doc fixes below —
  see "Unmerged work" first.

## Unmerged work — read this before doing anything else

Branch **`rename-to-eeloo`** (pushed, at commit `ea8f5eb`) has three commits not on
`main` (`origin/main` is still at `057973d`, the user's own README-only rename commit):

1. `093e606` — rename the mod's own branding from Pluto to Eeloo across the C#
   namespace/classes, part titles, docs, screen text and the Difficulty Options section.
2. `aaa9298` — remove BDArmory support entirely (it was added, found to have a bug, fixed,
   then the user asked to remove it outright — see "BDArmory" below).
3. `ea8f5eb` — fix four leftover "search pluto" instructions in the docs and VAB part tags
   that the rename commit missed (found on review).

**Why it's not on `main`:** Claude Code's own Auto Mode safety classifier blocked direct
`git push origin main` twice this session — once for a large (105-file) change
("Destructive or Unwanted Actions"), once just for pushing to `main` without review
("Undermining Oversight"). Pushing to a side branch instead worked fine. This isn't a
GitHub or repo setting; it's this session's own guardrail, and the user would need to
grant a Bash permission rule (or merge the PR themselves) to get it onto `main` directly.

**Next step:** merge `rename-to-eeloo` → `main` yourself, or open the PR GitHub already
offers (https://github.com/Notallyourway1/ProjectEeloo/pull/new/rename-to-eeloo), or ask
me to push directly once you've allowed it. None of this branch's changes have been tried
in game yet, and no new release/SpaceDock version has been built from it.

## Rename decisions (Pluto → Eeloo) — so this doesn't get re-litigated

The user renamed the repo/SpaceDock listing to "Project Eeloo" (Eeloo is a real KSP dwarf
planet; a thematic choice). Matched everywhere **except**, kept as "Pluto" on purpose:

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
- The real history: "Project Pluto (1957–1964)" in the part's flavour text and the
  README's "Historical background" section.

Renamed to Eeloo: the C# namespaces (`ProjectEeloo`, `.Tests`, `ProjectEelooClouds`), every
class name (`ModulePluto*` → `ModuleEeloo*`, `Pluto*` → `Eeloo*`), the part `title`/
`author` fields, the Difficulty Options section name, self-referential screen text, the
docs, and the VAB search tags (added `eeloo`, kept `pluto` too so old muscle memory still
finds it).

If a similar rename is ever needed again, the Perl script used is at
`rename_pluto_to_eeloo.pl` in this session's scratch folder (may not survive — the logic
is: protect quoted literals for GameData paths, part IDs, the `[ProjectPluto...]` log tags,
the cloud-layer names and the `PlutoTrueVolumetrics` tag, then blind-substitute `Pluto` →
`Eeloo` everywhere else, then hand-fix the `.cfg` `MODULE { name = ... }` lines and
display-text fields to match).

## BDArmory — fully removed, don't assume it's still there

BDArmory support (fixed hit points + letting its radar/weapons target the missile) was
added, found to have a bug (BDArmory's weapon manager force-activates its whole part when
it starts, which lit the boosters the moment the flight scene loaded — fixed by attaching
it only once the boosters are actually lit), then the user asked to remove BDArmory
support entirely. It is now fully gone: no `PlutoBDArmory.cfg`, no weapon-manager-attach
code, no mentions anywhere in the docs. If asked to re-add it, the old design (add the
weapon manager once boosters light, not at load) is worth reusing rather than
rediscovering — see the removal commit `aaa9298` for exactly what was taken out.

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

## Local environment (this machine)

- KSP install: `C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program`
- Managed DLLs for building: `...\KSP_x64_Data\Managed`
- Mod installs to: `...\GameData\ProjectPluto` (folder name intentionally unchanged)
- Mono (`mcs`) is at `C:\Program Files\Mono\bin` but **not on PATH** in Bash — prefix
  commands with `export PATH="/c/Program Files/Mono/bin:$PATH"`
- Build: `bash build-mono.sh "C:/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program/KSP_x64_Data/Managed"`
  → `GameData/ProjectPluto/Plugins/ProjectPluto.dll` and `ProjectPlutoClouds.dll`
- Tests (game-independent Core logic, plain Mono, no KSP needed): `bash run-tests.sh` — 204
  passing as of `ea8f5eb`
- `gh` (GitHub CLI) is **not installed**; this session used raw `git` plus unauthenticated
  `curl` against the GitHub REST API for read-only checks instead
- This session's repo checkout lives under a scratch `Temp` folder that will be cleared —
  if picking this up fresh, re-clone instead of assuming it's still there:
  `git clone https://github.com/Notallyourway1/ProjectEeloo.git`

## Not yet done / don't assume

- `rename-to-eeloo` is not merged to `main`.
- Nothing from this session (BDArmory add-then-remove, the sea-burst mushroom pillar fix,
  the bombing-run dive/pull-out fix, in-flight launcher re-aim, the whole Eeloo rename) has
  been tried in game.
- No new release/version has been built or published since `V0.3`.
- The GitHub repo's "About" description and SpaceDock's short/long description text were
  not checked for leftover "Pluto" branding this session — worth a quick look if doing a
  full pass.

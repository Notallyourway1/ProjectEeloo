# Project Eeloo flight manual

How to fly the SLAM, what it can't do, and what can go wrong.

The numbers here come from the mod's code and part settings. Figures marked "calculated" assume stock
Kerbin air at 288 K and are not measurements from flights. Much of the mod has **not been confirmed in
game** yet (see [the last section](#not-yet-confirmed-in-game)).

- [Read this first](#read-this-first)
- [Quick start](#quick-start)
- [Parts and building](#parts-and-building)
- [Launch](#launch)
- [Engine and reactor](#engine-and-reactor)
- [Take-off autopilot](#take-off-autopilot)
- [Bombing run](#bombing-run)
- [Warheads](#warheads)
- [Controls and action groups](#controls-and-action-groups)
- [Limits](#limits)
- [Hazards](#hazards)
- [Troubleshooting](#troubleshooting)
- [Settings you can change](#settings-you-can-change)
- [Not yet confirmed in game](#not-yet-confirmed-in-game)

## Read this first

> **The manual "Release warhead" button has no safety lock.** It works on the launch pad. It only warns
> you, then drops the warhead anyway. Auto-release and the bombing run hold unsafe releases (not with **Blasts destroy craft** off); the button
> and its action group do not.

> **It cannot land.** It has no wheels or parachute. However it is destroyed in flight, it goes off as a
> nuclear blast with a 1.5 km damage radius (adjustable), even with no warheads left.

> **The reactor is unshielded.** It kills kerbals near it: about 4 seconds at 100 m at full power.

> **Auto-release drops the first warhead as soon as you switch it on** (if the release is safe).

> **In a bombing run, "Release on target" is off by default.** With it off, warheads start dropping on
> a timer as soon as the missile reaches run height, even if you have a target selected.

> **Don't press "Jettison boosters" on the ground.** The ramjet makes no thrust at rest, so the missile
> can't take off without them.

## Quick start

1. In the VAB, start a craft with **Project Eeloo SLAM**.
2. Attach **Project Eeloo Launcher** under its belly (the side with the air scoop).
3. Check the staging list: launcher and boosters in the same stage.
4. Launch, then stage once.
5. Let the take-off autopilot climb and cruise, or move the controls to take over.
6. Pick a target, turn **Release on target** on, then choose **Commence bombing run**.

## Parts and building

Both parts are in the **Command** tab (search "eeloo"). Career and Science modes unlock both with
**Nuclear Propulsion**.

| Part | Mass | Cost | What it is |
|---|---|---|---|
| Project Eeloo SLAM | 30.5 t plus 12.75 t of booster fuel | 45,000 | The whole missile: boosters, reactor, ramjet, 16 warheads, probe core, antenna, reaction wheels, autopilot |
| Project Eeloo Launcher | 2 t | 1,500 | Cradle and tower that holds it until launch |

- The missile is 26.8 m long and needs no other parts.
- At about 45 t with the launcher, it is over the 18 t limit of a level 1 stock launch pad.
- **Direction:** the missile flies toward the side its belly faced before tilting. Turn the missile
  before attaching the launcher.
- **Launch elevation:** 15–90°, default 45°, set in the launcher's menu in the VAB. It can also be changed
  on the pad in flight, until the missile is released: the whole craft turns about the missile and is put
  back on the ground, and the tower is measured again. Not yet checked in game.
- The tower length adjusts itself to reach the ground. In the VAB or SPH the craft is raised if the
  launcher's base would go under the floor.
- You can also place the launcher first and attach the missile to it.

### Requirements and optional mods

**Required:** Kerbal Space Program 1.12.x (built against 1.12.5). No other mods and no DLC.

**Optional:**

| Mod | Adds | It needs |
|---|---|---|
| [Waterfall](https://github.com/KSPModStewards/Waterfall/releases) (0.9.0 or 0.11.0) | The light-bending ripple at the sound barrier | Module Manager |
| Stock Waterfall Effects (0.8.0), with Waterfall | A better ramjet exhaust plume | Module Manager, Waterfall, B9PartSwitch |
| Blackrack's True Volumetric Clouds (V5, paid) | A volumetric mushroom cloud for a warhead burst on the ground on Kerbin, replacing the smoke one as it forms | Module Manager |
| BDArmory (1.13.1) | Nothing to fly. BDArmory's radar and weapons can target the missile; it gets a fixed 6,000 hit points, and one they shoot down goes off as a single warhead blast | Module Manager |

CKAN can install these and what they need. Without them the missile works the same; it keeps its
simpler stock exhaust and has no ripple.

**With BDArmory:** Eeloo is not a BDArmory missile, so BDArmory's weapon manager cannot fire or guide it.
Eeloo's own controls work as before. What changes:
- At launch the missile gets BDArmory's weapon manager (with no weapons), so BDArmory counts it as an
  aircraft on a team, and it gets it again if a missile in flight is reloaded. It is added then, not in the editor: the weapon manager activates
  its whole part when it starts, and the missile is one part, so it lit the boosters when the flight scene
  loaded. Its radar, guard mode, turrets and missile platforms can then lock on and shoot at it. They
  only shoot at another team: the missile is put on team B (a new weapon manager starts on A). Pick
  another with the weapon manager's Team button, which is remembered, or change `bdaTeam` in `Pluto.cfg`.
  A team marked neutral is never shot at.
- A craft that carries the missile and has its own weapon manager keeps it: the missile gets one only
  once it has separated, and joins that craft's team so its guns leave the missile alone.
- The missile has 6,000 hit points, a gameplay estimate; BDArmory would otherwise work a figure out from
  the part's mass and size. Change `maxHitPoints` in `PlutoBDArmory.cfg` to make it harder or easier to
  shoot down.
- When BDArmory brings it to zero, the missile is destroyed by KSP's own rules, so it goes off as one
  warhead blast, the same as any other kill in flight.
- A warhead blast destroys every part in range, whatever armour or hit points it has.
- Leave the missile on BDArmory's default aluminium hull. A steel or titanium hull replaces its heat
  limit (2000 K) with a lower one.

### Install

1. Quit KSP.
2. Copy the `GameData/ProjectPluto` folder into the `GameData` folder of your KSP installation.
3. Check that the file ends up at `GameData/ProjectPluto/Plugins/ProjectPluto.dll`.
4. Start KSP and search "eeloo" in the editor.

To update, delete the old `GameData/ProjectPluto` folder first. To remove the mod, delete that folder.

## Launch

1. Before launch, check the **Autopilot** group: take-off autopilot on or off, and cruise height.
2. If you will fly it yourself, set the throttle up first.
3. Stage once. The boosters light, the missile slides off the cradle and the reactor starts warming up.
   The cradle keeps it on a straight line until its tail is clear.
4. The launcher blows itself up when the missile is 60 m away, or 3 s after release if the missile is
   gone.
5. The boosters burn for about 18–20 s. They can't be throttled or shut down.
6. At burnout they drop off by themselves and the ramjet takes over.

Keep other craft and kerbals well away from the launch site: the reactor is powering up as it leaves.

## Engine and reactor

The right-click menu's **Reactor and engine** group has two lines:

- **Reactor:** state (Cold, Warming, Running, Scrammed, Breached), power and core temperature.
- **Ramjet:** thrust, exhaust temperature, cooling air and inlet state.

How it behaves:

- The throttle sets how much reactor power you ask for.
- Power is also capped by what the incoming air can cool. Slow or thin air means less power.
- The ramjet burns no fuel and needs no oxygen. It only needs air moving through it.
- The reactor warms up in about 20 s and produces 5 units of electricity a second.
- **SCRAM** shuts it down. **Restart** works once the core is below 800 °C (about 5 s after a SCRAM
  from full power, calculated).
- An automatic SCRAM happens if the core passes 1,500 °C.
- **Inlet unstart:** above Mach 4.5 the scoop loses 80% of its air. Slow below Mach 4.0 for 2 s to get
  it back.

## Take-off autopilot

On by default. It starts when the boosters are lit and the missile is off the launcher.

1. Flies straight for at least 1.5 s, until it reaches 80 m/s.
2. Climbs toward the **Cruise height** (300–5,000 m above the ground ahead, default 1,000 m).
3. After burnout, holds the climb to about level while below 400 m/s so the ramjet can build speed.
4. Cruises at the **Cruise and run speed** (Mach 2–4, default 3), wings level.

- It does not steer to a target. It flies on in the direction it was launched.
- Moving pitch, yaw or roll (more than 5%) hands control to you at once. The throttle stays where the
  autopilot had it.
- It also ends if you switch it off, start a bombing run, leave the atmosphere, lose the reactor after
  burnout, or load a save.
- It turns SAS off while flying and turns it back on afterwards.
- It only works once the missile is its own craft, with the missile as the root part.

## Bombing run

**To start it you need:** the reactor running (not still warming up), at least one warhead, and an
altitude inside the atmosphere below 20 km.

1. **Pick a target:** another craft, a planted flag or an active navigation waypoint on the same
   planet. Or none, to fly straight. Targets on other planets and moons are ignored.
2. Decide on **Release on target** (see below).
3. Set **Run height** (100–500 m, default 150 m) and **Cruise and run speed**.
4. **Commence bombing run.** It dives, then follows the terrain.

| Release on target | Target | What happens |
|---|---|---|
| On | Selected | One warhead is thrown to land on the target, then the run ends |
| On | None | A warhead every **Release interval** until none are left |
| Off | Selected | Steers toward the target, but drops a warhead every **Release interval** from the moment it reaches run height |
| Off | None | A warhead every **Release interval** along a straight line |

- **Release interval:** 2–120 s, default 60 s. At Mach 3, 10 s is about 10 km.
- On-target release only starts working out the throw within 20 km, and only releases if it can land
  within 400 m to either side. Otherwise it keeps the warhead and keeps steering toward the target.
- If an on-target release would leave the missile inside its own blast, **the run is aborted**.
- The run also ends if you move the controls, choose **Abort bombing run**, the reactor stops, the
  missile leaves the atmosphere, or you load a save. With **Release on target** on, it also ends if the
  target is lost, and **Auto-release** is switched off when the run starts.
- Only the miss along the ground counts, so a target on a hill is fine. Nothing is thrown at a plane or
  a station: the target must be on or near the ground.
- With **Release on target** on and only a target on another planet selected, the run does not start.

## Warheads

- 16 warheads of 0.5 t each. The missile gets lighter with each release.
- Each is tossed up (30 m/s) and back (10 m/s) from the top hatches.
- It arms after 2 s and explodes when it hits the ground or water. If it never does, it explodes after
  120 s, wherever it is.
- Blast: 280 m fireball radius, 3 km cloud, **1.5 km damage radius** (adjustable). Craft and kerbals
  inside it are destroyed, including craft too far from you to be loaded; a message names those. Space
  Center buildings are not damaged. The visible shockwave rolls out farther than the damage does.
- **This is permanent.** A base, flag or parked craft within the damage radius of any warhead is gone,
  whether or not you could see it. A crash blast does the same.
- **Settings:** pause menu → **Settings** → the **Difficulty** button → **Project Eeloo**. Saved with
  each game.
  - **Blasts destroy craft** (on by default). Off, blasts are only looks and sound and no release is
    held; radiation still applies.
  - **Damage radius** (500 m to 5 km, default 1.5 km).
- A release counts as unsafe if the missile would still be within the damage radius when the warhead
  lands. Fly fast and level before releasing by hand.

**A bigger damage radius limits bombing.** How far the missile is from the impact when the warhead
lands (sea level on Kerbin); a release is held, or an on-target run aborted, if the damage radius is
bigger than this:

| Run height | Mach 2 | Mach 2.5 | Mach 3 | Mach 4 |
|---|---|---|---|---|
| 150 m | 1.2 km | 1.7 km | 2.3 km | 3.7 km |
| 300 m | 1.7 km | 2.5 km | 3.3 km | 5.3 km |
| 500 m | 2.4 km | 3.4 km | 4.6 km | 7.3 km |

At the default 1.5 km, fly Mach 2.5 or faster at 150 m. Mach 2 needs 300 m or more.
- A blast that catches another Eeloo does not set off its warheads.
- Warheads still falling vanish if you quickload or leave the flight scene.

## Controls and action groups

| Right-click menu | Action group | Notes |
|---|---|---|
| Release warhead | yes | **No safety lock** |
| Auto-release | Toggle auto-release | First drop is immediate; unsafe drops are held |
| Release interval | – | 2–120 s |
| Release on target (bombing run) | – | Off by default |
| Commence bombing run | yes | |
| Abort bombing run | yes | |
| Take-off autopilot | – | Also settable in the VAB |
| Cruise height | – | 300–5,000 m |
| Run height | – | 100–500 m |
| Cruise and run speed (Mach) | – | 2.0–4.0 |
| SCRAM reactor | yes | |
| Restart reactor | yes | Core below 800 °C |
| Jettison boosters | yes | Emergency only, in flight |
| Release missile (launcher) | yes | Normally done by staging |

## Limits

### Speed and height

Thrust at full throttle, calculated, including the mod's 1.5 multiplier:

| Mach | Speed at sea level | Sea level | Half sea-level air | A tenth of sea-level air |
|---|---|---|---|---|
| 0 | 0 m/s | none | none | none |
| 0.25 | 85 m/s | 21 kN | 10 kN | 2 kN |
| 0.5 | 170 m/s | 80 kN | 40 kN | 8 kN |
| 0.8 | 272 m/s | 192 kN | 96 kN | 19 kN |
| 1.2 | 408 m/s | 297 kN | 190 kN | 38 kN |
| 2 | 681 m/s | 415 kN | 367 kN | 74 kN |
| 3 | 1,021 m/s | 439 kN | 408 kN | 88 kN |
| 4 | 1,361 m/s | 408 kN | 267 kN | 53 kN |
| 4.5 (inlet limit) | 1,531 m/s | 165 kN | 82 kN | 16 kN |

- **Minimum:** nothing at rest, weak below about Mach 0.7.
- **Maximum:** keep below Mach 4.5. Thrust falls to nothing around Mach 4.7 at sea level.
- **Height:** thrust fades as the air thins and stops above the atmosphere.
- These are engine figures only. Top speed also depends on KSP's drag.

### Structure and impact

| Limit | Value |
|---|---|
| Impact tolerance | 12 m/s |
| Maximum temperature | 2,000 K (skin 2,400 K) |
| Reactor heat into the airframe at full power | about 1.2 MW |

Watch the temperature gauge on long, fast, low flights.

### Autopilot terrain following

- It sees **terrain and sea only**: not buildings, trees or other craft.
- It looks 5 km straight ahead in 250 m steps. Narrow peaks between steps, or hills to the side during
  a turn, can be missed.
- It plans on climbing no steeper than 8°. Cliffs and sharp mountains can be too much for it.
- Limits: 30° climb, 15° dive, 60° bank, and it eases off above 6 g.
- A low run height in mountains is a good way to lose the missile.

### Time warp, saving and switching craft

- Keep the missile as the craft you're flying. Stock KSP removes craft left flying in the atmosphere
  once they are out of range.
- Loading a save ends both autopilots.
- The exhaust trail and falling warheads are not saved. Radiation doses and crash sites are.
- Autopilots and effects have not been checked under physics time warp.

### Power and control

- Without the reactor you have the 200-unit battery. Reaction wheels drain it quickly.
- The built-in antenna is small. Far away or very low, it may lose its CommNet link, which can cost you
  control if your save requires a signal.

## Hazards

### Radiation

Distance is the only protection: walls and parts don't shield. Calculated at full power:

| Distance | Dose rate | Lethal dose (6 Sv) after |
|---|---|---|
| 10 m | 136 Sv/s | under 0.1 s |
| 50 m | 5.4 Sv/s | 1 s |
| 100 m | 1.4 Sv/s | 4 s |
| 250 m | 0.22 Sv/s | 28 s |
| 500 m | 0.054 Sv/s | 2 minutes |
| 1 km | 0.014 Sv/s | 7 minutes |

- Warnings appear at 0.1 Sv and 1 Sv. **Doses add up and never wear off.**
- A kerbal on EVA who takes a lethal dose is destroyed.
- Kerbals aboard the same craft as the missile are not dosed.
- The **exhaust trail** doses kerbals under the flight path and fades over about five minutes.

### Crashes

- **However the missile is destroyed in flight, it goes off as one nuclear blast:** hitting the ground,
  water, a building or another craft, overheating or breaking up. It does so even with no warheads left.
- No blast with KSP's **No Crash Damage** cheat on, if the missile is caught in a warhead's blast, or if
  you only recover, revert or terminate it.
- **This includes accidents at the Space Center.** A missile destroyed on the runway or pad destroys
  every craft within the damage radius (1.5 km by default), permanently.
- A reactor destroyed above 10% power breaches and leaves a radiation source for 10 minutes.
- **To crash with less harm:** SCRAM first, so there is no breach or radiation site. To keep the blast
  from destroying anything, switch **Blasts destroy craft** off.

### The sound barrier

The vapour cone, ring and sonic boom are looks and sound only. They damage nothing.
The vapour is drawn as stacked see-through shells with a generated cloud-noise texture that drifts back along the cone; it is not drawn from more than 4 km away.

## Troubleshooting

| Problem | Check |
|---|---|
| Can't find the launcher | **Command** tab, or search "eeloo" |
| Launches the wrong way | Turn the missile before attaching the launcher |
| No thrust after burnout | Throttle up; is the reactor Running; speed above Mach 0.7; inlet not unstarted; still in the air |
| "Bombing run needs the reactor running" | Wait until the reactor line says Running |
| "Auto-release holding" | Too slow or low: climb or speed up |
| "Core too hot to restart" | Wait a few seconds |
| Inlet unstarted | Slow below Mach 4.0 and hold for 2 s |
| Autopilot won't start | The missile must be off the launcher and be the root part |
| Autopilot pitches or rolls the wrong way | Set `pitchSign` or `rollSign` to `-1` (below) |
| No ripple at the sound barrier | Needs Waterfall |
| Ripple looks wrong | Set `refractionStrength = 0` (below) |
| Vapour cone looks wrong or costs frames | Set `vapourTexture = false` or `vapourDepth = 0` (below) |

## Settings you can change

Edit the files in `GameData/ProjectPluto/Parts/` with KSP closed.

| File | Setting | Default | Effect |
|---|---|---|---|
| Pluto.cfg | `thrustMultiplier` | 1.5 | Ramjet strength |
| Pluto.cfg | `electricRate` | 5 | Electricity from the reactor, units a second |
| Pluto.cfg | `autoReleaseSeconds` | 60 | Starting release interval |
| Pluto.cfg | `pitchSign`, `rollSign` | 1 | Flip an autopilot control |
| Pluto.cfg | `vapourDepth` | 0.9 | Vapour cone thickness; 0 turns it off |
| Pluto.cfg | `refractionStrength` | 0.25 | Light-bending ripple; 0 turns it off |
| Pluto.cfg | `vapourTexture` | true | Wispy, patchy cloud look on the vapour; `false` gives the older smooth shells |
| PlutoLaunchPad.cfg | `selfDestructDistance` | 60 | Distance in metres; 0 keeps the launcher |

## Not yet confirmed in game

These are built and covered by tests where possible, but have not been confirmed in flight:

- The take-off and bombing-run autopilots, including the roll-direction fix.
- The crash blast and the launcher blowing itself up.
- The vapour cone, ring, ripple and sonic boom.
- Flying on planets without oxygen.
- The volumetric mushroom cloud (needs True Volumetric Clouds V5; Kerbin, ground bursts, ground below
  600 m). It is Project Kundial's cloud shrunk to Eeloo's blast, and the cloud mod's maps are about 460 m
  across, so the stem may look chunky. Delete `ProjectPlutoClouds.dll` to go back to the smoke cloud.
  The cap is kept at least twice as wide as the stem from the first seconds, because a wide stem under a
  small cap showed as a pillar at a sea burst. It takes over from the smoke cloud about 20 seconds after
  the burst, once it can be the same size. If it appears beside the blast, the lines marked "Placement
  check" in KSP.log say how far off it was painted.
- The bombing run's dive: at most 10° down (it was 15°), and the pull-out starts sooner to allow for the
  time the flight path takes to turn. Worked out with a model of that lag, not flown.
- Changing the launch elevation on the pad in flight.
- BDArmory: that `PlutoBDArmory.cfg` applies (6,000 hit points and a weapon manager on the missile),
  that BDArmory radar, turrets and missile platforms lock on and fire at it, and that one it shoots down
  goes off as one blast. In a test flight the weapon manager was added and put on team B; the rest follows
  from reading BDArmory's source, not from a test in game.

The rest has not been checked item by item in game either. Expect tuning changes. If something behaves
differently from this manual, the game is right and the
manual needs fixing.

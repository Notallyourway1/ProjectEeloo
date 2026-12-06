using System;
using UnityEngine;

namespace ProjectEeloo
{
    // Two autopilots. Take-off (a setting, on by default): flies off the launcher, climbs to the cruise
    // height and cruises there. Bombing run: dives to the run height, follows the terrain toward the
    // target, releases the warheads, then hands control back. Any manual input ends either one.
    public sealed class ModuleEelooAutopilot : PartModule
    {
        private const float ManualThreshold = 0.05f;
        private const float LevelOffSeconds = 2f;
        private const int PredictEveryFrames = 5;
        private const int LookaheadEveryFrames = 5;
        // Only predict a toss when the target is this close ahead along the track.
        private const double PredictRangeM = 20000;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Take-off autopilot",
            groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle),
            UI_Toggle(disabledText = "Off", enabledText = "On", scene = UI_Scene.All)]
        public bool takeoffAutopilot = true;

        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Cruise height",
            guiUnits = " m", groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle),
            UI_FloatRange(minValue = 300f, maxValue = 5000f, stepIncrement = 100f, scene = UI_Scene.All)]
        public float cruiseHeight = 1000f;

        [KSPField(isPersistant = true, guiActive = true, guiName = "Run height", guiUnits = " m",
            groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle),
            UI_FloatRange(minValue = 100f, maxValue = 500f, stepIncrement = 10f, scene = UI_Scene.Flight)]
        public float runHeight = (float)EelooConstants.RunHeightM;

        [KSPField(isPersistant = true, guiActive = true, guiName = "Cruise and run speed (Mach)", guiFormat = "F1",
            groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle),
            UI_FloatRange(minValue = 2f, maxValue = 4f, stepIncrement = 0.1f, scene = UI_Scene.Flight)]
        public float runMach = (float)EelooConstants.RunMach;

        [KSPField(guiActive = true, guiName = "Autopilot", groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle)]
        public string status = "Manual control";

        // Flip these in the part config if a control axis turns out reversed in game.
        [KSPField] public float pitchSign = 1f;
        [KSPField] public float rollSign = 1f;

        // Saved so a reload in the middle of a run can undo what the run changed.
        [KSPField(isPersistant = true)] public bool runActive;
        [KSPField(isPersistant = true)] public bool runOwnsAutoRelease;
        [KSPField(isPersistant = true)] public bool sasWasOn;
        [KSPField(isPersistant = true)] public bool takeoffDone;
        [KSPField(isPersistant = true)] public bool takeoffActive;

        private EelooRunController run;
        private readonly EelooTossTrigger toss = new EelooTossTrigger();
        private readonly EelooTargetWatch targetWatch = new EelooTargetWatch();
        private System.Tuple<double, double> waypointKey;
        private EelooPid pitchPid, rollPid, throttlePid;
        private ModuleEelooWarheads warheads;
        private ModuleEelooReactor reactor;
        private ModuleEelooBoosters boosters;
        private EelooTakeoffController takeoff;
        private EelooTakeoffPhase shownTakeoffPhase;
        private bool attached;
        private Vessel subscribed;
        private float levelOffLeft;
        private int frame;
        private double[] samples;
        private double desiredAsl;
        private double groundAsl;
        // The throttle the autopilot last set, or below zero if it has not set one yet.
        private float ownThrottle = -1f;

        public override string GetInfo() =>
            "Take-off autopilot (on by default): flies off the launcher, climbs to the cruise height and cruises " +
            "there until you move the controls.\n" +
            "Bombing-run autopilot. Manual control until you choose Commence bombing run; then it dives to " +
            $"{EelooConstants.RunHeightM:0} m, follows the terrain at Mach {EelooConstants.RunMach:0} toward the " +
            "selected target and releases the warheads. Any control input aborts the run.";

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            warheads = part.FindModuleImplementing<ModuleEelooWarheads>();
            reactor = part.FindModuleImplementing<ModuleEelooReactor>();
            boosters = part.FindModuleImplementing<ModuleEelooBoosters>();
            if (HighLogic.LoadedSceneIsFlight && takeoffActive)
            {
                if (sasWasOn && vessel != null)
                    vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                takeoffActive = false;
                takeoffDone = true;
                Post("Take-off autopilot ended by reload: manual control.");
            }
            if (HighLogic.LoadedSceneIsFlight && runActive)
            {
                // A run cannot survive a reload: undo what it switched on and hand control back.
                if (runOwnsAutoRelease && warheads != null)
                    warheads.autoRelease = false;
                if (sasWasOn && vessel != null)
                    vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                runActive = runOwnsAutoRelease = false;
                Post("Bombing run ended by reload: manual control.");
            }
            RefreshControls();
        }

        public void OnDestroy() => Detach();

        [KSPEvent(guiActive = true, guiName = "Commence bombing run", groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle)]
        public void CommenceRun()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || (attached && takeoff == null))
                return;
            if (reactor == null || !reactor.IsRunning)
            {
                Post("Bombing run needs the reactor running.");
                return;
            }

            run = new EelooRunController(runHeight);
            if (!run.TryEngage(vessel.altitude, vessel.mainBody.atmosphereDepth, warheads != null ? warheads.warheadsLeft : 0))
            {
                Post(run.Message);
                return;
            }

            // A target elsewhere is ignored; going on would drop warheads on the timer, not what was asked.
            if (warheads != null && warheads.releaseOnTarget && !FindTarget(vessel.mainBody).Has
                && HasTargetElsewhere(vessel.mainBody))
            {
                Post("Bombing run not started: the target is not on this planet.");
                return;
            }

            // The bombing run takes over from the take-off autopilot.
            if (takeoff != null)
                Detach();
            toss.Reset();
            targetWatch.Reset();
            runOwnsAutoRelease = false;
            levelOffLeft = 0;
            Attach();
            runActive = true;
            Post(run.Message);
            // A timer left running would drop more warheads during a run meant to throw one.
            if (warheads != null && warheads.releaseOnTarget && warheads.autoRelease && FindTarget(vessel.mainBody).Has)
            {
                warheads.autoRelease = false;
                Post("Auto-release switched off: this run throws one warhead at the target.");
            }
            RefreshControls();
        }

        [KSPEvent(guiActive = true, guiName = "Abort bombing run", groupName = EelooReadout.AutopilotGroup, groupDisplayName = EelooReadout.AutopilotGroupTitle)]
        public void AbortRun()
        {
            if (!attached || takeoff != null || run == null)
                return;
            // The run is already over and only levelling off: just hand the controls back.
            if (levelOffLeft > 0)
            {
                Detach();
                return;
            }
            run.Abort("Bombing run aborted.");
            Finish();
        }

        [KSPAction("Commence bombing run")]
        public void CommenceAction(KSPActionParam param) => CommenceRun();

        [KSPAction("Abort bombing run")]
        public void AbortAction(KSPActionParam param) => AbortRun();

        // Shared start for both autopilots: fresh controllers, SAS off (restored on detach), fly-by-wire on.
        private void Attach()
        {
            pitchPid = new EelooPid(0.06, 0.02, 0.02, -1, 1);
            rollPid = new EelooPid(0.03, 0.005, 0.01, -1, 1);
            throttlePid = new EelooPid(2.0, 0.4, 0, 0, 1);
            frame = 0;
            ownThrottle = -1f;
            samples = new double[(int)(EelooConstants.LookaheadRangeM / EelooConstants.LookaheadStepM) + 1];
            sasWasOn = vessel.ActionGroups[KSPActionGroup.SAS];
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            vessel.OnFlyByWire += Fly;
            subscribed = vessel;
            attached = true;
        }

        public void FixedUpdate()
        {
            if (takeoff != null && !takeoffAutopilot)
            {
                takeoff.End("Take-off autopilot switched off: manual control.");
                EndTakeoff();
                return;
            }
            if (!takeoffAutopilot || takeoffDone || attached || !HighLogic.LoadedSceneIsFlight || vessel == null
                || vessel.packed || boosters == null || !boosters.BoostEngineIgnited || !MissileIsFree())
                return;
            takeoffDone = true;
            takeoffActive = true;
            takeoff = new EelooTakeoffController(cruiseHeight);
            takeoff.Start();
            shownTakeoffPhase = takeoff.Phase;
            Attach();
            Post(takeoff.Message);
            RefreshControls();
        }

        // Off the launcher and flying on its own (not part of a carrier craft).
        private bool MissileIsFree()
        {
            if (vessel.rootPart != part)
                return false;
            foreach (Part child in part.children)
            {
                if (child.FindModuleImplementing<ModuleEelooLaunchPad>() != null)
                    return false;
            }
            return true;
        }

        private bool IsManual(FlightCtrlState s) =>
            vessel == FlightGlobals.ActiveVessel && (Mathf.Abs(s.pitch - s.pitchTrim) > ManualThreshold
                || Mathf.Abs(s.yaw - s.yawTrim) > ManualThreshold
                || Mathf.Abs(s.roll - s.rollTrim) > ManualThreshold);

        private void FlyTakeoff(FlightCtrlState s)
        {
            if (vessel != subscribed)
            {
                takeoff.End("Take-off autopilot off: missile changed vessel.");
                EndTakeoff();
                return;
            }
            float dt = TimeWarp.fixedDeltaTime;
            CelestialBody body = vessel.mainBody;
            Vector3d position = vessel.CoMD;
            Vector3d up = (position - body.position).normalized;
            Vector3d velocity = vessel.srf_velocity;
            Vector3d horizontal = Vector3d.Exclude(up, velocity);
            Vector3d track = horizontal.sqrMagnitude > 1 ? horizontal.normalized
                : (Vector3d)Vector3.ProjectOnPlane(vessel.transform.up, up).normalized;
            if (frame++ % LookaheadEveryFrames == 0)
            {
                for (int i = 0; i < samples.Length; i++)
                    samples[i] = TerrainAsl(body, position + track * (i * EelooConstants.LookaheadStepM));
                desiredAsl = EelooTerrainLookahead.DesiredAltitudeAsl(samples, takeoff.CruiseHeight,
                    EelooConstants.LookaheadStepM, EelooConstants.LookaheadClimbDeg);
            }

            bool boostersGone = boosters == null || boosters.boostersJettisoned;
            bool reactorOk = reactor != null && reactor.Model.IsPowered;
            takeoff.Update(dt, vessel.altitude, desiredAsl, vessel.srfSpeed, IsManual(s), boostersGone, reactorOk,
                vessel.altitude < body.atmosphereDepth);
            if (!takeoff.Flying)
            {
                EndTakeoff();
                return;
            }
            if (takeoff.Steering)
                FlyTo(s, takeoff.TargetFlightPathDeg, null, up, velocity, track, dt);
            SetThrottle(s, takeoff.Phase == EelooTakeoffPhase.Cruise
                ? (float)throttlePid.Update(runMach - vessel.mach, dt)
                : 1f);

            if (takeoff.Phase != shownTakeoffPhase)
            {
                shownTakeoffPhase = takeoff.Phase;
                if (takeoff.Phase == EelooTakeoffPhase.Cruise)
                    Post(takeoff.Message);
            }
            status = takeoff.Phase == EelooTakeoffPhase.ClearRail ? "Take-off: leaving the launcher"
                : takeoff.Phase == EelooTakeoffPhase.Climb ? "Take-off: climbing"
                : "Cruising";
        }

        private void EndTakeoff()
        {
            Post(takeoff.Message);
            Detach();
        }

        private void Fly(FlightCtrlState s)
        {
            if (vessel == null)
                return;
            if (takeoff != null)
            {
                FlyTakeoff(s);
                return;
            }
            if (run == null)
                return;
            if (vessel != subscribed)
            {
                // The missile separated from the craft it was part of: stop flying the old one.
                run.Abort("Bombing run aborted: missile changed vessel.");
                Finish();
                return;
            }

            // Only the active vessel takes player input; elsewhere the state holds our own last outputs.
            bool manual = IsManual(s);
            float dt = TimeWarp.fixedDeltaTime;
            CelestialBody body = vessel.mainBody;
            Vector3d position = vessel.CoMD;
            Vector3d up = (position - body.position).normalized;
            Vector3d velocity = vessel.srf_velocity;
            Vector3d horizontal = Vector3d.Exclude(up, velocity);
            Vector3d track = horizontal.sqrMagnitude > 1 ? horizontal.normalized : (Vector3d)Vector3.ProjectOnPlane(vessel.transform.up, up).normalized;

            if (levelOffLeft > 0)
            {
                // Run over: hold level flight briefly, then hand back control.
                if (manual)
                {
                    Detach();
                    return;
                }
                FlyTo(s, 0, null, up, velocity, track, dt);
                if (ownThrottle >= 0)
                    s.mainThrottle = ownThrottle;
                levelOffLeft -= dt;
                if (levelOffLeft <= 0)
                    Detach();
                return;
            }

            // Terrain look-ahead about ten times a second (the missile covers ~100 m between refreshes).
            if (frame++ % LookaheadEveryFrames == 0)
            {
                for (int i = 0; i < samples.Length; i++)
                    samples[i] = TerrainAsl(body, position + track * (i * EelooConstants.LookaheadStepM));
                desiredAsl = EelooTerrainLookahead.DesiredAltitudeAsl(samples, runHeight,
                    EelooConstants.LookaheadStepM, EelooConstants.LookaheadClimbDeg);
                groundAsl = samples[0];
            }
            double agl = vessel.altitude - groundAsl;
            bool inAtmosphere = vessel.altitude < body.atmosphereDepth;

            run.Update(dt, agl, desiredAsl, vessel.altitude, vessel.srfSpeed, manual,
                reactor != null && reactor.IsRunning, inAtmosphere, warheads != null ? warheads.warheadsLeft : 0);
            if (!run.Active)
            {
                Finish();
                return;
            }

            RunTarget target = FindTarget(body);
            EelooTargetChange change = targetWatch.Update(target.Key);
            if (change == EelooTargetChange.Changed)
                toss.Reset();
            else if (change == EelooTargetChange.Lost && warheads != null && warheads.releaseOnTarget)
            {
                // Carrying on would start dropping warheads on the timer, wherever the missile happens to be.
                run.Abort("Bombing run aborted: target lost.");
                Finish();
                return;
            }
            double? heading = EelooRunController.HeadingToTarget(target.Has, target.Has
                ? SignedAngle(track, Vector3d.Exclude(up, target.Position - position).normalized, up) : 0);
            FlyTo(s, run.TargetFlightPathDeg, heading, up, velocity, track, dt);
            SetThrottle(s, (float)throttlePid.Update(runMach - vessel.mach, dt));

            if (run.Phase == EelooRunPhase.Follow && warheads != null)
                Release(body, target, track, position);
            if (!run.Active)
            {
                Finish();
                return;
            }
            status = run.Phase == EelooRunPhase.Dive ? "Diving" : "Following terrain";
        }

        // Pitch toward the wanted flight-path angle; bank toward the target heading error (null = wings level).
        private void FlyTo(FlightCtrlState s, double flightPathDeg, double? headingErrorDeg, Vector3d up,
            Vector3d velocity, Vector3d track, float dt)
        {
            double speed = Math.Max(velocity.magnitude, 1);
            double currentFpa = Math.Asin(Math.Max(-1, Math.Min(1, Vector3d.Dot(velocity, up) / speed))) * 180 / Math.PI;
            double pitch = pitchPid.Update(flightPathDeg - currentFpa, dt);
            if (vessel.geeForce > EelooConstants.MaxG)
                pitch *= EelooConstants.MaxG / vessel.geeForce;

            double wantedBank = headingErrorDeg.HasValue ? EelooRunController.WantedBankDeg(headingErrorDeg.Value) : 0;
            // The vessel's "top" is opposite its reference transform's forward (KSP convention).
            Vector3d forward = vessel.ReferenceTransform.up;
            Vector3d top = -vessel.ReferenceTransform.forward;
            Vector3d levelTop = Vector3d.Exclude(forward, up);
            // Pointing nearly straight up there is no "level": take it as level, so pitching goes belly-wards.
            double bank = EelooRunController.BankReadable(levelTop.sqrMagnitude)
                ? SignedAngle(levelTop.normalized, Vector3d.Exclude(forward, top).normalized, forward)
                : 0;
            // No pull while steeply banked or inverted: roll upright first.
            pitch *= EelooRunController.PitchScaleForBank(bank);

            s.pitch = pitchSign * (float)pitch;
            s.roll = rollSign * (float)rollPid.Update(EelooRunController.RollError(wantedBank, bank), dt);
            s.yaw = 0;
        }

        private void SetThrottle(FlightCtrlState s, float throttle) => s.mainThrottle = ownThrottle = throttle;

        private void Release(CelestialBody body, RunTarget target, Vector3d track, Vector3d position)
        {
            if (warheads.releaseOnTarget && target.Has)
            {
                // No timer alongside the throw, even one started before the target was picked.
                if (warheads.autoRelease)
                    warheads.autoRelease = runOwnsAutoRelease = false;
                // Keep steering toward a plane or station, but there is nothing on the ground to hit.
                if (!target.Reachable)
                    return;
                double ahead = Vector3d.Dot(target.Position - position, track);
                if (frame % PredictEveryFrames != 0 || ahead > PredictRangeM)
                    return;
                EelooVec impact = warheads.PredictImpactBodyRelative();
                EelooVec targetLocal = EelooFallingObject.ToLocalPoint(body, target.Position);
                EelooVec trackLocal = EelooFallingObject.ToLocalVector(body, track);
                EelooVec upLocal = targetLocal * (1 / Math.Max(targetLocal.Length, 1));
                if (!toss.ShouldRelease(impact, targetLocal, trackLocal, upLocal))
                    return;
                if (warheads.ReleaseWarhead(onlyIfSafe: true))
                    run.NotifyReleasedOnTarget();
                else
                {
                    // Releasing now would destroy the missile with its own warhead.
                    run.Abort("Release held: too slow or low, the missile would be inside the blast. Run aborted.");
                    Finish();
                }
                return;
            }
            if (!runOwnsAutoRelease && !warheads.autoRelease)
            {
                // No on-target release: drop a line of warheads on the auto-release timer.
                runOwnsAutoRelease = true;
                warheads.autoRelease = true;
            }
        }

        private struct RunTarget
        {
            public bool Has;
            public Vector3d Position;
            // Equal for the same target, null for none.
            public object Key;
            // On or near the ground, so a warhead can be thrown at it.
            public bool Reachable;
        }

        // Something is selected as a target, but on another planet or moon, or is one.
        private bool HasTargetElsewhere(CelestialBody body)
        {
            ITargetable t = vessel.targetObject;
            if (t is CelestialBody || (t != null && t.GetVessel() != null && t.GetVessel().mainBody != body))
                return true;
            NavWaypoint nav = NavWaypoint.fetch;
            return nav != null && nav.IsActive && nav.Body != body;
        }

        private RunTarget FindTarget(CelestialBody body)
        {
            // Only things on this planet: a target or waypoint left on a moon would steer the run at the sky,
            // or at the same latitude and longitude here.
            ITargetable t = vessel.targetObject;
            if (t != null && t.GetTransform() != null && !(t is CelestialBody)
                && (t.GetVessel() == null || t.GetVessel().mainBody == body))
            {
                Vector3d at = t.GetTransform().position;
                Vessel other = t.GetVessel();
                bool reachable = other == null || EelooTossTrigger.CanBeHit(other.LandedOrSplashed,
                    body.GetAltitude(at) - TerrainAsl(body, at));
                return new RunTarget { Has = true, Position = at, Key = t, Reachable = reachable };
            }
            NavWaypoint nav = NavWaypoint.fetch;
            if (nav != null && nav.IsActive && nav.Body == body)
            {
                if (waypointKey == null || waypointKey.Item1 != nav.Latitude || waypointKey.Item2 != nav.Longitude)
                    waypointKey = System.Tuple.Create(nav.Latitude, nav.Longitude);
                return new RunTarget
                {
                    Has = true,
                    // A waypoint's altitude is above the terrain, whose height it keeps separately.
                    Position = body.GetWorldSurfacePosition(nav.Latitude, nav.Longitude, nav.Height + nav.Altitude),
                    Key = waypointKey,
                    Reachable = true,
                };
            }
            return new RunTarget { Has = false };
        }

        private static double TerrainAsl(CelestialBody body, Vector3d world)
        {
            double terrain = body.TerrainAltitude(body.GetLatitude(world), body.GetLongitude(world), true);
            return body.ocean ? Math.Max(0, terrain) : terrain;
        }

        // Angle from a to b in degrees, signed about axis: the same measure the tests use.
        private static double SignedAngle(Vector3d a, Vector3d b, Vector3d axis) =>
            EelooVec.SignedAngle(ToVec(a), ToVec(b), ToVec(axis));

        private static EelooVec ToVec(Vector3d v) => new EelooVec(v.x, v.y, v.z);

        private void Finish()
        {
            Post(run.Message);
            if (warheads != null && runOwnsAutoRelease)
                warheads.autoRelease = false;
            runOwnsAutoRelease = false;
            bool done = run.Phase == EelooRunPhase.Done;
            if (done)
                levelOffLeft = LevelOffSeconds;
            else
                Detach();
            // After Detach, which writes "Manual control" over it.
            status = done ? "Complete" : "Aborted";
            RefreshControls();
        }

        private void Detach()
        {
            if (!attached)
                return;
            attached = false;
            runActive = false;
            takeoffActive = false;
            takeoff = null;
            levelOffLeft = 0;
            if (subscribed != null)
            {
                subscribed.OnFlyByWire -= Fly;
                if (sasWasOn && subscribed == vessel)
                    vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                // Hand over at the throttle being flown: without this it jumps to wherever the player's
                // lever was left, which can cut the ramjet the moment they take the controls.
                if (ownThrottle >= 0 && subscribed == vessel && vessel == FlightGlobals.ActiveVessel)
                    FlightInputHandler.state.mainThrottle = ownThrottle;
                subscribed = null;
            }
            status = "Manual control";
            RefreshControls();
        }

        private void RefreshControls()
        {
            Events[nameof(CommenceRun)].active = !attached || takeoff != null;
            Events[nameof(AbortRun)].active = attached && takeoff == null;
        }

        private static void Post(string text)
        {
            if (!string.IsNullOrEmpty(text))
                ScreenMessages.PostScreenMessage(text, 4f, ScreenMessageStyle.UPPER_CENTER);
        }
    }
}

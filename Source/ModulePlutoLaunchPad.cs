using UnityEngine;

namespace ProjectEeloo
{
    // A ground launcher for the Eeloo missile. Attached under the missile's belly in the editor, it tilts
    // the craft to the launch elevation, stands on a tower that reaches the ground, holds the missile
    // still until staged, then lets go and blows itself up once the missile is clear.
    public sealed class ModuleEelooLaunchPad : PartModule, IStageSeparator
    {
        // Physics layer of terrain and the KSC buildings (the stock clamp anchors to the same layer).
        private const int GroundMask = 1 << 15;
        private const float GroundRayM = 200f;
        private const float EditorRefreshSeconds = 0.25f;

        [KSPField] public string railTransform = "Rail";
        [KSPField] public string standTransform = "Stand";
        [KSPField] public string towerTransform = "Tower";
        [KSPField] public string footTransform = "Foot";
        [KSPField] public string railColliderTransform = "RailCollider";

        // Adjustable in the editor, and in flight until the missile is released.
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Launch elevation",
            guiUnits = "°"),
            UI_FloatRange(minValue = 15f, maxValue = 90f, stepIncrement = 5f, scene = UI_Scene.All)]
        public float launchElevation = (float)EelooLaunchGeometry.DefaultElevationDeg;

        // Once released, the pad blows itself up when the missile is this far away; 0 keeps it standing.
        [KSPField] public float selfDestructDistance = 60f;

        [KSPField(isPersistant = true)] public bool released;
        [KSPField(isPersistant = true)] public float towerLength = 4f;
        [KSPField(isPersistant = true)] public uint missileId;
        // Where the cradle and tower head were last put, in the part's frame, so that they load in place.
        [KSPField(isPersistant = true)] public Vector3 standAt = new Vector3(0f, -(float)EelooLaunchGeometry.StandDropM, 0f);
        [KSPField(isPersistant = true)] public Vector3 railAt = Vector3.zero;
        [KSPField(isPersistant = true)] public Quaternion railTurn = Quaternion.identity;

        // Size of the stock explosion shown when the pad blows itself up.
        private const float SelfDestructBang = 0.5f;
        private double sinceRelease;
        // The rail after release: which way it points, where the missile started from the launcher, and how
        // far it holds the missile. Not saved: a launch is over in a second or two.
        private bool guiding;
        // The missile let go, once looked up; found again by its id after a reload.
        private Part launched;
        private readonly EelooFloorLift floorLift = new EelooFloorLift();
        private Vector3 railAxis, startOffset;
        private double railSeconds, clearTravel;

        private Transform rail, stand, tower, foot;
        private readonly System.Collections.Generic.List<Collider> colliders = new System.Collections.Generic.List<Collider>();
        private FixedJoint anchor;
        private float editorTimer;

        public override string GetInfo() =>
            "Ground launcher for Project Eeloo. Attach it under the missile's belly; the craft tilts to the " +
            "launch elevation set here. It holds the missile still until staged, then blows itself up once the " +
            "missile is clear.";

        // Also sizes the tower on load: a launch puts the craft's lowest collider on the ground before
        // OnStart runs, and that should be the foot at its editor length.
        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            FindTransforms();
            if (stand != null)
                stand.localPosition = standAt;
            if (rail != null)
            {
                rail.localPosition = railAt;
                rail.localRotation = railTurn;
            }
            // A craft saved with a runaway tower would load with the missile far up out of sight.
            SetTower((float)EelooLaunchGeometry.LoadedTowerLength(towerLength));
        }

        // Puts the cradle against the missile and the tower head behind it. Worked out from the missile,
        // not from how the part sits: KSP attaches it the other way up from how the model was drawn.
        private void MountOnMissile()
        {
            Part missile = Missile;
            if (missile == null || !IsMissile(missile) || rail == null || stand == null)
                return;
            Vector3 nose = missile.transform.up, belly = missile.transform.forward;
            Vector3 centre = missile.transform.position;
            EelooVec offset = ToVec(part.transform.position - centre);
            Vector3 side = ToVector3(EelooLaunchGeometry.CradleSide(ToVec(nose), ToVec(belly), offset));
            rail.position = centre + ToVector3(EelooLaunchGeometry.CradleOrigin(ToVec(nose), ToVec(belly), offset));
            // The model's cradle opens toward its own +y: that goes toward the missile.
            rail.rotation = Quaternion.LookRotation(nose, -side);
            stand.position = rail.position + side * (float)EelooLaunchGeometry.StandDropM;
            railAt = rail.localPosition;
            railTurn = rail.localRotation;
            standAt = stand.localPosition;
        }

        private void FindTransforms()
        {
            rail = part.FindModelTransform(railTransform);
            stand = part.FindModelTransform(standTransform);
            tower = part.FindModelTransform(towerTransform);
            foot = part.FindModelTransform(footTransform);
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            FindTransforms();

            if (HighLogic.LoadedSceneIsEditor)
            {
                Fields[nameof(launchElevation)].uiControlEditor.onFieldChanged = (field, old) => TiltCraft();
                GameEvents.onEditorPartEvent.Add(OnEditorPartEvent);
            }
            else if (HighLogic.LoadedSceneIsFlight)
            {
                Fields[nameof(launchElevation)].uiControlFlight.onFieldChanged = (field, old) => TiltOnPad();
                // Once let go there is nothing left to aim.
                Fields[nameof(launchElevation)].guiActive = !released;
                // The cradle's collider is only for clicking it in the editor.
                Transform railCollider = part.FindModelTransform(railColliderTransform);
                if (railCollider != null)
                    foreach (Collider c in railCollider.GetComponents<Collider>())
                        c.enabled = false;
                if (!released)
                    part.PermanentGroundContact = true;
            }
            SetTower(towerLength);
        }

        private void OnDestroy()
        {
            GameEvents.onEditorPartEvent.Remove(OnEditorPartEvent);
            if (anchor != null)
                Destroy(anchor);
        }

        private void OnEditorPartEvent(ConstructionEventType type, Part p)
        {
            // Either way round: the launcher onto the missile, or the missile onto a launcher placed first.
            if ((p == part || p.parent == part) && type == ConstructionEventType.PartAttached)
                TiltCraft();
        }

        // The part this pad launches: whatever it is attached to or, when the pad was placed first, the
        // missile attached to it.
        private Part Missile => part.parent != null ? part.parent : part.children.Find(IsMissile);

        private static readonly System.Predicate<Part> IsMissile =
            p => p.FindModuleImplementing<ModuleEelooReactor>() != null;

        [KSPEvent(guiActiveEditor = true, guiName = "Tilt craft to launch elevation")]
        public void TiltCraftEvent() => TiltCraft();

        // The turn about the missile that puts its nose at launchElevation with this pad underneath, for the
        // given world up.
        private Quaternion ElevationTurn(Part missile, Vector3 up)
        {
            Vector3 nose = missile.transform.up;
            // The side the cradle is on goes underneath: the belly itself when the launcher is near it.
            Vector3 belly = ToVector3(EelooLaunchGeometry.CradleSide(ToVec(nose), ToVec(missile.transform.forward),
                ToVec(part.transform.position - missile.transform.position)));

            EelooVec heading = EelooLaunchGeometry.Heading(ToVec(nose), ToVec(belly), ToVec(up));
            EelooLaunchGeometry.TargetAxes(launchElevation, heading, ToVec(up), out EelooVec wantNose, out EelooVec wantBelly);
            return Quaternion.LookRotation(ToVector3(wantBelly), ToVector3(wantNose))
                * Quaternion.Inverse(Quaternion.LookRotation(belly, nose));
        }

        // Flight, before release: turns the whole craft on the pad to the new launch elevation, keeps the
        // missile where it was, then puts the craft back at its usual height above the ground. The pad's
        // tower is measured again and the craft anchored afresh on the next physics step.
        private void TiltOnPad()
        {
            Part missile = Missile;
            if (!HighLogic.LoadedSceneIsFlight || released || vessel == null || vessel.packed || missile == null
                || !(vessel.Landed || vessel.situation == Vessel.Situations.PRELAUNCH))
                return;
            try
            {
                Vector3 up = Up();
                Vector3 pivot = missile.transform.position;
                Quaternion turn = ElevationTurn(missile, up);
                // Destroy waits for the end of the frame: the old anchor must not hold the craft meanwhile.
                if (anchor != null)
                {
                    DestroyImmediate(anchor);
                    anchor = null;
                }
                vessel.SetRotation(turn * vessel.transform.rotation);
                vessel.SetPosition((Vector3d)vessel.transform.position + (Vector3d)(pivot - missile.transform.position));
                Physics.SyncTransforms();

                float shift = (float)EelooLaunchGeometry.GroundFitShiftM(LowestAboveGround(up, missile.transform.position));
                if (shift != 0)
                {
                    vessel.SetPosition((Vector3d)vessel.transform.position + (Vector3d)(up * shift));
                    Physics.SyncTransforms();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[ProjectPluto] Could not re-aim the launcher: " + e.Message);
            }
        }

        // How far the craft's lowest collider (the launcher's own tower and foot left out) is above the
        // ground under the missile, along up. NaN when there is no ground to measure against.
        private float LowestAboveGround(Vector3 up, Vector3 pivot)
        {
            const float RayStartM = 50f;
            if (!Physics.Raycast(pivot + up * RayStartM, -up, out RaycastHit hit, RayStartM + GroundRayM, GroundMask))
                return float.NaN;
            float groundHeight = RayStartM - hit.distance;
            float lowest = float.PositiveInfinity;
            foreach (Part p in vessel.parts)
            {
                if (p == null || p.FindModuleImplementing<ModuleEelooLaunchPad>() != null
                    || p.FindModuleImplementing<LaunchClamp>() != null)
                    continue;
                p.GetComponentsInChildren(false, colliders);
                foreach (Collider c in colliders)
                {
                    if (!c.enabled || c.isTrigger)
                        continue;
                    Bounds b = c.bounds;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y,
                            (i & 4) == 0 ? b.min.z : b.max.z);
                        lowest = Mathf.Min(lowest, Vector3.Dot(corner - pivot, up));
                    }
                }
            }
            return float.IsInfinity(lowest) ? float.NaN : lowest - groundHeight;
        }

        // Turns the whole craft about the missile so its nose is at launchElevation with this pad underneath.
        private void TiltCraft()
        {
            Part missile = Missile;
            Part root = EditorLogic.RootPart;
            if (missile == null || root == null)
                return;

            Quaternion turn = ElevationTurn(missile, Vector3.up);
            Vector3 pivot = missile.transform.position;
            root.transform.position = pivot + turn * (root.transform.position - pivot);
            root.transform.rotation = turn * root.transform.rotation;
            floorLift.Reset();
            editorTimer = 0;
            if (EditorLogic.fetch != null && EditorLogic.fetch.ship != null)
                GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        // IStageSeparator: the pad stages like a launch clamp.
        public int GetStageIndex(int fallback) => part.inverseStage;

        public override bool IsStageable() => !released;

        public override void OnActive()
        {
            if (HighLogic.LoadedSceneIsFlight)
                Release();
        }

        [KSPAction("Release missile")]
        public void ReleaseAction(KSPActionParam param) => Release();

        // Lets the missile go. The pad keeps its ground anchor and blows itself up once the missile is clear.
        public void Release()
        {
            if (released)
                return;
            released = true;
            Fields[nameof(launchElevation)].guiActive = false;
            Part missile = Missile;
            missileId = missile != null ? missile.flightID : 0;
            launched = missile;
            sinceRelease = 0;
            StartRail(missile);
            EelooAudio.Play(part, EelooAudio.Cue.LauncherRelease);
            if (part.parent != null)
                part.decouple(0f);
            else
            {
                // The pad is the craft's root: detach every child instead.
                for (int i = part.children.Count - 1; i >= 0; i--)
                    part.children[i].decouple(0f);
            }
            part.stackIcon.SetIconColor(XKCDColors.SlateGrey);
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null)
                return;
            // A joint to the world must not survive packing: floating-origin shifts would drag it.
            if (vessel.packed)
            {
                if (anchor != null)
                    Destroy(anchor);
                return;
            }
            if (anchor == null && part.Rigidbody != null)
            {
                MeasureTower();
                anchor = part.gameObject.AddComponent<FixedJoint>();
                anchor.breakForce = float.PositiveInfinity;
                anchor.breakTorque = float.PositiveInfinity;
                part.PermanentGroundContact = true;
            }
            if (released)
            {
                GuideMissile();
                CheckSelfDestruct();
            }
        }

        private void StartRail(Part missile)
        {
            guiding = missile != null && IsMissile(missile) && rail != null;
            if (!guiding)
                return;
            railAxis = missile.transform.up;
            startOffset = missile.transform.position - part.transform.position;
            railSeconds = 0;
            clearTravel = EelooRailGuide.ClearTravelM(Vector3.Dot(rail.position - missile.transform.position, railAxis));
        }

        // The missile let go; null once it is gone or out of loading range.
        private Part Launched()
        {
            if (launched == null && missileId != 0)
                launched = FlightGlobals.FindPartByID(missileId);
            return launched;
        }

        // Carries the missile's weight across the rail until its tail is past the cradle.
        private void GuideMissile()
        {
            if (!guiding)
                return;
            Part missile = Launched();
            if (missile == null || missile.State == PartStates.DEAD || missile.vessel == null)
            {
                guiding = false;
                return;
            }
            railSeconds += TimeWarp.fixedDeltaTime;
            // A new craft can sit out its first step before physics takes it: wait rather than let go.
            if (missile.vessel.packed)
                return;
            // Measured from the launcher, so that the game moving its origin does not count.
            double travel = Vector3.Dot(missile.transform.position - part.transform.position - startOffset, railAxis);
            if (!EelooRailGuide.Holds(railSeconds, travel, clearTravel))
            {
                guiding = false;
                return;
            }
            Vector3 gravity = FlightGlobals.getGeeForceAtPosition(missile.transform.position);
            Vector3 support = ToVector3(EelooRailGuide.Support(ToVec(gravity), ToVec(railAxis)));
            foreach (Part p in missile.vessel.parts)
                if (p.rb != null)
                    p.rb.AddForce(support, ForceMode.Acceleration);
        }

        private void CheckSelfDestruct()
        {
            // A distance of 0 keeps the launcher standing: nothing to watch for.
            if (selfDestructDistance <= 0)
                return;
            sinceRelease += TimeWarp.fixedDeltaTime;
            Part missile = Launched();
            bool found = missile != null && missile.State != PartStates.DEAD;
            double distance = found ? (missile.transform.position - part.transform.position).magnitude : 0;
            if (!EelooPadRule.SelfDestructs(sinceRelease, found, distance, selfDestructDistance))
                return;
            // A launcher placed first in the editor still holds the camera and controls: pass them on.
            if (found && vessel == FlightGlobals.ActiveVessel && missile.vessel != null && missile.vessel != vessel)
                FlightGlobals.ForceSetActiveVessel(missile.vessel);
            part.explosionPotential = SelfDestructBang;
            part.explode();
        }

        // Stretches the tower down to the ground found under the stand.
        private void MeasureTower()
        {
            if (stand == null)
                return;
            MountOnMissile();
            OrientStand(Up());
            if (Physics.Raycast(stand.position, -Up(), out RaycastHit hit, GroundRayM, GroundMask))
                SetTower((float)EelooLaunchGeometry.FlightTowerLength(hit.distance));
        }

        public void LateUpdate()
        {
            // Once let go, the launcher keeps the shape it had.
            if (!released)
                MountOnMissile();
            if (stand == null)
                return;
            if (HighLogic.LoadedSceneIsFlight)
            {
                // The tower stays upright under the missile; after release it does not move.
                if (!released && vessel != null && !vessel.packed)
                    OrientStand(Up());
                return;
            }
            if (HighLogic.LoadedSceneIsEditor)
            {
                OrientStand(Vector3.up);
                editorTimer -= Time.deltaTime;
                if (editorTimer <= 0)
                {
                    editorTimer = EditorRefreshSeconds;
                    FitTowerInEditor();
                }
            }
        }

        // Editor: the foot hangs below the craft's lowest point, so the launch puts the foot on the ground.
        private void FitTowerInEditor()
        {
            ShipConstruct ship = EditorLogic.fetch != null ? EditorLogic.fetch.ship : null;
            if (ship == null || !ship.Contains(part))
                return;
            float lowest = float.PositiveInfinity;
            foreach (Part p in ship.parts)
            {
                if (p == null || p.FindModuleImplementing<ModuleEelooLaunchPad>() != null)
                    continue;
                p.GetComponentsInChildren(false, colliders);
                foreach (Collider c in colliders)
                {
                    if (!c.enabled || c.isTrigger)
                        continue;
                    // Child parts hang under their parent in the editor, so searching the missile also
                    // turns up this launcher's tower and foot. Stock launch clamps are left out too: they
                    // reach down to the floor wherever the craft is.
                    Part owner = c.GetComponentInParent<Part>();
                    bool ignored = owner != null && (owner.FindModuleImplementing<ModuleEelooLaunchPad>() != null
                        || owner.FindModuleImplementing<LaunchClamp>() != null);
                    lowest = (float)EelooLaunchGeometry.LowestPoint(lowest, c.bounds.min.y, ignored);
                }
            }
            if (float.IsInfinity(lowest))
                return;
            SetTower((float)EelooLaunchGeometry.EditorTowerLength(stand.position.y, lowest));
            LiftOffFloor();
        }

        // Editor: raises the whole craft when the launcher's base has gone under the hangar floor. Not while
        // the mouse button is down or a loose part is on the cursor, which would fight the player. (The game's
        // selected part alone does not say that: it can still name a part already placed.)
        private void LiftOffFloor()
        {
            Part root = EditorLogic.RootPart;
            Part held = EditorLogic.SelectedPart;
            if (root == null || Input.GetMouseButton(0) || (held != null && !EditorLogic.fetch.ship.Contains(held)))
                return;
            float lift = (float)floorLift.Update(
                stand.position.y - towerLength - EelooLaunchGeometry.FootThicknessM);
            if (lift <= 0)
                return;
            root.transform.position += Vector3.up * lift;
            // The next fit reads the colliders: with their old places it would lift the craft again.
            Physics.SyncTransforms();
        }

        private void OrientStand(Vector3 worldUp)
        {
            Part missile = Missile;
            Vector3 forward = Vector3.ProjectOnPlane(missile != null ? missile.transform.up : part.transform.forward, worldUp);
            if (forward.sqrMagnitude < 1e-6f)
                forward = Vector3.ProjectOnPlane(part.transform.forward, worldUp);
            if (forward.sqrMagnitude < 1e-6f)
                forward = Vector3.ProjectOnPlane(part.transform.right, worldUp);
            stand.rotation = Quaternion.LookRotation(forward, worldUp);
        }

        private void SetTower(float length)
        {
            towerLength = length;
            if (tower != null)
                tower.localScale = new Vector3(1f, length, 1f);
            if (foot != null)
                foot.localPosition = new Vector3(0f, -length, 0f);
        }

        private Vector3 Up() => (part.transform.position - vessel.mainBody.position).normalized;

        private static EelooVec ToVec(Vector3 v) => new EelooVec(v.x, v.y, v.z);
        private static Vector3 ToVector3(EelooVec v) => new Vector3((float)v.X, (float)v.Y, (float)v.Z);
    }
}

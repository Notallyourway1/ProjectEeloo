using System.Collections.Generic;
using UnityEngine;

namespace ProjectEeloo
{
    // The three strap-on boosters are part of the missile. When their solid fuel runs out they are
    // hidden, thrown off as visual debris, and their mass and drag are removed.
    public sealed class ModuleEelooBoosters : PartModule, IPartMassModifier, IMultipleDragCube
    {
        private const string BoostedCube = "Boosted";
        private const string CleanCube = "Clean";

        [KSPField] public string boostEngineID = "Boost";
        [KSPField] public string boosterTransforms = "Booster1,Booster2,Booster3";
        [KSPField] public float boosterDryMass = 3f;
        [KSPField] public float debrisPush = 8f;
        [KSPField] public float debrisLifetime = 60f;

        [KSPField(isPersistant = true)] public bool boostersJettisoned;

        // BDArmory (optional): the team the missile is put on, and the one the player last chose for it.
        [KSPField] public string bdaTeam = "B";
        [KSPField(isPersistant = true)] public string bdaChosenTeam = "";
        // How often a missile still on a craft with its own weapon manager looks again.
        private const float BdaCheckSeconds = 1f;
        private PartModule weaponManager;
        private bool weaponManagerTried;
        private bool teamApplied;
        private float bdaCheckTimer;

        private ModuleEnginesFX boostEngine;
        private readonly List<Transform> boosters = new List<Transform>();

        public bool BoostEngineIgnited => boostEngine != null && boostEngine.EngineIgnited && !boostersJettisoned;

        public override string GetInfo() =>
            $"Three integrated solid boosters ({boosterDryMass:0.#} t empty).\n" +
            "They detach by themselves when their fuel runs out.";

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            FindParts();
            if (boostersJettisoned)
                ApplyJettisonedState();
            else
            {
                // Defensive: KSP hides and shows the booster meshes through AssumeDragCubePosition while it
                // measures the drag cubes, and "Clean" (boosters hidden) is the last one. A missile that has not
                // shed its boosters shows them for certain, whatever state that left them in.
                foreach (Transform t in boosters)
                    t.gameObject.SetActive(true);
                SetDragCube(BoostedCube);
            }
        }

        private void SetDragCube(string active)
        {
            if (part.DragCubes == null || part.DragCubes.Cubes.Count < 2)
                return;
            part.DragCubes.SetCubeWeight(BoostedCube, active == BoostedCube ? 1f : 0f);
            part.DragCubes.SetCubeWeight(CleanCube, active == CleanCube ? 1f : 0f);
            part.DragCubes.ForceUpdate(true, true);
        }

        private void FindParts()
        {
            boosters.Clear();
            foreach (string name in boosterTransforms.Split(','))
            {
                Transform t = part.FindModelTransform(name.Trim());
                if (t != null)
                    boosters.Add(t);
            }
            boostEngine = null;
            foreach (ModuleEnginesFX engine in part.FindModulesImplementing<ModuleEnginesFX>())
            {
                if (engine.engineID == boostEngineID)
                    boostEngine = engine;
            }
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null || vessel.packed)
                return;

            if (!weaponManagerTried)
                TryWeaponManager();

            if (boostersJettisoned || boostEngine == null)
                return;

            if (boostEngine.EngineIgnited && (boostEngine.flameout || SolidFuelLeft() <= 0.01))
                Jettison(true);
        }

        // With BDArmory installed, gives a launched missile its weapon manager, which BDArmory needs before
        // its guard mode, turrets and missiles will target a craft. See EelooBdaLink for when.
        private void TryWeaponManager()
        {
            if (!EelooBda.Installed)
            {
                weaponManagerTried = true;
                return;
            }
            bdaCheckTimer -= TimeWarp.fixedDeltaTime;
            if (bdaCheckTimer > 0)
                return;
            bdaCheckTimer = BdaCheckSeconds;

            // Looked at before launch too: a carried missile usually lights its boosters only once it has
            // already left the carrier, and by then its side must be known.
            PartModule carrier = EelooBda.ManagerOn(vessel);
            if (carrier != null)
                bdaChosenTeam = EelooBdaLink.Remember(bdaChosenTeam, EelooBda.TeamOf(carrier));
            if (!EelooBdaLink.ShouldAttach(true, BoostEngineIgnited, boostersJettisoned, carrier != null,
                    weaponManagerTried))
                return;
            weaponManagerTried = true;
            weaponManager = EelooBda.Attach(part);
            if (weaponManager != null)
                StartCoroutine(ApplyTeam());
        }

        // The weapon manager reads its own team when it starts, a frame after it is added: set ours after.
        private System.Collections.IEnumerator ApplyTeam()
        {
            yield return null;
            yield return null;
            if (weaponManager != null)
                teamApplied = EelooBda.SetTeam(weaponManager, EelooBdaLink.Team(bdaChosenTeam, bdaTeam));
        }

        // The weapon manager is not part of the missile's config, so what it saves is not loaded again:
        // remember the team here. (The fields are already written when this runs, so write the node.)
        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            if (!teamApplied || weaponManager == null)
                return;
            string team = EelooBda.TeamOf(weaponManager);
            if (string.IsNullOrEmpty(team))
                return;
            bdaChosenTeam = team;
            node.SetValue(nameof(bdaChosenTeam), team, true);
        }

        private PartResource solidFuel;

        private double SolidFuelLeft()
        {
            if (solidFuel == null)
                solidFuel = part.Resources["SolidFuel"];
            return solidFuel != null ? solidFuel.amount : 0;
        }

        [KSPEvent(guiActive = true, guiName = "Jettison boosters", groupName = EelooReadout.Group,
            groupDisplayName = EelooReadout.GroupTitle)]
        public void JettisonBoosters()
        {
            if (HighLogic.LoadedSceneIsFlight && !boostersJettisoned)
                Jettison(true);
        }

        [KSPAction("Jettison boosters")]
        public void JettisonAction(KSPActionParam param) => JettisonBoosters();

        private void Jettison(bool spawnDebris)
        {
            boostersJettisoned = true;
            if (spawnDebris && vessel != null)
            {
                SpawnDebris();
                KeepSmoke();
                EelooAudio.Play(part, EelooAudio.Cue.BoosterJettison);
            }

            if (boostEngine != null)
            {
                // The config forbids shutting the boosters down by hand; allow it for the jettison.
                boostEngine.allowShutdown = true;
                boostEngine.Shutdown();
                boostEngine.allowShutdown = false;
            }
            PartResource fuel = part.Resources["SolidFuel"];
            if (fuel != null)
                fuel.amount = 0;

            ApplyJettisonedState();
            GameEvents.onVesselWasModified.Fire(vessel);
            // No part left the vessel, but its shape did change. Mods that outline the vessel (Firefly's
            // airflow effects) rebuild only on this event, and otherwise keep drawing the hidden boosters.
            GameEvents.onVesselPartCountChanged.Fire(vessel);
            part.FindModuleImplementing<ModuleEelooReactor>()?.OnBoostersGone();
        }

        // The launch smoke trail hangs from one of the boosters, so hiding them wiped the whole trail from the
        // sky at once. Its emitter moves to the missile, where it stops with the engine and fades as usual.
        private void KeepSmoke()
        {
            foreach (Transform booster in boosters)
            {
                foreach (ParticleSystem smoke in booster.GetComponentsInChildren<ParticleSystem>(true))
                {
                    // Only particles left behind in the world: others would ride along with the missile.
                    if (smoke.main.simulationSpace != ParticleSystemSimulationSpace.Local)
                        smoke.transform.SetParent(part.transform, true);
                }
            }
        }

        private void ApplyJettisonedState()
        {
            foreach (Transform t in boosters)
                t.gameObject.SetActive(false);
            if (boostEngine != null)
            {
                boostEngine.Events["Activate"].active = false;
                boostEngine.Events["Shutdown"].active = false;
                boostEngine.stagingEnabled = false;
                // Here, not only at the jettison: after a reload an action group could relight the empty engine.
                boostEngine.allowRestart = false;
            }
            Events[nameof(JettisonBoosters)].active = false;
            SetDragCube(CleanCube);
            part.UpdateMass();
        }

        private void SpawnDebris()
        {
            CelestialBody body = vessel.mainBody;
            Vector3 surfaceVelocity = vessel.srf_velocity;
            foreach (Transform booster in boosters)
            {
                GameObject copy = Instantiate(booster.gameObject, booster.position, booster.rotation);
                foreach (Collider c in copy.GetComponentsInChildren<Collider>(true))
                {
                    // Destroy waits for the end of the frame; a physics step must not meet it first.
                    c.enabled = false;
                    Destroy(c);
                }
                // Debris must not keep the booster's flame and smoke.
                foreach (Transform child in copy.GetComponentsInChildren<Transform>(true))
                {
                    if (child != copy.transform && child.name == "boostThrust")
                        Destroy(child.gameObject);
                }
                foreach (KSPParticleEmitter emitter in copy.GetComponentsInChildren<KSPParticleEmitter>(true))
                    Destroy(emitter.gameObject);
                foreach (ParticleSystem system in copy.GetComponentsInChildren<ParticleSystem>(true))
                    Destroy(system.gameObject);
                copy.SetActive(true);
                Vector3 outward = Vector3.ProjectOnPlane(booster.position - part.transform.position, part.transform.up);
                Vector3 push = outward.normalized * debrisPush - part.transform.up * (debrisPush * 0.5f);
                EelooFallingObject falling = EelooFallingObject.Attach(copy, body, booster.position, surfaceVelocity + push);
                falling.DragPerM = 2e-4;
                falling.MaxLifetime = debrisLifetime;
            }
        }

        // Mass: the part config includes the empty boosters; remove them once gone.
        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit) =>
            boostersJettisoned ? -boosterDryMass : 0f;

        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.CONSTANTLY;

        // Two drag cubes: with and without the boosters.
        public string[] GetDragCubeNames() => new[] { BoostedCube, CleanCube };

        public void AssumeDragCubePosition(string name)
        {
            if (boosters.Count == 0)
                FindParts();
            bool show = name == BoostedCube;
            foreach (Transform t in boosters)
                t.gameObject.SetActive(show);
        }

        public bool UsesProceduralDragCubes() => false;

        public bool IsMultipleCubesActive => true;
    }
}

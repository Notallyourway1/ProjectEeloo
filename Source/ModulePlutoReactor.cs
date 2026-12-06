using System;
using UnityEngine;

namespace ProjectEeloo
{
    // The Tory reactor: warms up during the boost, powers the ramjet, irradiates kerbals nearby,
    // SCRAMs when it loses its cooling air, and breaches if the missile is destroyed while hot.
    public sealed class ModuleEelooReactor : PartModule
    {
        private const string SaveKey = "reactorSave";
        private const double RadiationIntervalSeconds = 0.1;
        // Display names, cached so the state readout allocates nothing per frame.
        private static readonly string[] StateNames = System.Enum.GetNames(typeof(EelooReactorState));
        private double radiationTimer;
        private EelooReactorState shownState = (EelooReactorState)(-1);

        [KSPField] public string ramjetEngineID = "Ramjet";
        [KSPField] public float electricRate = 5f;
        [KSPField] public float thrustMultiplier = (float)EelooConstants.ThrustMultiplier;
        // The ramjet's sound and exhaust, driven here from the thrust it really makes. (The engine's own
        // running effect follows the throttle lever, so it roared on with the reactor off.)
        [KSPField] public string ramjetEffectName = "ramjetRunning";
        // The optional Waterfall plume (EelooWaterfall.cfg) gets the same level through this controller of
        // that module. Without Waterfall there is no such module and nothing is sent.
        [KSPField] public string plumeModuleID = "plutoRamjetFX";
        [KSPField] public string plumeController = "throttle";

        // Two readout rows (see EelooReadout): reactor state, power and core temperature; ramjet thrust,
        // exhaust temperature, cooling air and inlet state.
        [KSPField(guiActive = true, guiName = "Reactor", groupName = EelooReadout.Group,
            groupDisplayName = EelooReadout.GroupTitle)]
        public string stateText = "Cold";
        [KSPField(guiActive = true, guiName = "Ramjet", groupName = EelooReadout.Group,
            groupDisplayName = EelooReadout.GroupTitle)]
        public string ramjetText = "Off";

        private float powerMW;
        private float coreTempC;
        private float airflow;
        private float exhaustTempC;
        private float thrustKN;
        private double readoutTimer;
        private float ramjetLevel;
        private EelooPlumeLink plume;

        private const string NozzleGlowTransform = "NozzleGlow";
        // Seconds for the nozzle to heat up or cool down visibly.
        private const float GlowTimeConstant = 3f;

        private ModuleEnginesFX ramjet;
        private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
        private static readonly int EmissiveTextureId = Shader.PropertyToID("_Emissive");
        private const double IdealGasConstant = 8.314462618; // J/(mol·K)

        private Material nozzleGlow;
        private Color lastGlow = Color.clear;
        private float ramjetIsp;
        private EelooExhaustTrail trail;
        private readonly EelooInlet inlet = new EelooInlet();
        // Saved so that reloading does not quietly restart an unstarted inlet.
        [KSPField(isPersistant = true)] public bool inletUnstarted;
        private float glowTempC = (float)EelooConstants.AmbientC;
        private ModuleEelooBoosters boosters;
        private bool breachHandled;

        public EelooReactorModel Model { get; private set; } = new EelooReactorModel();
        public bool IsRunning => Model.State == EelooReactorState.Running;

        public override string GetInfo() =>
            $"Unshielded nuclear reactor, {EelooConstants.ReactorMaxMW:0} MW (Tory design power).\n" +
            $"Warms up in {EelooConstants.WarmupSeconds:0} s from booster ignition.\n" +
            "Heats rammed air for thrust (ideal ramjet: no fuel, no thrust at rest,\n" +
            "stops near Mach 4.8 at sea level, where ram heating reaches core temperature).\n" +
            "Needs that air for cooling; SCRAMs if it overheats.\n" +
            "Doses kerbals nearby with radiation.";

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            if (node.HasValue(SaveKey))
                Model = EelooReactorModel.Load(node.GetValue(SaveKey));
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            node.SetValue(SaveKey, Model.Save(), true);
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            boosters = part.FindModuleImplementing<ModuleEelooBoosters>();
            inlet.Restore(!inletUnstarted);
            foreach (ModuleEnginesFX engine in part.FindModulesImplementing<ModuleEnginesFX>())
            {
                if (engine.engineID == ramjetEngineID)
                    ramjet = engine;
            }
            Transform nozzle = part.FindModelTransform(NozzleGlowTransform);
            Renderer nozzleRenderer = nozzle != null ? nozzle.GetComponent<Renderer>() : null;
            if (nozzleRenderer != null)
            {
                nozzleGlow = nozzleRenderer.material;
                // Make sure the emissive map does not mask the glow out.
                if (nozzleGlow.HasProperty(EmissiveTextureId))
                    nozzleGlow.SetTexture(EmissiveTextureId, Texture2D.whiteTexture);
                nozzleGlow.SetColor(EmissiveColorId, Color.black);
            }
            if (ramjet != null)
                ramjetIsp = ramjet.atmosphereCurve.Evaluate(0f);
            if (HighLogic.LoadedSceneIsFlight)
            {
                // Part.Die fires this; OnJustAboutToBeDestroyed would also fire on quickload, revert and
                // scene changes, breaching a hot reactor that never crashed.
                GameEvents.onPartWillDie.Add(OnPartWillDie);
                plume = EelooWaterfall.Find(part, plumeModuleID, plumeController);
                ApplyThrust(0);
                RefreshControls();
            }
        }

        public void OnDestroy()
        {
            trail?.Release();
            if (nozzleGlow != null)
                Destroy(nozzleGlow);
            GameEvents.onPartWillDie.Remove(OnPartWillDie);
        }

        // Called by the booster module at burnout: the ramjet takes over.
        public void OnBoostersGone()
        {
            Model.Start();
            if (ramjet != null && !ramjet.EngineIgnited)
                ramjet.Activate();
            RefreshControls();
        }

        public void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || vessel == null)
                return;
            if (vessel.packed)
            {
                // On-rails time warp: no thrust, so no engine sound left hanging at its last level.
                SetRamjetLevel(0);
                Model.CoolOnRails(TimeWarp.fixedDeltaTime);
                coreTempC = (float)Model.CoreTempC;
                if (!Model.IsPowered)
                    stateText = EelooReadout.Reactor(StateNames[(int)Model.State], false, 0, coreTempC);
                return;
            }

            if (Model.State == EelooReactorState.Cold && boosters != null && boosters.BoostEngineIgnited)
                Model.Start();

            double dt = TimeWarp.fixedDeltaTime;
            // Inlet overspeed: an unstarted scoop captures only a fraction of its air.
            switch (inlet.Update(dt, vessel.mach))
            {
                case EelooInlet.Change.Unstarted:
                    EelooAudio.Play(part, EelooAudio.Cue.InletUnstart);
                    ScreenMessages.PostScreenMessage(
                        $"Inlet unstart above Mach {EelooConstants.UnstartMach:0.0}: thrust and cooling lost. " +
                        $"Slow below Mach {EelooConstants.RestartMach:0.0} to restart.", 6f, ScreenMessageStyle.UPPER_CENTER);
                    break;
                case EelooInlet.Change.Restarted:
                    ScreenMessages.PostScreenMessage("Inlet restarted.", 3f, ScreenMessageStyle.UPPER_CENTER);
                    break;
            }
            inletUnstarted = !inlet.Started;
            double area = EelooConstants.IntakeAreaM2 * inlet.CaptureFactor;

            // How much heat the rammed air can carry away decides cooling; the same physics gives thrust.
            CelestialBody body = vessel.mainBody;
            double gamma = body.atmosphereAdiabaticIndex > 1 ? body.atmosphereAdiabaticIndex : EelooRamjet.Gamma;
            double gasConstant = body.atmosphereMolarMass > 0
                ? IdealGasConstant / body.atmosphereMolarMass
                : EelooRamjet.GasConstant;
            EelooRamjet.Result air = EelooRamjet.Intake(vessel.atmDensity, vessel.srfSpeed,
                vessel.atmosphericTemperature, area, gamma, gasConstant);
            double flow = air.CoolingFraction;
            double demand = EelooReactorModel.Demand(Model.State, boosters != null && !boosters.boostersJettisoned,
                vessel.ctrlState.mainThrottle, flow);
            EelooReactorState before = Model.State;
            Model.Update(dt, demand, flow);

            if (before == EelooReactorState.Running && Model.State == EelooReactorState.Scrammed)
            {
                ScreenMessages.PostScreenMessage("Reactor SCRAM: core overheated (not enough cooling air).",
                    5f, ScreenMessageStyle.UPPER_CENTER);
                EelooAudio.Play(part, EelooAudio.Cue.ScramAlarm);
            }
            if (before != Model.State)
                RefreshControls();

            EelooRamjet.Heat(ref air, Model.PowerMW * 1e6);
            double thrustN = air.ThrustN * Math.Max(0, thrustMultiplier);
            ApplyThrust(thrustN);
            bool pushing = ramjet != null && ramjet.EngineIgnited && !ramjet.flameout;
            // The readout shows what the engine delivers, not what the air could give a shut-down one.
            thrustKN = pushing ? (float)(thrustN / 1000) : 0f;
            SetRamjetLevel(pushing ? (float)EelooSoundModel.RamjetLevel(air.ThrustN, 1) : 0f);
            // No exhaust, no trail: a shut-down engine leaves none even while air still heats in the reactor.
            RecordTrail(pushing ? air.ThrustN : 0);
            double heatKW = EelooReactorModel.StructureHeatKW(Model.PowerMW, Model.CoreTempC);
            if (heatKW > 0 && Model.State != EelooReactorState.Breached)
                part.AddThermalFlux(heatKW);
            exhaustTempC = (float)(air.ExitTempK - 273.15);
            if (Model.IsPowered)
            {
                part.RequestResource(PartResourceLibrary.ElectricityHashcode, -electricRate * dt);
                // Dose is integrated at 10 Hz: the total does not need physics-rate updates.
                radiationTimer += dt;
                if (radiationTimer >= RadiationIntervalSeconds)
                {
                    EelooRadiationScenario.Instance?.IrradiateFrom(vessel.mainBody, part.transform.position,
                        Model.PowerMW, radiationTimer, vessel);
                    radiationTimer = 0;
                }
            }

            powerMW = (float)Model.PowerMW;
            coreTempC = (float)Model.CoreTempC;
            airflow = (float)flow;
            readoutTimer -= dt;
            if (readoutTimer <= 0 || Model.State != shownState)
            {
                readoutTimer = EelooReadout.RefreshSeconds;
                shownState = Model.State;
                stateText = EelooReadout.Reactor(StateNames[(int)shownState], Model.IsPowered, powerMW, coreTempC);
                ramjetText = EelooReadout.Ramjet(Model.IsPowered, thrustKN, exhaustTempC, airflow, inlet.Started);
            }
        }

        // The nozzle glows with the exhaust temperature while the ramjet runs, and cools when it stops.
        public void Update()
        {
            if (nozzleGlow == null || !HighLogic.LoadedSceneIsFlight)
                return;
            bool running = ramjet != null && ramjet.EngineIgnited && ramjet.finalThrust > 0.1f;
            float target = running ? exhaustTempC : (float)EelooConstants.AmbientC;
            glowTempC += (target - glowTempC) * (1f - Mathf.Exp(-Time.deltaTime / GlowTimeConstant));
            EelooGlow.ColorForTemp(glowTempC, out double r, out double g, out double b);
            var colour = new Color((float)r, (float)g, (float)b, 1f);
            // Skip the material update when the change cannot be seen.
            if (Mathf.Abs(colour.r - lastGlow.r) + Mathf.Abs(colour.g - lastGlow.g) < 0.004f)
                return;
            lastGlow = colour;
            nozzleGlow.SetColor(EmissiveColorId, colour);
        }

        // While the ramjet is pushing, fission fragments in the exhaust leave a radioactive trail.
        private void RecordTrail(double thrustN)
        {
            if (!Model.IsPowered || thrustN <= 0 || ramjet == null || ramjet.thrustTransforms.Count == 0)
                return;
            double now = Planetarium.GetUniversalTime();
            if (trail == null || trail.Body != vessel.mainBody || now - trail.LastRecord > EelooExhaustTrail.GapSeconds)
            {
                trail?.Release();
                trail = EelooExhaustTrail.Create(vessel.mainBody, vessel);
            }
            trail.Record(ramjet.thrustTransforms[0].position, Model.PowerMW, now);
        }

        private void SetRamjetLevel(float level)
        {
            // Checked every frame, not only on change: Waterfall sets itself up after this module starts
            // and can rebuild its controllers later.
            if (plume != null)
            {
                EelooPlumeLink.Outcome outcome = plume.Push(level);
                if (outcome == EelooPlumeLink.Outcome.GaveUp || outcome == EelooPlumeLink.Outcome.Failed)
                {
                    Debug.LogWarning($"[ProjectPluto] Waterfall plume '{plumeModuleID}' controller " +
                        $"'{plumeController}' " + (outcome == EelooPlumeLink.Outcome.Failed
                            ? $"failed: {plume.Error.Message}"
                            : "never appeared (needs linkedTo = custom)") +
                        "; the plume will not follow thrust.");
                    plume = null;
                }
            }
            if (level == ramjetLevel || string.IsNullOrEmpty(ramjetEffectName))
                return;
            ramjetLevel = level;
            part.Effect(ramjetEffectName, level);
        }

        // The ramjet's thrust comes from the physics model; KSP's engine only delivers it.
        private void ApplyThrust(double thrustN)
        {
            if (ramjet == null)
                return;
            // The throttle KSP's engine actually applies (no spool lag: useEngineResponseTime is off).
            double throttle = ramjet.EngineIgnited ? ramjet.currentThrottle : 0;
            float rating = (float)EelooRamjet.EngineRatingKN(thrustN, throttle);
            ramjet.thrustPercentage = 100f;
            ramjet.maxThrust = rating;
            ramjet.maxFuelFlow = ramjetIsp > 0 ? rating / (ramjetIsp * ramjet.g) : 0f;
        }

        [KSPEvent(guiActive = true, guiName = "SCRAM reactor", groupName = EelooReadout.Group,
            groupDisplayName = EelooReadout.GroupTitle)]
        public void Scram()
        {
            if (Model.IsPowered)
                EelooAudio.Play(part, EelooAudio.Cue.ScramAlarm);
            Model.Scram();
            RefreshControls();
        }

        [KSPEvent(guiActive = true, guiName = "Restart reactor", groupName = EelooReadout.Group,
            groupDisplayName = EelooReadout.GroupTitle)]
        public void Restart()
        {
            // The action group reaches here whatever the reactor is doing.
            if (Model.State != EelooReactorState.Scrammed)
                return;
            if (Model.CoreTempC >= EelooConstants.RestartTempC)
            {
                ScreenMessages.PostScreenMessage(
                    $"Core too hot to restart ({Model.CoreTempC:0} °C; below {EelooConstants.RestartTempC:0} °C needed).",
                    4f, ScreenMessageStyle.UPPER_CENTER);
                return;
            }
            Model.Restart();
            RefreshControls();
        }

        [KSPAction("SCRAM reactor")]
        public void ScramAction(KSPActionParam param) => Scram();

        [KSPAction("Restart reactor")]
        public void RestartAction(KSPActionParam param) => Restart();

        private void RefreshControls()
        {
            Events[nameof(Scram)].active = Model.IsPowered;
            Events[nameof(Restart)].active = Model.State == EelooReactorState.Scrammed;
        }

        // A hot reactor that is destroyed cracks open and leaves a radiation source behind.
        public void TriggerBreach()
        {
            if (breachHandled || vessel == null)
                return;
            breachHandled = true;
            if (Model.PowerFraction <= EelooConstants.BreachPowerThreshold)
                return;

            Vector3 position = part.transform.position;
            CelestialBody body = vessel.mainBody;
            Model.Breach();
            FXMonger.Explode(part, position, 0.6f);
            EelooRadiationScenario.Instance?.AddBreach(body, position,
                Planetarium.GetUniversalTime() + EelooConstants.BreachSeconds);
            ScreenMessages.PostScreenMessage("Eeloo reactor breached: radiation hazard at the crash site.",
                5f, ScreenMessageStyle.UPPER_CENTER);
        }

        private void OnPartWillDie(Part dying)
        {
            if (dying == part && HighLogic.LoadedSceneIsFlight && vessel != null && !vessel.packed)
                TriggerBreach();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ProjectEeloo
{
    // One warhead detonation: the scaled Sundial visuals, destruction of loaded parts in range, and of
    // unloaded craft in range, whole.
    public static class EelooBlast
    {
        // Eeloo's 1 Mt effect is drawn with a third of Sundial's smoke puffs.
        public const float Quality = 0.35f;
        public const float FarQuality = 0.2f;
        private const float FarCameraM = 20000f;

        public static float SizeScale => (float)(EelooConstants.FireballRadiusM / 2800.0);

        public static void Detonate(Vector3 center, CelestialBody body, float damageRadius)
        {
            if (body == null)
                return;

            // Switched off in the game settings, the blast is looks and sound only.
            bool destroys = EelooSettings.BlastsDestroy;
            Vessel watched = EelooCameraZoom.WatchedVessel();
            bool watchedHit = false;
            var targets = new List<Part>();
            var packedHit = new List<Vessel>();
            foreach (Vessel v in FlightGlobals.VesselsLoaded)
            {
                if (v == null || v.mainBody != body)
                    continue;
                foreach (Part p in v.parts)
                {
                    if (p == null || !EelooBlastRule.Reaches(destroys, (p.transform.position - center).magnitude,
                            damageRadius))
                        continue;
                    watchedHit |= v == watched;
                    if (v.packed)
                    {
                        // Landed craft and flags stay packed when the missile is a few km away: destroy whole.
                        packedHit.Add(v);
                        break;
                    }
                    targets.Add(p);
                }
            }

            // Craft too far from the player to be loaded: a bombing run's target usually is, by the time
            // the warhead lands.
            var distantHit = new List<Vessel>();
            foreach (Vessel v in FlightGlobals.Vessels)
            {
                if (v == null || v.loaded)
                    continue;
                bool sameBody = v.mainBody == body;
                double distance = sameBody ? (Position(v) - (Vector3d)center).magnitude : double.NaN;
                if (EelooBlastRule.DestroysUnloaded(destroys, v.loaded, sameBody, v.state == Vessel.State.DEAD,
                        distance, damageRadius))
                    distantHit.Add(v);
            }

            if (watchedHit)
                EelooCameraZoom.Preserve();
            // Several bursts at once: each new one is drawn with less smoke, to keep the frame rate up.
            float quality = QualityFor(center)
                * (float)EelooBlastRule.SmokeShare(EelooDetonationEffect.SmokingBursts);
            EelooDetonationEffect.Spawn(center, body, SizeScale, (float)EelooConstants.CloudTopM, quality);
            EelooAudio.Blast(center, body);

            // An Eeloo caught in the blast breaches (its own warheads do not go off); everything else explodes.
            foreach (Part p in targets)
            {
                if (p == null || p.State == PartStates.DEAD)
                    continue;
                p.FindModuleImplementing<ModuleEelooReactor>()?.TriggerBreach();
                p.FindModuleImplementing<ModuleEelooWarheads>()?.CaughtInBlast();
                p.explode();
            }
            foreach (Vessel v in packedHit)
            {
                if (v != null && v.state != Vessel.State.DEAD)
                    Destroy(v);
            }
            // Nobody sees these go, so say what went.
            var gone = new List<string>();
            foreach (Vessel v in distantHit)
            {
                if (v == null || v.state == Vessel.State.DEAD)
                    continue;
                gone.Add(v.GetDisplayName());
                Destroy(v);
            }
            if (gone.Count > 0)
                ScreenMessages.PostScreenMessage("Blast destroyed: " + string.Join(", ", gone.ToArray()), 8f,
                    ScreenMessageStyle.UPPER_CENTER);
        }

        // An unloaded craft on the ground is placed by its saved coordinates; one in flight or in orbit by
        // where the game has it.
        private static Vector3d Position(Vessel v) =>
            v.LandedOrSplashed
                ? v.mainBody.GetWorldSurfacePosition(v.latitude, v.longitude, v.altitude)
                : v.GetWorldPos3D();

        // Vessel.Die kills the crew of an unloaded craft itself, but leaves a loaded one's listed as aboard
        // something that no longer exists, so those are killed first. Either way each dies just once.
        private static void Destroy(Vessel v)
        {
            var crew = new List<ProtoCrewMember>(v.GetVesselCrew());
            double respawnSeconds = v.loaded && v.rootPart != null ? v.rootPart.crewRespawnTime : 0;
            if (v.loaded && crew.Count > 0)
                v.MurderCrew();
            v.Die();
            foreach (ProtoCrewMember kerbal in crew)
                EelooRadiationScenario.RespawnIfSet(kerbal, respawnSeconds);
        }

        // Far-away bursts are drawn with fewer smoke puffs: the detail cannot be seen.
        private static float QualityFor(Vector3 center)
        {
            Camera camera = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
            if (camera == null)
                return Quality;
            return (camera.transform.position - center).magnitude > FarCameraM ? FarQuality : Quality;
        }
    }
}

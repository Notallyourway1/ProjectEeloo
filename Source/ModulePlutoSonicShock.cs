using UnityEngine;

namespace ProjectEeloo
{
    // The sound barrier: a vapour cone around the missile near Mach 1, and a shock wave with a bang each
    // time it speeds up through it. Looks and sound only; nothing is damaged.
    public sealed class ModuleEelooSonicShock : PartModule
    {
        // Where the two clouds sit along the missile (metres ahead of its middle) and how wide they are.
        [KSPField] public float frontStation = 4.8f;
        [KSPField] public float frontRadius = 6.5f;
        [KSPField] public float rearStation = -7f;
        [KSPField] public float rearRadius = 4.5f;
        [KSPField] public float bodyRadius = 0.85f;
        // Thickness of the vapour, and strength of the light-bending ripple; 0 turns either off.
        [KSPField] public float vapourDepth = 0.9f;
        [KSPField] public float refractionStrength = 0.25f;
        // Cloud-like wisps and patches in the vapour; false gives the older smooth look.
        [KSPField] public bool vapourTexture = true;

        private readonly EelooMachCrossing crossing = new EelooMachCrossing();
        private EelooVapourShell front, rear;
        private bool showing;

        public override string GetInfo() =>
            "Vapour cone, shock wave and sonic boom when it breaks the sound barrier (no damage).";

        private bool Flying => HighLogic.LoadedSceneIsFlight && vessel != null && !vessel.packed;

        public void FixedUpdate()
        {
            if (!Flying)
            {
                crossing.Reset();
                return;
            }
            if (!crossing.Update(vessel.mach, vessel.atmDensity, TimeWarp.fixedDeltaTime))
                return;
            Vector3 at = Station(frontStation);
            EelooShockWave.Spawn(vessel.mainBody, at, FlightDirection(), vessel.speedOfSound, refractionStrength,
                vapourTexture);
            EelooAudio.SonicBoom(at, vessel.mainBody);
        }

        public void LateUpdate()
        {
            // Not in the map view, where the cloud cannot be seen.
            double strength = Flying && vapourDepth > 0 && !MapView.MapIsEnabled
                ? EelooShockLook.VapourStrength(vessel.mach, vessel.atmDensity) : 0;
            Camera camera = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
            // From far away the cloud is too small to see: it is not worked out or drawn.
            if (strength <= 0.002 || camera == null
                || !EelooShockLook.VapourVisibleFrom(Vector3.Distance(camera.transform.position, part.transform.position)))
            {
                HideCloud();
                return;
            }

            if (front == null)
            {
                front = EelooVapourShell.Create("Eeloo vapour cone", vapourTexture);
                rear = EelooVapourShell.Create("Eeloo tail vapour", vapourTexture);
            }
            // No suitable shader (or the shells could not be made): nothing to draw.
            if (front == null || rear == null)
                return;

            showing = true;
            double halfAngle = EelooShockLook.ConeHalfAngleDeg(vessel.mach);
            double light = EelooVapourShell.LightAt(vessel.mainBody, part.transform.position);
            Quaternion facing = Quaternion.FromToRotation(Vector3.up, FlightDirection());
            Draw(front, frontStation, frontRadius, halfAngle, vapourDepth * strength, light, facing, camera);
            // The cloud at the tail is smaller and thinner.
            Draw(rear, rearStation, rearRadius, halfAngle, 0.7 * vapourDepth * strength, light, facing, camera);
        }

        private void Draw(EelooVapourShell shell, float station, float radius, double halfAngle, double depth,
            double light, Quaternion facing, Camera camera)
        {
            shell.Transform.position = Station(station);
            shell.Transform.rotation = facing;
            shell.Draw(bodyRadius, radius, halfAngle, depth, light, Time.time, camera.transform.position);
        }

        private Vector3 Station(float ahead) => part.transform.position + part.transform.up * ahead;

        private Vector3 FlightDirection()
        {
            Vector3 velocity = vessel.srf_velocity;
            return velocity.sqrMagnitude > 1f ? velocity.normalized : part.transform.up;
        }

        private void HideCloud()
        {
            if (!showing)
                return;
            front?.Hide();
            rear?.Hide();
            showing = false;
        }

        // A wrecked missile's part can be switched off rather than destroyed: the cloud, which is not its
        // child, would then hang in the air.
        public void OnDisable() => HideCloud();

        public void OnDestroy()
        {
            front?.Release();
            rear?.Release();
        }
    }
}

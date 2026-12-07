using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEeloo
{
    // What stays behind where the missile broke the sound barrier: a vapour ring that snaps outward,
    // and a shell of bent light spreading at the speed of sound. The shell uses the distortion shader of
    // Waterfall, an optional mod; without it only the ring is drawn. The spot is kept in the planet's
    // own frame, so KSP's floating origin does not move it.
    public sealed class EelooShockWave : MonoBehaviour
    {
        private const double RingDepth = 0.5;
        private const string DistortionShader = "Waterfall/Distortion (Dynamic)";
        private const string DistortionNoise = "Waterfall/FX/fx-noise-1";

        private static Shader distortion;
        private static bool lookedForDistortion;

        private CelestialBody body;
        private EelooVec position;
        private Vector3 localDirection;
        private double speedOfSound;
        private float refraction;
        private double age;
        private EelooVapourShell ring;
        private Transform wave;
        private Material waveMaterial;
        private MeshRenderer waveRenderer;

        internal static void Spawn(CelestialBody body, Vector3 worldPosition, Vector3 direction, double speedOfSound,
            float refractionStrength, bool texturedVapour)
        {
            var effect = new GameObject("Eeloo shock wave").AddComponent<EelooShockWave>();
            effect.body = body;
            effect.position = EelooFallingObject.ToLocalPoint(body, worldPosition);
            effect.localDirection = body.transform.InverseTransformDirection(direction);
            effect.speedOfSound = EelooSoundModel.SpeedOfSound(speedOfSound);
            effect.refraction = refractionStrength;
            effect.ring = EelooVapourShell.Create("Eeloo vapour ring", texturedVapour);
            effect.CreateWave();
        }

        private void CreateWave()
        {
            Shader shader = refraction > 0 ? FindDistortion() : null;
            if (shader == null)
                return;
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Eeloo pressure wave";
            Collider collider = sphere.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            waveMaterial = new Material(shader);
            Texture2D noise = GameDatabase.Instance.GetTexture(DistortionNoise, false);
            if (noise != null)
                waveMaterial.SetTexture("_DistortionTex", noise);
            // The shader also bends plume shapes; none of that here, just an even ripple.
            foreach (string unused in new[] { "_ExpandOffset", "_ExpandLinear", "_ExpandSquare", "_ExpandBounded",
                "_Falloff", "_FadeIn", "_FadeOut", "_Highlight", "_FresnelInvert" })
                waveMaterial.SetFloat(unused, 0f);
            waveMaterial.SetFloat("_Fresnel", 1f);
            waveMaterial.SetFloat("_Blur", 0.5f);
            waveMaterial.SetFloat("_Swirl", 0.5f);
            waveMaterial.SetFloat("_TileX", 4f);
            waveMaterial.SetFloat("_TileY", 2f);
            waveMaterial.SetFloat("_SpeedX", 3f);
            waveMaterial.SetFloat("_SpeedY", 2f);
            MeshRenderer renderer = sphere.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = waveMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            wave = sphere.transform;
            wave.localScale = Vector3.zero;
            // Only the flight camera draws the ripple. The shader copies the screen to bend it, and a
            // camera that renders into a depth or shadow map (other mods have some) has no colour to copy:
            // KSP then logged "Invalid surface for grabbing pixels" twice every frame the ripple lasted.
            waveRenderer = renderer;
            waveRenderer.enabled = false;
            Camera.onPreCull += ShowRippleToFlightCameraOnly;
        }

        private void ShowRippleToFlightCameraOnly(Camera camera)
        {
            if (waveRenderer != null)
                waveRenderer.enabled = FlightCamera.fetch != null && camera == FlightCamera.fetch.mainCamera;
        }

        // Waterfall keeps its shaders to itself; reached by reflection, with no reference to its DLL.
        private static Shader FindDistortion()
        {
            if (lookedForDistortion)
                return distortion;
            lookedForDistortion = true;
            try
            {
                foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
                {
                    MethodInfo get = loaded.assembly.GetType("Waterfall.ShaderLoader")?.GetMethod("GetShader",
                        BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                    if (get == null)
                        continue;
                    distortion = get.Invoke(null, new object[] { DistortionShader }) as Shader;
                    break;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ProjectPluto] Could not get Waterfall's distortion shader: {e.Message}");
            }
            if (distortion == null)
                Debug.Log("[ProjectPluto] No distortion shader (Waterfall): shock waves have no light-bending ripple.");
            return distortion;
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (body == null || !HighLogic.LoadedSceneIsFlight
                || age >= Math.Max(EelooShockLook.RingSeconds, EelooShockLook.WaveSeconds))
            {
                Destroy(gameObject);
                return;
            }

            Vector3 world = EelooFallingObject.ToWorldPoint(body, position);
            Camera camera = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
            if (ring != null && camera != null)
            {
                if (age < EelooShockLook.RingSeconds)
                {
                    ring.Transform.position = world;
                    ring.Transform.rotation = Quaternion.FromToRotation(Vector3.up,
                        body.transform.TransformDirection(localDirection));
                    double radius = EelooShockLook.RingRadiusM(age);
                    ring.Draw(radius * 0.55, radius, 90, RingDepth * EelooShockLook.Fade(age, EelooShockLook.RingSeconds),
                        EelooVapourShell.LightAt(body, world), age, camera.transform.position);
                }
                else
                    ring.Hide();
            }

            if (wave == null)
                return;
            wave.position = world;
            wave.localScale = Vector3.one * (float)(2 * speedOfSound * age);
            waveMaterial.SetFloat("_Strength",
                refraction * (float)EelooShockLook.Fade(age, EelooShockLook.WaveSeconds));
        }

        private void OnDestroy()
        {
            ring?.Release();
            Camera.onPreCull -= ShowRippleToFlightCameraOnly;
            if (wave != null)
                Destroy(wave.gameObject);
            if (waveMaterial != null)
                Destroy(waveMaterial);
        }
    }
}

// Draws the mushroom cloud of a ground burst on Kerbin with Blackrack's volumetric cloud renderer, as
// Project Kundial does for its much larger blast. Sizes are scaled down to Eeloo's (see EelooCloudScale).
//
// The cloud is two layers, defined in EelooMushroom.cfg, that stay empty (and switched off) until a
// blast: the stem, and the cap. When a blast goes off on the ground, each is painted into its maps with
// the cloud mod's own painter and grown over about 45 seconds.
//
// Why two layers: the cloud mod reads a layer's type map as a position along the layer's list of cloud
// types, and blends between types where two values meet. A stem (short, then tall) next to a cap (low,
// then high) in one layer blends through every type between them, which includes the two tallest, and
// showed as a tall pillar around the stem. In a layer of its own each part only ever blends between its
// two types, the shorter and the taller.
using System;
using System.Collections.Generic;
using ProjectEeloo;
using UnityEngine;

namespace ProjectEelooClouds
{
    // The space center scene draws Kerbin's clouds too, so the empty layers are hidden there as well.
    [KSPAddon(KSPAddon.Startup.FlightAndKSC, false)]
    public sealed class EelooVolumetricMushroom : MonoBehaviour
    {
        // The cap layer's name is the one the rest of the add-on knows; the stem has its own.
        internal const string LayerName = "Pluto-mushroom";
        internal const string StemLayerName = "Pluto-mushroom-stem";
        private const string BodyName = "Kerbin";

        internal static bool IsMushroomLayer(string name)
        {
            return name == LayerName || name == StemLayerName;
        }

        // Seconds after the burst. The cloud follows the size curve of the mod's own billow cloud, which
        // starts growing at 7 s and takes 40 s, so the two match while one is handed over to the other.
        // The handover waits until the volumetric cloud can be no wider than the billow one (see FitGrowth),
        // and this one is painted in this long before it. A smaller cloud thins away sooner than Kundial's.
        private const float Lead = 4f;
        private const float GrowStart = 7f;
        private const float GrowTime = 40f;
        private const float FadeStart = 100f;
        private const float End = 180f;
        // Full size is reached at GrowStart + GrowTime; a few more repaints settle the soft edges.
        private const float Settled = GrowStart + GrowTime + 6f;

        // The cloud's colour on the layers' materials, and how it changes: warm and glowing at first,
        // then dusty brown, then the grey-white of an old cloud.
        private const string TintProperty = "cloudColor";
        private static readonly Color TintHot = new Color(0.90f, 0.66f, 0.46f);
        private static readonly Color TintDusty = new Color(0.70f, 0.60f, 0.53f);
        private static readonly Color TintPale = new Color(0.80f, 0.77f, 0.75f);

        // How long a grown cloud is repainted after another has faded or been cleared beside it.
        private const float Repair = 6f;

        // Seconds between repaints: often while the cloud changes quickly, rarely once it is large.
        private static float IntervalAt(float age)
        {
            return age < 12f ? 0.2f : age < 35f ? 0.3f : 0.5f;
        }

        // One of the two layers.
        private sealed class Part
        {
            internal string Name;
            internal object Layer;
            internal Renderer Renderer;
            internal object Painter;
            internal double Sphere;
            // What the type map was last painted with, so that it is repainted only when it has changed.
            internal int TypeByte = -1;
            internal float TypeRadius;
        }

        private sealed class Mushroom
        {
            internal EelooBlastInfo Blast;
            // Age at which it is first painted.
            internal float Appear;
            // How many placement checks have been logged for it.
            internal int Checks;
            internal float Age;
            internal float NextPaint;
            internal float SincePaint;
            internal float RepaintUntil;
            internal bool ForceType;
        }

        private readonly List<Mushroom> mushrooms = new List<Mushroom>();
        private readonly Part cap = new Part { Name = LayerName };
        private readonly Part stem = new Part { Name = StemLayerName };
        private readonly List<Material> tinted = new List<Material>();
        private readonly List<Color> originalTints = new List<Color>();
        private CloudPainterBridge bridge;
        private float nextSearch;
        private bool tintWanted = true;
        private bool tintReported;
        private float nextTint;

        private void Start()
        {
            bool wanted = true;
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("PLUTO_CLOUDS"))
            {
                node.TryGetValue("enabled", ref wanted);
                if (wanted)
                    node.TryGetValue("volumetricMushroom", ref wanted);
                node.TryGetValue("mushroomTint", ref tintWanted);
            }

            // Without V5 (or the older raymarched clouds) the layers are not loaded at all.
            if (!EelooTrueVolumetrics.CanGrowMushroom)
            {
                Destroy(gameObject);
                return;
            }

            bridge = CloudPainterBridge.Create();

            // Switched off in the settings, or at the space center: no blasts to draw, but this
            // still stays to keep the empty layers hidden (LateUpdate).
            if (bridge == null || !wanted || !HighLogic.LoadedSceneIsFlight)
                return;

            EelooBlastEvents.Detonated += OnDetonated;
            GameEvents.onGameSceneLoadRequested.Add(OnSceneChange);
        }

        // Finds the two layers; true when both are loaded.
        private bool FindLayers()
        {
            if (cap.Renderer != null && stem.Renderer != null)
                return true;

            foreach (object candidate in bridge.LayersOf(BodyName))
            {
                string name = bridge.NameOf(candidate);
                Part part = name == cap.Name ? cap : name == stem.Name ? stem : null;
                if (part == null)
                    continue;

                part.Layer = candidate;
                part.Renderer = bridge.RendererOf(candidate);
            }
            return cap.Renderer != null && stem.Renderer != null;
        }

        // Opens a layer's painter; false (with it closed again) if it has no maps to paint.
        private bool Open(Part part)
        {
            double outer;
            if (!bridge.TryGetShell(part.Layer, out part.Sphere, out outer))
                return false;

            part.Painter = bridge.Open(BodyName, part.Layer);
            if (part.Painter == null)
                return false;

            if (!bridge.HasTypeMap(part.Painter))
            {
                bridge.Close(part.Painter);
                part.Painter = null;
                return false;
            }

            part.TypeByte = -1;
            part.TypeRadius = 0f;
            return true;
        }

        private void OnDetonated(EelooBlastInfo blast)
        {
            if (blast.Body.name != BodyName
                || !EelooCloudScale.Fits(blast.CloudTop, blast.GroundAltitude, blast.Airburst))
            {
                // Said in the log, so that a smoke cloud where a volumetric one was expected can be explained.
                Debug.Log($"[ProjectPlutoClouds] Using the usual cloud for this burst: it needs {BodyName} (this is " +
                    $"{blast.Body.name}), ground up to {EelooCloudScale.HighestGroundM:0} m (here {blast.GroundAltitude:0} m), " +
                    $"a burst near the ground (airburst {blast.Airburst:0.00}, limit {EelooCloudScale.MaxAirburst:0.00}) " +
                    $"and a tall enough cloud (top {blast.CloudTop:0} m).");
                return;
            }

            if (!FindLayers())
            {
                Debug.Log("[ProjectPlutoClouds] The mushroom cloud layers are not loaded; using the usual cloud.");
                return;
            }

            if (cap.Painter == null && !(Open(cap) && Open(stem)))
            {
                Debug.Log("[ProjectPlutoClouds] The mushroom cloud layers cannot be painted; using the usual cloud.");
                CloseBoth();
                return;
            }

            float handover = (float)EelooCloudScale.AgeAtGrowth(
                EelooCloudScale.FitGrowth(blast.CapRadiusStart, blast.CapRadiusEnd), GrowStart, GrowTime);
            blast.HandoverAge = handover;
            mushrooms.Add(new Mushroom { Blast = blast, Appear = handover - Lead });
            blast.MushroomReplaced = true;
            Debug.Log($"[ProjectPlutoClouds] Growing a volumetric mushroom cloud; it takes over at {handover:0} s.");
        }

        private void Update()
        {
            if (mushrooms.Count == 0 || Time.deltaTime <= 0f)
                return;

            TrackView(mushrooms[0].Blast.Body);

            // One mushroom is painted per frame: the one that has waited longest.
            Mushroom next = null;
            float youngest = float.MaxValue;
            foreach (Mushroom mushroom in mushrooms)
            {
                mushroom.Age += Time.deltaTime;
                youngest = Mathf.Min(youngest, mushroom.Age);
                mushroom.NextPaint -= Time.deltaTime;
                mushroom.SincePaint += Time.deltaTime;

                // A fully grown cloud no longer changes, so it is left alone until it starts to fade,
                // unless another cloud's fading has just painted over the maps.
                if (mushroom.Age > Settled && mushroom.Age < FadeStart && mushroom.Age > mushroom.RepaintUntil)
                {
                    mushroom.SincePaint = 0f;
                    continue;
                }

                if (mushroom.Age >= mushroom.Appear && mushroom.NextPaint <= 0f
                    && (next == null || mushroom.NextPaint < next.NextPaint))
                    next = mushroom;
            }

            nextTint -= Time.deltaTime;
            if (nextTint <= 0f)
            {
                nextTint = 0.5f;
                UpdateTint(youngest);
            }

            if (next == null)
                return;

            try
            {
                Paint(next);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ProjectPlutoClouds] Could not paint the mushroom cloud: " + exception);
                // Let the usual cloud show after all.
                next.Blast.MushroomReplaced = false;
                mushrooms.Remove(next);
            }

            // With the last cloud gone, close the painters: this frees their large painting textures
            // and starts the next blast from empty maps, with nothing left over from this one.
            if (mushrooms.Count == 0)
                Restore();
        }

        // How fast the view is moving over the ground, for the placement check.
        private Vector3 lastEye;
        private float eyeSpeed = -1f;
        private bool eyeSeen;

        private void TrackView(CelestialBody body)
        {
            Camera camera = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
            if (camera == null || body == null)
                return;
            Vector3 eye = body.transform.InverseTransformPoint(camera.transform.position);
            if (eyeSeen)
                eyeSpeed = (eye - lastEye).magnitude / Time.deltaTime;
            lastEye = eye;
            eyeSeen = true;
        }

        private void Paint(Mushroom mushroom)
        {
            EelooBlastInfo blast = mushroom.Blast;
            float age = mushroom.Age;
            float since = Mathf.Min(mushroom.SincePaint, 2f);
            mushroom.NextPaint = IntervalAt(age);
            mushroom.SincePaint = 0f;

            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - GrowStart) / GrowTime));
            float capRadius = (float)EelooCloudScale.CapBrushRadius(blast.CapRadiusStart, blast.CapRadiusEnd, grow);
            float stemRadius = (float)EelooCloudScale.StemRadius(grow);
            Vector3d capPoint = blast.Body.GetWorldSurfacePosition(blast.Latitude, blast.Longitude,
                cap.Sphere - blast.Body.Radius);
            Vector3d stemPoint = blast.Body.GetWorldSurfacePosition(blast.Latitude, blast.Longitude,
                stem.Sphere - blast.Body.Radius);

            // Thinning or clearing this cloud also takes from any that overlaps it.
            if (age >= FadeStart)
            {
                foreach (Mushroom other in mushrooms)
                {
                    if (other != mushroom)
                    {
                        other.RepaintUntil = other.Age + Repair;
                        other.ForceType = true;
                    }
                }
            }

            if (age >= End)
            {
                bridge.Paint(cap.Painter, capPoint, cap.Sphere, capRadius * 1.6f, 0f, 1f);
                bridge.Paint(stem.Painter, stemPoint, stem.Sphere, capRadius * 1.6f, 0f, 1f);
                mushrooms.Remove(mushroom);
            }
            else if (age >= FadeStart)
            {
                // Thin the cloud away a little with every repaint.
                float strength = 1f - Mathf.Exp(-since * 3f / (End - FadeStart));
                bridge.Paint(cap.Painter, capPoint, cap.Sphere, capRadius * 1.4f, 0f, strength);
                bridge.Paint(stem.Painter, stemPoint, stem.Sphere, capRadius * 1.4f, 0f, strength);
            }
            else
            {
                float thickness = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - mushroom.Appear) / 6f));

                // In each layer the type is 0 for its shorter type and 1 for its taller, chosen so that the
                // tops are where the billow cloud's are. Painted only when it has changed by a step or the
                // cloud has grown by about half a point of the map (about 230 m); the coverage is painted every
                // time.
                EelooCloudScale.Cap(grow, blast.CloudTopStart, blast.CapRadiusStart, blast.CloudTop, blast.CapRadiusEnd,
                    out double top, out _, out double depth);
                float capType = (float)EelooCloudScale.TypeFor(blast.Altitude + top,
                    EelooCloudScale.CapLowTopM, EelooCloudScale.CapHighTopM);
                // The billow cloud's stem reaches a little way into its cap.
                float stemType = (float)EelooCloudScale.TypeFor(blast.Altitude + top - 0.88 * depth,
                    EelooCloudScale.StemShortTopM, EelooCloudScale.StemTallTopM);
                bool force = mushroom.ForceType;
                PaintType(stem, stemPoint, stemRadius * 1.3f, stemType, force);
                PaintType(cap, capPoint, capRadius * 1.5f, capType, force);
                mushroom.ForceType = false;

                bridge.Paint(cap.Painter, capPoint, cap.Sphere, capRadius, 0.9f * thickness, 1f);
                bridge.Paint(stem.Painter, stemPoint, stem.Sphere, stemRadius, thickness, 1f);
            }

            bridge.Show(cap.Painter);
            bridge.Show(stem.Painter);

            // With one cloud up, say twice where it really was painted (see EelooPlacementCheck).
            if (mushrooms.Count == 1 && age < FadeStart && mushroom.Checks < 2
                && age >= (mushroom.Checks == 0 ? mushroom.Appear + 2f : blast.HandoverAge + 8f))
            {
                mushroom.Checks++;
                Debug.Log($"[ProjectPlutoClouds] Placement check at {age:0} s: "
                    + EelooPlacementCheck.Describe(bridge, cap.Layer, cap.Painter, blast, capPoint, eyeSpeed));
            }
        }

        private void PaintType(Part part, Vector3d point, float radius, float value, bool force)
        {
            int step = (int)(value * 255f + 0.5f);
            if (!force && step == part.TypeByte && Mathf.Abs(radius - part.TypeRadius) <= 230f)
                return;

            bridge.PaintType(part.Painter, point, part.Sphere, radius, value);
            // Copying a map is costly, so the type map is copied only when it was painted.
            bridge.ShowType(part.Painter);
            part.TypeByte = step;
            part.TypeRadius = radius;
        }

        // Sets the colour of the cloud for its age, on the layers' own materials. This is a nicety: if a
        // layer's material has no such colour (another version) the cloud keeps the colour in its config.
        private void UpdateTint(float age)
        {
            if (!tintWanted)
                return;

            // Looked for once per burst: if the layers have no such colour there is nothing to do.
            if (tinted.Count == 0 && (tintReported || !GatherTintMaterials()))
                return;

            float dusty = Mathf.SmoothStep(0f, 1f, age / 35f);
            float pale = Mathf.SmoothStep(0f, 1f, (age - 45f) / 90f);
            Color tint = Color.Lerp(Color.Lerp(TintHot, TintDusty, dusty), TintPale, pale);
            for (int i = 0; i < tinted.Count; i++)
            {
                if (tinted[i] == null)
                    continue;
                tint.a = originalTints[i].a;
                tinted[i].SetColor(TintProperty, tint);
            }
        }

        // Remembers the materials of both layers that carry the cloud colour, with the colour they have.
        private bool GatherTintMaterials()
        {
            foreach (Part part in new[] { cap, stem })
            {
                if (part.Layer == null)
                    continue;

                foreach (Material material in bridge.MaterialsOf(part.Layer))
                {
                    if (material != null && material.HasProperty(TintProperty) && !tinted.Contains(material))
                    {
                        tinted.Add(material);
                        originalTints.Add(material.GetColor(TintProperty));
                    }
                }
            }

            if (tinted.Count == 0 && !tintReported)
            {
                tintReported = true;
                Debug.Log("[ProjectPlutoClouds] The cloud layers' materials have no " + TintProperty
                    + "; the mushroom keeps the colour from its config.");
            }
            return tinted.Count > 0;
        }

        private void ResetTint()
        {
            for (int i = 0; i < tinted.Count; i++)
            {
                if (tinted[i] != null)
                    tinted[i].SetColor(TintProperty, originalTints[i]);
            }
            tinted.Clear();
            originalTints.Clear();
        }

        // With no mushroom to draw, the layers' renderers are switched off so they are not raymarched.
        // The cloud mod switches them back on in its update, so this has to be repeated after that.
        private void LateUpdate()
        {
            if (bridge == null || mushrooms.Count > 0)
                return;

            if (cap.Renderer == null || stem.Renderer == null)
            {
                nextSearch -= Time.unscaledDeltaTime;
                if (nextSearch > 0f)
                    return;
                nextSearch = 2f;
                if (!FindLayers())
                    return;
            }

            cap.Renderer.enabled = false;
            stem.Renderer.enabled = false;
        }

        private void OnSceneChange(GameScenes scene)
        {
            Restore();
        }

        private void OnDestroy()
        {
            EelooBlastEvents.Detonated -= OnDetonated;
            GameEvents.onGameSceneLoadRequested.Remove(OnSceneChange);
            Restore();
        }

        private void CloseBoth()
        {
            foreach (Part part in new[] { cap, stem })
            {
                if (part.Painter != null)
                    bridge.Close(part.Painter);
                part.Painter = null;
            }
        }

        // Puts the empty maps back and frees the painting textures.
        private void Restore()
        {
            mushrooms.Clear();
            eyeSeen = false;
            eyeSpeed = -1f;
            ResetTint();
            if (bridge != null)
                CloseBoth();
        }
    }
}

// Reaches Blackrack's volumetric cloud mod by reflection, so this builds and loads without it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ProjectEelooClouds
{
    // Everything that touches the cloud mod's types lives here.
    internal sealed class CloudPainterBridge
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        // Names in the painter's editing mode enum, which are the same in every known version.
        private const string CoverageMode = "coverage";
        private const string CloudTypeMode = "cloudType";

        // Brush edges. Coverage is painted soft. The cloud type is painted hard: the type map is read
        // as a position along the list of cloud types, so a soft edge between two values passes through
        // every type in between, which for a stem and a cap includes the two tallest, and shows as a
        // tall ring (a pillar) around the stem.
        private const float SoftEdge = 0.35f;
        private const float HardEdge = 1f;

        private Type painterType;
        private MethodInfo listLayers;
        private MethodInfo init;
        private MethodInfo paint;
        private MethodInfo unload;
        private FieldInfo editingMode;
        private FieldInfo brushSize;
        private FieldInfo hardness;
        private FieldInfo opacity;
        private FieldInfo coverageValue;
        private FieldInfo coverage;
        private FieldInfo cursor;
        private FieldInfo unstableMask;
        private PropertyInfo layerBody;
        private PropertyInfo layerVolume;
        private PropertyInfo inner;
        private PropertyInfo outer;
        private PropertyInfo planetRadius;
        private PropertyInfo layerName;
        private FieldInfo typeValue;
        private FieldInfo typeMap;
        private FieldInfo volumeRenderer;
        private MethodInfo resetShadows;
        // The materials the layer is drawn with (optional: only used to tint the mushroom).
        private PropertyInfo cloudMaterial;
        private PropertyInfo probeMaterial;
        // The matrix that turns a place into a spot on the layer's maps (optional: only for the placement check).
        private PropertyInfo mapMatrix;
        // V5's painter takes a third "preview" argument; the older one takes two.
        private bool takesPreviewFlag;

        internal static Type Find(string name)
        {
            foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
            {
                Type type = loaded.assembly.GetType(name, false);
                if (type != null)
                    return type;
            }
            return null;
        }

        // Returns null unless every member this needs is present, so a changed cloud mod does no harm.
        //
        // Two painters are known. V5 keeps a working copy of each map and shows it on request.
        // Older versions (the public "raymarched-volumetrics" code) paint straight into the render
        // textures the clouds are drawn from, take no preview flag and have no unstable mask.
        internal static CloudPainterBridge Create()
        {
            return Create(Find);
        }

        internal static CloudPainterBridge Create(Func<string, Type> find)
        {
            try
            {
                Type painter = find("Atmosphere.CloudsPainter");
                Type manager = find("Atmosphere.CloudsManager");
                Type cloudsObject = find("Atmosphere.CloudsObject");
                Type volume = find("Atmosphere.CloudsRaymarchedVolume");
                if (painter == null || manager == null || cloudsObject == null || volume == null)
                    return null;

                var bridge = new CloudPainterBridge
                {
                    painterType = painter,
                    listLayers = manager.GetMethod("GetObjectList",
                        BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy),
                    init = painter.GetMethod("Init", Any),
                    paint = painter.GetMethod("PaintCurrentMode", Any),
                    unload = painter.GetMethod("Unload", Any),
                    editingMode = painter.GetField("editingMode", Any),
                    brushSize = painter.GetField("brushSize", Any),
                    hardness = painter.GetField("hardness", Any),
                    opacity = painter.GetField("opacity", Any),
                    coverageValue = painter.GetField("coverageValue", Any),
                    coverage = painter.GetField("cloudCoverage", Any),
                    cursor = painter.GetField("paintCursor", Any),
                    unstableMask = painter.GetField("UnstableMaskPosition", BindingFlags.Static | BindingFlags.Public),
                    layerBody = cloudsObject.GetProperty("Body"),
                    layerVolume = cloudsObject.GetProperty("LayerRaymarchedVolume"),
                    inner = volume.GetProperty("InnerSphereRadius"),
                    outer = volume.GetProperty("OuterSphereRadius"),
                    planetRadius = volume.GetProperty("PlanetRadius"),
                    layerName = cloudsObject.GetProperty("Name"),
                    typeValue = painter.GetField("selectedCloudTypeValue", Any),
                    typeMap = painter.GetField("cloudType", Any),
                    volumeRenderer = volume.GetField("volumeMeshrenderer", Any)
                };

                string[] names =
                {
                    "GetObjectList", "Init", "PaintCurrentMode", "Unload", "editingMode", "brushSize", "hardness",
                    "opacity", "coverageValue", "cloudCoverage", "paintCursor", "Body", "LayerRaymarchedVolume",
                    "InnerSphereRadius", "OuterSphereRadius", "PlanetRadius"
                };
                object[] needed =
                {
                    bridge.listLayers, bridge.init, bridge.paint, bridge.unload, bridge.editingMode,
                    bridge.brushSize, bridge.hardness, bridge.opacity, bridge.coverageValue, bridge.coverage,
                    bridge.cursor, bridge.layerBody, bridge.layerVolume, bridge.inner, bridge.outer,
                    bridge.planetRadius
                };
                string missing = "";
                for (int i = 0; i < needed.Length; i++)
                {
                    if (needed[i] == null)
                        missing += " " + names[i];
                }
                if (missing.Length > 0)
                    return Unknown("it has no" + missing);

                ParameterInfo[] arguments = bridge.paint.GetParameters();
                bridge.takesPreviewFlag = arguments.Length == 3 && arguments[2].ParameterType == typeof(bool);
                if ((arguments.Length != 2 && !bridge.takesPreviewFlag) || arguments[0].ParameterType != typeof(Vector3d)
                    || arguments[1].ParameterType != typeof(double) || bridge.init.GetParameters().Length != 2)
                    return Unknown("its painting methods take different arguments");

                Type modes = bridge.editingMode.FieldType;
                if (!modes.IsEnum || !Enum.IsDefined(modes, CoverageMode) || !Enum.IsDefined(modes, CloudTypeMode))
                    return Unknown("its painting modes are named differently");

                // The mushroom cloud needs more than the push does, and a layer written for the
                // version in use: V5 has the layerRaymarchedVolumeV5 field, older ones
                // layerRaymarchedVolume.
                bool paintsTypes = bridge.layerName != null && bridge.typeValue != null
                    && bridge.typeMap != null && bridge.volumeRenderer != null;
                bridge.IsV5 = cloudsObject.GetField("layerRaymarchedVolumeV5", Any) != null;
                bridge.SupportsMushroom = paintsTypes
                    && (bridge.IsV5 || cloudsObject.GetField("layerRaymarchedVolume", Any) != null);

                // Optional: used only to tidy up after the older painter (ResetShadows).
                MethodInfo shadows = volume.GetMethod("SetShadowCasterTextureParams", Any);
                if (shadows != null && shadows.GetParameters().Length == 2
                    && shadows.GetParameters()[1].ParameterType == typeof(bool))
                    bridge.resetShadows = shadows;

                bridge.cloudMaterial = volume.GetProperty("RaymarchedCloudMaterial", Any);
                bridge.probeMaterial = volume.GetProperty("ReflectionProbeRaymarchedCloudMaterial", Any);
                bridge.mapMatrix = volume.GetProperty("CloudRotationMatrix", Any);

                return bridge;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ProjectPlutoClouds] Could not read the cloud mod: " + exception);
                return null;
            }
        }

        // Says why a painter that is present cannot be used, so a log from another version is enough
        // to see what differs.
        private static CloudPainterBridge Unknown(string reason)
        {
            Debug.Log("[ProjectPlutoClouds] This cloud painter is not one the add-on knows: " + reason + ".");
            return null;
        }

        internal List<object> LayersOf(string body)
        {
            var result = new List<object>();
            var all = listLayers.Invoke(null, null) as IEnumerable;
            if (all == null)
                return result;

            foreach (object cloudsObject in all)
            {
                if (cloudsObject != null && (string)layerBody.GetValue(cloudsObject, null) == body
                    && layerVolume.GetValue(cloudsObject, null) != null)
                    result.Add(cloudsObject);
            }
            return result;
        }

        // The layer's inner and outer radius, measured from the planet's centre.
        internal bool TryGetShell(object cloudsObject, out double innerRadius, out double outerRadius)
        {
            object volume = layerVolume.GetValue(cloudsObject, null);
            double planet = (float)planetRadius.GetValue(volume, null);
            innerRadius = Math.Max(planet, (float)inner.GetValue(volume, null));
            outerRadius = Math.Max(planet, (float)outer.GetValue(volume, null));
            return outerRadius > innerRadius && innerRadius > 0d;
        }

        internal object Open(string body, object cloudsObject)
        {
            object painter = null;
            try
            {
                painter = Activator.CreateInstance(painterType);
                init.Invoke(painter, new[] { body, cloudsObject });

                // The painter makes a mouse cursor for its editor window; it is not wanted here.
                object paintCursor = cursor.GetValue(painter);
                if (paintCursor != null)
                {
                    paintCursor.GetType().GetMethod("Cleanup", Any).Invoke(paintCursor, null);
                    cursor.SetValue(painter, null);
                }

                if (!IsCreated(coverage.GetValue(painter)))
                {
                    Debug.Log("[ProjectPlutoClouds] Cloud layer '" + NameOf(cloudsObject)
                        + "' has no coverage map that can be painted; it is left alone.");
                    Close(painter);
                    return null;
                }

                hardness.SetValue(painter, SoftEdge);
                return painter;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ProjectPlutoClouds] Could not open a cloud layer: " + exception);
                if (painter != null)
                    Close(painter);
                return null;
            }
        }

        internal bool SupportsMushroom { get; private set; }

        internal bool IsV5 { get; private set; }

        // V5 wraps each map in an object of its own; older versions use the render texture itself.
        private static bool IsCreated(object map)
        {
            if (map == null)
                return false;

            var texture = map as RenderTexture;
            if (texture != null)
                return texture.IsCreated();

            PropertyInfo created = map.GetType().GetProperty("IsCreated");
            return created != null && (bool)created.GetValue(map, null);
        }

        // Copies V5's working map to the one the clouds are drawn from. Older painters have already
        // drawn into that one.
        private static void CopyToShown(object map)
        {
            if (map == null || map is RenderTexture)
                return;

            map.GetType().GetMethod("CopyCommittedToPreview").Invoke(map, null);
        }

        private void PaintWith(object painter, string mode, Vector3d point, double sphereRadius)
        {
            editingMode.SetValue(painter, Enum.Parse(editingMode.FieldType, mode));
            paint.Invoke(painter, takesPreviewFlag
                ? new object[] { point, sphereRadius, false }
                : new object[] { point, sphereRadius });
        }

        internal string NameOf(object cloudsObject)
        {
            return layerName == null ? null : (string)layerName.GetValue(cloudsObject, null);
        }

        // The renderer that makes the layer be drawn at all.
        internal Renderer RendererOf(object cloudsObject)
        {
            object volume = layerVolume.GetValue(cloudsObject, null);
            return volume == null ? null : volumeRenderer.GetValue(volume) as Renderer;
        }

        // The materials the layer is drawn with. Empty if this version of the cloud mod has none.
        internal List<Material> MaterialsOf(object cloudsObject)
        {
            var result = new List<Material>();
            object volume = layerVolume.GetValue(cloudsObject, null);
            if (volume != null)
            {
                AddMaterial(result, cloudMaterial, volume);
                AddMaterial(result, probeMaterial, volume);
            }
            return result;
        }

        private static void AddMaterial(List<Material> list, PropertyInfo property, object volume)
        {
            if (property == null)
                return;

            var material = property.GetValue(volume, null) as Material;
            if (material != null && !list.Contains(material))
                list.Add(material);
        }

        internal bool HasTypeMap(object painter)
        {
            return IsCreated(typeMap.GetValue(painter));
        }

        // Paints which cloud type is found where, replacing what was there.
        internal void PaintType(object painter, Vector3d point, double sphereRadius, float radius, float value)
        {
            brushSize.SetValue(painter, radius);
            typeValue.SetValue(painter, value);
            opacity.SetValue(painter, 1f);
            hardness.SetValue(painter, HardEdge);
            PaintWith(painter, CloudTypeMode, point, sphereRadius);
        }

        internal void ShowType(object painter)
        {
            CopyToShown(typeMap.GetValue(painter));
        }

        internal void Paint(object painter, Vector3d point, double sphereRadius, float radius, float value, float strength)
        {
            brushSize.SetValue(painter, radius);
            coverageValue.SetValue(painter, value);
            opacity.SetValue(painter, strength);
            hardness.SetValue(painter, SoftEdge);
            PaintWith(painter, CoverageMode, point, sphereRadius);
        }

        internal bool TryGetMapMatrix(object cloudsObject, out Matrix4x4 matrix)
        {
            object volume = layerVolume.GetValue(cloudsObject, null);
            matrix = Matrix4x4.identity;
            if (volume == null || mapMatrix == null)
                return false;
            matrix = (Matrix4x4)mapMatrix.GetValue(volume, null);
            return true;
        }

        // The coverage map the clouds are being drawn from; null if this version does not give it.
        internal RenderTexture ShownCoverage(object painter)
        {
            object map = coverage.GetValue(painter);
            var texture = map as RenderTexture;
            if (texture != null || map == null)
                return texture;
            PropertyInfo preview = map.GetType().GetProperty("Preview", Any);
            return preview == null ? null : preview.GetValue(map, null) as RenderTexture;
        }

        internal void Show(object painter)
        {
            CopyToShown(coverage.GetValue(painter));
        }

        internal void SetUnstableMask(Vector4 mask)
        {
            // Older renderers have no such setting.
            if (unstableMask != null)
                unstableMask.SetValue(null, mask);
        }

        // On closing, the older painter hands the layers shadowed by the painted one the texture it
        // has just released. This puts each layer's own shadow textures back, which V5's painter
        // does itself.
        internal void ResetShadows(string body)
        {
            if (IsV5 || resetShadows == null)
                return;

            try
            {
                foreach (object cloudsObject in LayersOf(body))
                    resetShadows.Invoke(layerVolume.GetValue(cloudsObject, null), new object[] { null, false });
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ProjectPlutoClouds] Could not reset the cloud shadows: " + exception);
            }
        }

        internal void Close(object painter)
        {
            try
            {
                unload.Invoke(painter, null);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[ProjectPlutoClouds] Could not close a cloud layer: " + exception);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEeloo
{
    // A cloud of condensed vapour drawn as nested see-through shells (see EelooVapourField):
    // swept back for the cone around the missile, flat for the ring left at the sound barrier. All of it
    // is one colour, so the layers need no sorting. The caller places and turns the object; +y is the
    // flight direction.
    internal sealed class EelooVapourShell
    {
        private const int Segments = 56;
        private const int Rows = 11;

        private static Material material;

        private readonly GameObject node;
        private readonly Mesh mesh;
        private readonly Vector3[] vertices = new Vector3[EelooShockLook.Layers * Rows * Segments];
        private readonly Color32[] colors = new Color32[EelooShockLook.Layers * Rows * Segments];
        private readonly EelooVapourField field = new EelooVapourField(Segments, Rows);

        public Transform Transform => node.transform;

        // Null if KSP has no suitable see-through shader.
        internal static EelooVapourShell Create(string name)
        {
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (shader == null)
                    return null;
                material = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            }
            return new EelooVapourShell(name);
        }

        private EelooVapourShell(string name)
        {
            node = new GameObject(name);
            mesh = new Mesh { name = name, vertices = vertices, colors32 = colors };
            mesh.MarkDynamic();
            mesh.triangles = Triangles();
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static int[] Triangles()
        {
            var triangles = new int[EelooShockLook.Layers * (Rows - 1) * Segments * 6];
            int t = 0;
            for (int layer = 0; layer < EelooShockLook.Layers; layer++)
            {
                for (int row = 0; row < Rows - 1; row++)
                {
                    int first = (layer * Rows + row) * Segments;
                    for (int segment = 0; segment < Segments; segment++)
                    {
                        int a = first + segment, b = first + (segment + 1) % Segments;
                        triangles[t++] = a;
                        triangles[t++] = b;
                        triangles[t++] = a + Segments;
                        triangles[t++] = b;
                        triangles[t++] = b + Segments;
                        triangles[t++] = a + Segments;
                    }
                }
            }
            return triangles;
        }

        internal void Draw(double innerRadius, double outerRadius, double halfAngleDeg, double depth,
            double brightness, double time, Vector3 viewerWorld)
        {
            node.SetActive(true);
            Vector3 viewerLocal = node.transform.InverseTransformPoint(viewerWorld);
            field.Fill(innerRadius, outerRadius, halfAngleDeg, depth, time,
                new EelooVec(viewerLocal.x, viewerLocal.y, viewerLocal.z));
            byte red = (byte)(245 * brightness), green = (byte)(250 * brightness), blue = (byte)(255 * brightness);
            for (int v = 0; v < vertices.Length; v++)
            {
                vertices[v] = new Vector3(field.X[v], field.Y[v], field.Z[v]);
                colors[v] = new Color32(red, green, blue, field.Alpha[v]);
            }
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
        }

        internal void Hide()
        {
            // At a scene change the cloud, an object of its own, can already be gone.
            if (node != null)
                node.SetActive(false);
        }

        internal void Release()
        {
            if (node != null)
                Object.Destroy(node);
            Object.Destroy(mesh);
        }

        // The star lighting the scene. Planet packs can add more stars, and then the first body is not
        // necessarily the one in the sky.
        internal static CelestialBody Star => Sun.Instance != null ? Sun.Instance.sun : null;

        // Brightness of the vapour at a place: dim at night, as it has no light of its own.
        internal static double LightAt(CelestialBody body, Vector3 world)
        {
            CelestialBody sun = Star;
            if (sun == null || sun == body)
                return 1;
            Vector3d up = ((Vector3d)world - body.position).normalized;
            return EelooShockLook.Daylight(Vector3d.Dot(up, (sun.position - (Vector3d)world).normalized));
        }
    }
}

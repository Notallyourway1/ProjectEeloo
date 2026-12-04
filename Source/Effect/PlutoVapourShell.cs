using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectPluto
{
    // A cloud of condensed vapour drawn as nested see-through shells (see PlutoShockLook.CloudVertex):
    // swept back for the cone around the missile, flat for the ring left at the sound barrier. All of it
    // is one colour, so the layers need no sorting. The caller places and turns the object; +y is the
    // flight direction.
    internal sealed class PlutoVapourShell
    {
        private const int Segments = 56;
        private const int Rows = 11;

        private static Material material;

        private readonly GameObject node;
        private readonly Mesh mesh;
        private readonly Vector3[] vertices = new Vector3[PlutoShockLook.Layers * Rows * Segments];
        private readonly Color32[] colors = new Color32[PlutoShockLook.Layers * Rows * Segments];

        public Transform Transform => node.transform;

        // Null if KSP has no suitable see-through shader.
        internal static PlutoVapourShell Create(string name)
        {
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (shader == null)
                    return null;
                material = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            }
            return new PlutoVapourShell(name);
        }

        private PlutoVapourShell(string name)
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
            var triangles = new int[PlutoShockLook.Layers * (Rows - 1) * Segments * 6];
            int t = 0;
            for (int layer = 0; layer < PlutoShockLook.Layers; layer++)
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
            var viewer = new PlutoVec(viewerLocal.x, viewerLocal.y, viewerLocal.z);
            byte red = (byte)(245 * brightness), green = (byte)(250 * brightness), blue = (byte)(255 * brightness);
            int v = 0;
            for (int layer = 0; layer < PlutoShockLook.Layers; layer++)
            {
                for (int row = 0; row < Rows; row++)
                {
                    double across = (double)row / (Rows - 1);
                    for (int segment = 0; segment < Segments; segment++, v++)
                    {
                        double angle = segment * (2 * System.Math.PI / Segments);
                        PlutoShockLook.CloudVertex(innerRadius, outerRadius, halfAngleDeg, depth, layer, across,
                            angle, time, viewer, out PlutoVec position, out double alpha);
                        vertices[v] = new Vector3((float)position.X, (float)position.Y, (float)position.Z);
                        colors[v] = new Color32(red, green, blue, (byte)(255 * alpha + 0.5));
                    }
                }
            }
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.RecalculateBounds();
        }

        internal void Hide() => node.SetActive(false);

        internal void Release()
        {
            if (node != null)
                Object.Destroy(node);
            Object.Destroy(mesh);
        }

        // Brightness of the vapour at a place: dim at night, as it has no light of its own.
        internal static double LightAt(CelestialBody body, Vector3 world)
        {
            CelestialBody sun = FlightGlobals.Bodies != null && FlightGlobals.Bodies.Count > 0
                ? FlightGlobals.Bodies[0] : null;
            if (sun == null || sun == body)
                return 1;
            Vector3d up = ((Vector3d)world - body.position).normalized;
            return PlutoShockLook.Daylight(Vector3d.Dot(up, (sun.position - (Vector3d)world).normalized));
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEeloo
{
    internal sealed class EelooCloudMesh
    {
        private const int Sides = 12;
        private const int Bands = 7;

        private struct Billow
        {
            public Vector3 Center;
            public float Diameter;
            public Color Color;
            public float Rotation;
            public float Glow;
            public float Underlight;
        }

        // Colour of the smoke in shade and in sunlight, and of the glow from inside.
        private const float ShadowR = 0.40f, ShadowG = 0.42f, ShadowB = 0.55f;
        private const float LitR = 1.00f, LitG = 0.95f, LitB = 0.84f;
        private const float EmberR = 1.00f, EmberG = 0.45f, EmberB = 0.14f;

        private readonly Billow[] billows;
        private readonly float[] depths;
        private readonly int[] order;
        private readonly List<Vector3> shape = new List<Vector3>();
        private readonly List<float> shapeRipples = new List<float>();
        private readonly List<Vector2> shapeUv = new List<Vector2>();
        private readonly List<int> faces = new List<int>();
        private readonly Vector3[] vertices;
        private readonly Vector2[] uvs;
        private readonly Color32[] colors;
        private readonly int[] triangles;
        private Vector3[] shapeDirections;
        private float[] shapeRippleValues;
        private int vertexCount;
        private int drawnBillows = -1;
        private int sortedCount = -1;
        private int frameCounter;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;

        internal EelooCloudMesh(Transform parent, Material material, int capacity)
        {
            var node = new GameObject("Eeloo animated cloud");
            node.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Eeloo cloud billows" };
            mesh.MarkDynamic();
            node.AddComponent<MeshFilter>().sharedMesh = mesh;

            renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            BuildShape();
            shapeDirections = shape.ToArray();
            shapeRippleValues = shapeRipples.ToArray();
            billows = new Billow[capacity];
            depths = new float[capacity];
            order = new int[capacity];
            vertices = new Vector3[capacity * shape.Count];
            uvs = new Vector2[capacity * shape.Count];
            colors = new Color32[capacity * shape.Count];

            // Triangle and UV layout depend only on the slot, never on which billow fills it.
            triangles = new int[capacity * faces.Count];
            for (int slot = 0; slot < capacity; slot++)
            {
                int first = slot * shape.Count;
                for (int i = 0; i < faces.Count; i++)
                    triangles[slot * faces.Count + i] = first + faces[i];
                for (int i = 0; i < shape.Count; i++)
                    uvs[first + i] = shapeUv[i];
            }
        }

        internal void SetBillow(int index, Vector3 position, float diameter, Color color, float rotation,
            float glow = 0f, float underlight = 0f)
        {
            billows[index] = new Billow
            {
                Center = position, Diameter = diameter, Color = color, Rotation = rotation,
                Glow = glow, Underlight = underlight
            };
        }

        internal void Draw(int count, Vector3 viewer, Vector3 sun, Camera camera)
        {
            renderer.enabled = count > 0;
            if (count == 0)
                return;

            // A cloud wholly off screen is not shaded or drawn: with several bursts about, most are behind the
            // camera or to one side, and shading their vertices was the costly part.
            if (!SeenBy(camera, count))
            {
                renderer.enabled = false;
                return;
            }

            // Put the farthest translucent billows first for a stable layered silhouette. The camera
            // barely moves relative to the cloud between frames, so re-sorting every third frame
            // (or whenever the billow count changes) gives the same look for a third of the work.
            if (count != sortedCount || ++frameCounter % 3 == 0)
            {
                for (int i = 0; i < count; i++)
                {
                    order[i] = i;
                    depths[i] = -(billows[i].Center - viewer).sqrMagnitude;
                }
                Array.Sort(depths, order, 0, count);
                sortedCount = count;
            }

            for (int i = 0; i < count; i++)
                AppendBillow(i, billows[order[i]], viewer, sun);

            if (count != drawnBillows)
            {
                mesh.Clear();
                drawnBillows = count;
                vertexCount = count * shape.Count;
                mesh.SetVertices(vertices, 0, vertexCount);
                mesh.SetUVs(0, uvs, 0, vertexCount);
                mesh.SetColors(colors, 0, vertexCount);
                mesh.SetTriangles(triangles, 0, count * faces.Count, 0, false);
                mesh.bounds = FixedBounds;
                return;
            }

            mesh.SetVertices(vertices, 0, vertexCount);
            mesh.SetColors(colors, 0, vertexCount);
        }

        // Whether the camera can see any part of the billows as they are now.
        private bool SeenBy(Camera camera, int count)
        {
            Vector3 low = billows[0].Center, high = billows[0].Center;
            float widest = 0f;
            for (int i = 0; i < count; i++)
            {
                low = Vector3.Min(low, billows[i].Center);
                high = Vector3.Max(high, billows[i].Center);
                widest = Mathf.Max(widest, billows[i].Diameter);
            }
            // The ripple of a billow's surface reaches up to a quarter past its radius.
            float radius = (high - low).magnitude * 0.5f + widest * 0.65f;
            return EelooViewTest.Sees(camera, renderer.transform.TransformPoint((low + high) * 0.5f), radius);
        }

        // The cloud always stays within a few tens of kilometres of the burst, so a fixed generous
        // box saves recomputing the bounds of tens of thousands of vertices every frame.
        private static readonly Bounds FixedBounds = new Bounds(Vector3.zero, new Vector3(300000f, 300000f, 300000f));

        private void AppendBillow(int slot, Billow billow, Vector3 viewer, Vector3 sun)
        {
            Quaternion rotation = Quaternion.Euler(billow.Rotation * 0.29f, billow.Rotation, 0f);
            ShadeBillow(slot * shape.Count, billow, rotation * Vector3.right, rotation * Vector3.up,
                rotation * Vector3.forward, viewer, sun, shapeDirections, shapeRippleValues, vertices, colors);
        }

        // BEGIN ShadeBillow
        // Runs for every vertex of every billow (tens of thousands a frame), so it works on plain floats:
        // KSP's runtime does not inline Unity's vector and colour methods, and calling them here made this
        // loop several times slower.
        private static void ShadeBillow(int first, Billow billow, Vector3 axisX, Vector3 axisY, Vector3 axisZ,
            Vector3 viewer, Vector3 sun, Vector3[] shapes, float[] ripples, Vector3[] outVertices, Color32[] outColors)
        {
            float radius = billow.Diameter * 0.5f;
            Vector3 view = (viewer - billow.Center).normalized;
            float xx = axisX.x, xy = axisX.y, xz = axisX.z;
            float yx = axisY.x, yy = axisY.y, yz = axisY.z;
            float zx = axisZ.x, zy = axisZ.y, zz = axisZ.z;
            float cx = billow.Center.x, cy = billow.Center.y, cz = billow.Center.z;
            float vx = view.x, vy = view.y, vz = view.z;
            float sx = sun.x, sy = sun.y, sz = sun.z;
            float baseR = billow.Color.r, baseG = billow.Color.g, baseB = billow.Color.b, baseA = billow.Color.a;
            float glow = billow.Glow, underlight = billow.Underlight;
            for (int i = 0; i < shapes.Length; i++)
            {
                float lx = shapes[i].x, ly = shapes[i].y, lz = shapes[i].z;
                float dx = xx * lx + yx * ly + zx * lz;
                float dy = xy * lx + yy * ly + zy * lz;
                float dz = xz * lx + yz * ly + zz * lz;
                float ripple = ripples[i];
                float reach = radius * ripple;
                int v = first + i;
                outVertices[v].x = cx + dx * reach;
                outVertices[v].y = cy + dy * reach;
                outVertices[v].z = cz + dz * reach;

                float facing = dx * vx + dy * vy + dz * vz;
                facing = facing < 0f ? 0f : facing > 1f ? 1f : facing;

                // Sunlit cream on the sun side, cool blue-grey in shade, lumpy relief from the ripple.
                float diffuse = (dx * sx + dy * sy + dz * sz) * 0.5f + 0.5f;
                diffuse = diffuse < 0f ? 0f : diffuse > 1f ? 1f : diffuse;
                float lit = diffuse * (float)Math.Sqrt(diffuse) + (ripple - 1f) * 1.6f;
                lit = lit < 0f ? 0f : lit > 1f ? 1f : lit;
                if (underlight > 0f)
                {
                    float below = 0.35f - dy;
                    below = underlight * (below < 0f ? 0f : below > 1f ? 1f : below);
                    if (below > lit)
                        lit = below;
                }

                float ember = glow * (1f - 0.65f * lit);
                outColors[v].r = ToByte(baseR * (ShadowR + (LitR - ShadowR) * lit) + EmberR * ember);
                outColors[v].g = ToByte(baseG * (ShadowG + (LitG - ShadowG) * lit) + EmberG * ember);
                outColors[v].b = ToByte(baseB * (ShadowB + (LitB - ShadowB) * lit) + EmberB * ember);
                // Soft edges: clear where the surface turns away from the viewer.
                outColors[v].a = ToByte(baseA * facing * facing * (3f - 2f * facing));
            }
        }

        private static byte ToByte(float x) => x <= 0f ? (byte)0 : x >= 1f ? (byte)255 : (byte)(x * 255f + 0.5f);
        // END ShadeBillow

        private void BuildShape()
        {
            shape.Add(Vector3.up);
            shapeUv.Add(new Vector2(0.5f, 1f));
            for (int ring = 1; ring < Bands; ring++)
            {
                float fraction = (float)ring / Bands;
                float latitude = Mathf.PI * fraction;
                float height = Mathf.Cos(latitude);
                float radius = Mathf.Sin(latitude);
                for (int side = 0; side < Sides; side++)
                {
                    float turn = (float)side / Sides;
                    float angle = 2f * Mathf.PI * turn;
                    shape.Add(new Vector3(radius * Mathf.Cos(angle), height, radius * Mathf.Sin(angle)));
                    shapeUv.Add(new Vector2(turn, 1f - fraction));
                }
            }
            int bottom = shape.Count;
            shape.Add(Vector3.down);
            shapeUv.Add(new Vector2(0.5f, 0f));

            foreach (Vector3 sample in shape)
                shapeRipples.Add(1f + 0.15f * Mathf.Sin(8f * sample.x + 4f * sample.y)
                    + 0.10f * Mathf.Cos(8f * sample.z - 5f * sample.y));

            for (int side = 0; side < Sides; side++)
            {
                int next = (side + 1) % Sides;
                AddFace(0, 1 + next, 1 + side);
                for (int ring = 0; ring < Bands - 2; ring++)
                {
                    int upper = 1 + ring * Sides;
                    int lower = upper + Sides;
                    AddFace(upper + side, upper + next, lower + side);
                    AddFace(upper + next, lower + next, lower + side);
                }
                int last = 1 + (Bands - 2) * Sides;
                AddFace(bottom, last + side, last + next);
            }
        }

        private void AddFace(int a, int b, int c)
        {
            faces.Add(a);
            faces.Add(b);
            faces.Add(c);
        }

        internal void Release()
        {
            UnityEngine.Object.Destroy(mesh);
        }
    }
}

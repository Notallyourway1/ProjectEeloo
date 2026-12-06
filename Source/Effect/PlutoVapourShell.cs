using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEeloo
{
    // A cloud of condensed vapour drawn as nested see-through shells (see EelooVapourField):
    // swept back for the cone around the missile, flat for the ring left at the sound barrier. All of it
    // is one colour, so the layers need no sorting. The caller places and turns the object; +y is the
    // flight direction.
    //
    // A textured shell takes its opacity from a generated cloud-noise texture (EelooVapourTexture) that
    // drifts back along the cone, so the vapour shows wisps and thick patches instead of smooth glass. A
    // plain one is the older look: smooth shells with only the patchiness worked out per vertex.
    internal sealed class EelooVapourShell
    {
        private const int Segments = 56;
        private const int Rows = 11;
        // A multiple of the finest noise layer's cells, so the texture tiles exactly.
        private const int TextureSize = 96;
        private const int TextureSeed = 17;
        private const double TextureDepthBoost = 1.4;

        private static Material texturedMaterial, plainMaterial;
        private static Texture2D cloudTexture;
        // KSP has no suitable shader: found out once, not looked for again every frame.
        private static bool noShader;

        private readonly GameObject node;
        private readonly Mesh mesh;
        private readonly bool textured;
        private readonly Vector3[] vertices = new Vector3[EelooShockLook.Layers * Rows * Segments];
        private readonly Color32[] colors = new Color32[EelooShockLook.Layers * Rows * Segments];
        private readonly Vector2[] uvs;
        private readonly EelooVapourField field = new EelooVapourField(Segments, Rows);

        public Transform Transform => node.transform;

        // Null if KSP has no suitable see-through shader.
        internal static EelooVapourShell Create(string name, bool textured)
        {
            if (noShader)
                return null;

            Material wanted = textured ? TexturedMaterial() : PlainMaterial();
            if (wanted == null)
            {
                noShader = true;
                Debug.Log("[ProjectPluto] No see-through shader found: the vapour cone and ring are not drawn.");
                return null;
            }
            return new EelooVapourShell(name, wanted, textured);
        }

        private static Shader FindShader() =>
            Shader.Find("Sprites/Default") ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended");

        private static Material PlainMaterial()
        {
            if (plainMaterial == null)
            {
                Shader shader = FindShader();
                if (shader == null)
                    return null;
                plainMaterial = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            }
            return plainMaterial;
        }

        private static Material TexturedMaterial()
        {
            if (texturedMaterial == null)
            {
                Shader shader = FindShader();
                if (shader == null)
                    return null;
                texturedMaterial = new Material(shader) { mainTexture = CloudTexture() };
            }
            return texturedMaterial;
        }

        // White, with the noise as its opacity. Made once; KSP can drop it when it clears unused assets, so
        // it is checked every time a shell is made.
        private static Texture2D CloudTexture()
        {
            if (cloudTexture == null)
            {
                byte[] density = EelooVapourTexture.Density(TextureSize, TextureSeed);
                var pixels = new Color32[density.Length];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, density[i]);
                cloudTexture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true)
                {
                    name = "Eeloo vapour noise",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear
                };
                cloudTexture.SetPixels32(pixels);
                cloudTexture.Apply(true, true);
            }
            return cloudTexture;
        }

        private EelooVapourShell(string name, Material material, bool textured)
        {
            this.textured = textured;
            node = new GameObject(name);
            mesh = new Mesh { name = name, vertices = vertices, colors32 = colors };
            mesh.MarkDynamic();
            mesh.triangles = Triangles();
            if (textured)
            {
                uvs = new Vector2[vertices.Length];
                mesh.uv = uvs;
            }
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
            // The noise averages about two thirds opaque, so the cloud is made thicker to look as dense.
            field.Fill(innerRadius, outerRadius, halfAngleDeg, textured ? depth * TextureDepthBoost : depth, time,
                new EelooVec(viewerLocal.x, viewerLocal.y, viewerLocal.z));
            byte red = (byte)(245 * brightness), green = (byte)(250 * brightness), blue = (byte)(255 * brightness);
            for (int v = 0; v < vertices.Length; v++)
            {
                vertices[v] = new Vector3(field.X[v], field.Y[v], field.Z[v]);
                colors[v] = new Color32(red, green, blue, field.Alpha[v]);
            }
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            if (textured)
            {
                for (int v = 0; v < uvs.Length; v++)
                    uvs[v] = new Vector2(field.U[v], field.V[v]);
                mesh.uv = uvs;
            }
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
            if (mesh != null)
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

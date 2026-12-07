using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Greyvine
{
    /// <summary>
    /// Fabrique de modèles 3D low-poly en code : primitives Unity (cube, sphère, capsule, cylindre)
    /// et maillages à facettes générés (icosaèdre, cône). Aucun asset à importer.
    /// Les matériaux sont partagés par couleur pour limiter les draw calls.
    /// </summary>
    public static class ModelFactory
    {
        public enum Shape { Cube, Sphere, Capsule, Cylinder, Ico, IcoSmooth, Cone }

        /// <summary>Matériau de base (URP Lit), créé par le menu Greyvine. Cloné pour chaque couleur.</summary>
        public static Material BaseMaterial;

        static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        static readonly Dictionary<Shape, Mesh> meshes = new Dictionary<Shape, Mesh>();

        // ------------------------------------------------------------ Matériaux
        public static Material Lit(Color color)
        {
            if (materials.TryGetValue(color, out var m) && m) return m;
            if (!BaseMaterial)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                BaseMaterial = new Material(shader);
            }
            m = new Material(BaseMaterial) { name = "Lit_" + ColorUtility.ToHtmlStringRGB(color) };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            materials[color] = m;
            return m;
        }

        /// <summary>Matériau texturé (non partagé), pour les façades dont la répétition dépend de la taille.</summary>
        public static Material Textured(Texture2D texture, Vector2 tiling)
        {
            var m = new Material(Lit(Color.white)) { name = "Facade" };
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", texture); m.SetTextureScale("_BaseMap", tiling); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", texture); m.SetTextureScale("_MainTex", tiling); }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
            return m;
        }

        /// <summary>
        /// Texture de façade dessinée pixel par pixel : béton taché de coulures, fenêtres sombres,
        /// certaines brisées, d'autres condamnées par des planches. Un motif = 2 x 2 unités.
        /// </summary>
        public static Texture2D FacadeTexture(Color concrete, Color stain, int seed)
        {
            const int S = 64;
            var rng = new System.Random(seed);
            var px = new Color32[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = concrete;

            void Fill(int x0, int y0, int w, int h, Color c, float alpha = 1f)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(S, y0 + h); y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(S, x0 + w); x++)
                        px[y * S + x] = Color.Lerp(px[y * S + x], c, alpha);
            }

            for (int i = 0; i < 8; i++)   // coulures verticales
                Fill(rng.Next(S), rng.Next(S / 2), 1 + rng.Next(4), 16 + rng.Next(40), stain, 0.15f + (float)rng.NextDouble() * 0.15f);

            var window = new Color(0.11f, 0.12f, 0.12f);
            for (int r = 0; r < 2; r++)
            {
                for (int k = 0; k < 2; k++)
                {
                    int wx = 7 + k * 32, wy = 8 + r * 32;
                    Fill(wx - 1, wy - 3, 20, 2, new Color(0f, 0f, 0f), 0.35f);      // appui de fenêtre
                    Fill(wx, wy, 18, 21, window);
                    double roll = rng.NextDouble();
                    if (roll < 0.25)
                        for (int j = 0; j < 4; j++) Fill(wx - 1, wy + 2 + j * 5, 20, 3, Palette.Wood);   // planches
                    else if (roll < 0.5)
                        for (int n = 0; n < 12; n++) Fill(wx, wy + 20 - n, 12 - n, 1, new Color(0.78f, 0.82f, 0.8f), 0.35f); // vitre brisée
                }
            }

            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------ Maillages
        public static Mesh GetMesh(Shape shape)
        {
            if (meshes.TryGetValue(shape, out var mesh) && mesh) return mesh;
            switch (shape)
            {
                case Shape.Cube: mesh = Builtin(PrimitiveType.Cube); break;
                case Shape.Sphere: mesh = Builtin(PrimitiveType.Sphere); break;
                case Shape.Capsule: mesh = Builtin(PrimitiveType.Capsule); break;
                case Shape.Cylinder: mesh = Builtin(PrimitiveType.Cylinder); break;
                case Shape.Ico: mesh = Icosphere(0); break;
                case Shape.IcoSmooth: mesh = Icosphere(1); break;
                default: mesh = Cone(6); break;
            }
            meshes[shape] = mesh;
            return mesh;
        }

        static Mesh Builtin(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            return mesh;
        }

        /// <summary>Icosaèdre de rayon 0.5, subdivisé « level » fois, à facettes plates.</summary>
        static Mesh Icosphere(int level)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int l = 0; l < level; l++)
            {
                var next = new List<int>();
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (cache.TryGetValue(key, out int i)) return i;
                    v.Add((v[a] + v[b]) * 0.5f);
                    cache[key] = v.Count - 1;
                    return v.Count - 1;
                }
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = next;
            }
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized * 0.5f;
            return Flat(v, f, "Ico" + level);
        }

        /// <summary>Cône de hauteur 1 et de rayon 0.5, centré, pointe vers le haut.</summary>
        static Mesh Cone(int sides)
        {
            var v = new List<Vector3> { new Vector3(0f, 0.5f, 0f), new Vector3(0f, -0.5f, 0f) };
            var f = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                v.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = 2 + i, b = 2 + (i + 1) % sides;
                f.AddRange(new[] { 0, b, a, 1, a, b });
            }
            return Flat(v, f, "Cone");
        }

        /// <summary>
        /// Duplique les sommets par triangle pour obtenir l'effet facettes du low-poly.
        /// Les formes sont convexes et centrées : on oriente chaque triangle pour que sa normale pointe vers l'extérieur.
        /// </summary>
        static Mesh Flat(List<Vector3> v, List<int> f, string name)
        {
            var verts = new Vector3[f.Count];
            var tris = new int[f.Count];
            for (int i = 0; i < f.Count; i += 3)
            {
                Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (b, c) = (c, b);
                verts[i] = a; verts[i + 1] = b; verts[i + 2] = c;
                tris[i] = i; tris[i + 1] = i + 1; tris[i + 2] = i + 2;
            }
            var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------ Assemblage
        /// <summary>Ajoute une pièce au modèle. Le cylindre Unity fait 2 de haut : on le ramène à 1 (la capsule garde 2 de haut, comme dans l'aperçu web).</summary>
        public static MeshRenderer Part(Transform parent, Shape shape, Color color, Vector3 pos, Vector3 scale,
                                        bool castShadow = true, string name = null)
        {
            var go = new GameObject(name ?? shape.ToString());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            if (shape == Shape.Cylinder) scale.y *= 0.5f;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = GetMesh(shape);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Lit(color);
            mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return mr;
        }

        public static MeshRenderer Part(Transform parent, Shape shape, Color color, Vector3 pos, float size, bool castShadow = true)
            => Part(parent, shape, color, pos, Vector3.one * size, castShadow);

        public static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}

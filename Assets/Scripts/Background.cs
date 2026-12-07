using System.Collections.Generic;
using UnityEngine;
using Shape = Greyvine.ModelFactory.Shape;

namespace Greyvine
{
    /// <summary>
    /// Décor 3D qui défile vers la caméra : une avenue morte que la végétation a reprise.
    /// Immeubles en ruine couverts de lierre, voitures rouillées, lampadaires tombés, barils qui brûlent,
    /// barricades, chaussée fissurée et cendres qui flottent. Tout est généré en code.
    /// </summary>
    public class Background
    {
        const float DashSpacing = 3.4f;
        const int DashCount = 16;
        const float FarZ = 40f, NearZ = -16f;
        const float RowStart = -18f, RowEnd = 50f;

        class Row { public readonly List<Transform> Buildings = new List<Transform>(); public float Length; }
        class AshMote { public Transform T; public float Fall, Phase; }

        readonly Transform root;
        readonly List<Transform> dashes = new List<Transform>();
        readonly List<Transform> props = new List<Transform>();
        readonly List<Transform> details = new List<Transform>();
        readonly List<Transform> flames = new List<Transform>();
        readonly List<AshMote> ash = new List<AshMote>();
        readonly Row[] rows = { new Row(), new Row() };
        readonly Texture2D[] facades;
        float time;

        static Color Vine => Palette.Vines[Random.Range(0, Palette.Vines.Length)];

        public Background(Transform parent)
        {
            root = ModelFactory.Group("Background", parent);
            facades = new[]
            {
                ModelFactory.FacadeTexture(Palette.Hex(0x8c8981), Palette.Hex(0x3a3a34), 1),
                ModelFactory.FacadeTexture(Palette.Hex(0x9b9080), Palette.Hex(0x4a3e30), 2),
                ModelFactory.FacadeTexture(Palette.Hex(0x7c5a4a), Palette.Hex(0x3a2820), 3),
                ModelFactory.FacadeTexture(Palette.Hex(0x6f7470), Palette.Hex(0x2e3230), 4),
            };

            ModelFactory.Part(root, Shape.Cube, Palette.Grass, new Vector3(0f, -0.5f, 15f), new Vector3(80f, 1f, 90f), false);
            ModelFactory.Part(root, Shape.Cube, Palette.Road, new Vector3(0f, -0.48f, 15f), new Vector3(6.4f, 1f, 90f), false);
            for (int s = -1; s <= 1; s += 2)
            {
                ModelFactory.Part(root, Shape.Cube, Palette.Sidewalk, new Vector3(s * 4.1f, -0.38f, 15f), new Vector3(1.6f, 1f, 90f), false);
                ModelFactory.Part(root, Shape.Cube, Palette.Curb, new Vector3(s * 3.3f, -0.36f, 15f), new Vector3(0.2f, 1f, 90f), false);
            }

            for (int i = 0; i < DashCount; i++)
            {
                var d = ModelFactory.Part(root, Shape.Cube, Palette.RoadLine, Vector3.zero, new Vector3(0.16f, 0.04f, 1.3f), false).transform;
                d.gameObject.SetActive(Random.value > 0.3f);   // marquage effacé par endroits
                dashes.Add(d);
            }

            for (int r = 0; r < 2; r++)
            {
                float side = r == 0 ? -1f : 1f;
                float z = RowStart;
                while (z < RowEnd)
                {
                    var b = MakeBuilding(side, out float depth);
                    z += depth * 0.5f;
                    b.localPosition = new Vector3(b.localPosition.x, 0f, z);
                    z += depth * 0.5f + Random.Range(0.3f, 1.8f);
                    rows[r].Buildings.Add(b);
                }
                rows[r].Length = z - RowStart;
            }

            for (int i = 0; i < 14; i++)
            {
                var p = MakeProp();
                PlaceProp(p, Random.Range(NearZ, FarZ));
                props.Add(p);
            }
            for (int i = 0; i < 18; i++)
            {
                var d = MakeDetail();
                d.localPosition = new Vector3(Random.Range(-2.8f, 2.8f), 0f, Random.Range(NearZ, FarZ));
                details.Add(d);
            }
            for (int i = 0; i < 140; i++)
            {
                var m = new AshMote
                {
                    T = ModelFactory.Part(root, Shape.Cube, Palette.Ash, Vector3.zero, 0.06f, false).transform,
                    Fall = 0.3f + (i % 5) * 0.08f, Phase = i
                };
                m.T.localPosition = new Vector3(Random.Range(-11f, 11f), Random.Range(0f, 10f), Random.Range(NearZ, FarZ));
                ash.Add(m);
            }
        }

        // ------------------------------------------------------------ Immeubles
        Transform MakeBuilding(float side, out float depth)
        {
            var g = ModelFactory.Group("Building", root);
            float w = Random.Range(3f, 5.5f), d = Random.Range(3f, 5.5f), h = Random.Range(3f, 10f);
            depth = d;

            var body = ModelFactory.Part(g, Shape.Cube, Color.white, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d));
            body.sharedMaterial = ModelFactory.Textured(facades[Random.Range(0, facades.Length)], new Vector2(d * 0.5f, h * 0.5f));
            ModelFactory.Part(g, Shape.Cube, Palette.Roof, new Vector3(0f, h + 0.02f, 0f), new Vector3(w + 0.05f, 0.06f, d + 0.05f));

            // sommet effondré : blocs cassés et une dalle qui penche
            for (int i = 0; i < 3; i++)
            {
                float bw = w * Random.Range(0.2f, 0.55f), bh = Random.Range(0.4f, 1.8f);
                ModelFactory.Part(g, Shape.Cube, Palette.Concrete,
                    new Vector3(Random.Range(-0.5f, 0.5f) * (w - bw), h + bh * 0.5f, Random.Range(-0.5f, 0.5f) * (d - bw)), new Vector3(bw, bh, bw));
            }
            var slab = ModelFactory.Part(g, Shape.Cube, Palette.Concrete, new Vector3(0f, h + 0.2f, d * 0.3f), new Vector3(w * 0.8f, 0.15f, d * 0.4f));
            slab.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);

            // lierre qui grimpe sur la façade côté route
            float face = -side * w * 0.5f;
            int columns = Random.Range(3, 7);
            for (int i = 0; i < columns; i++)
            {
                float z = Random.Range(-0.5f, 0.5f) * d, top = Random.Range(0f, h * 0.9f);
                for (float y = 0.4f; y < top; y += 0.7f)
                    ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(face - side * 0.05f, y, z + Random.Range(-0.15f, 0.15f)), Random.Range(0.55f, 0.9f));
            }
            ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(face - side * 0.3f, 0.35f, Random.Range(-0.5f, 0.5f) * d), new Vector3(1.2f, 0.8f, 1.6f));

            g.localPosition = new Vector3(side * (5.1f + w * 0.5f + Random.Range(0f, 0.8f)), 0f, 0f);
            return g;
        }

        // ------------------------------------------------------------ Accessoires près de la route
        Transform MakeProp()
        {
            var g = ModelFactory.Group("Prop", root);
            float k = Random.value;
            if (k < 0.3f)
            {
                // voiture rouillée, vitres éclatées, envahie par les plantes
                var c = Palette.CarColors[Random.Range(0, Palette.CarColors.Length)];
                ModelFactory.Part(g, Shape.Cube, c, new Vector3(0f, 0.4f, 0f), new Vector3(1.1f, 0.5f, 2f));
                ModelFactory.Part(g, Shape.Cube, c, new Vector3(0f, 0.8f, -0.1f), new Vector3(0.95f, 0.4f, 1.1f));
                ModelFactory.Part(g, Shape.Cube, Palette.Glass, new Vector3(0f, 0.8f, 0.46f), new Vector3(0.85f, 0.3f, 0.05f), false);
                var hood = ModelFactory.Part(g, Shape.Cube, Palette.Rust, new Vector3(0.2f, 0.66f, 0.5f), new Vector3(0.5f, 0.05f, 0.4f));
                hood.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                foreach (var w in new[] { new Vector2(-0.55f, 0.6f), new Vector2(0.55f, -0.6f), new Vector2(-0.55f, -0.6f) })
                {
                    var wheel = ModelFactory.Part(g, Shape.Cylinder, Palette.Tire, new Vector3(w.x, 0.2f, w.y), new Vector3(0.4f, 0.15f, 0.4f));
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
                ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(0.35f, 1f, -0.5f), 0.7f);
                ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(-0.5f, 0.3f, 0.8f), 0.6f);
            }
            else if (k < 0.45f)
            {
                // lampadaire tombé
                var pole = ModelFactory.Part(g, Shape.Cylinder, Palette.Metal, new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 3.2f, 0.12f));
                pole.transform.localRotation = Quaternion.Euler(0f, 0f, 85f);
                ModelFactory.Part(g, Shape.Cube, Palette.Metal, new Vector3(-1.6f, 0.18f, 0f), new Vector3(0.5f, 0.15f, 0.25f));
                ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(0.6f, 0.2f, 0.1f), 0.5f);
            }
            else if (k < 0.6f)
            {
                // baril qui brûle
                ModelFactory.Part(g, Shape.Cylinder, Palette.Barrel, new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.8f, 0.5f));
                ModelFactory.Part(g, Shape.Cylinder, Palette.Hex(0x3a2418), new Vector3(0f, 0.82f, 0f), new Vector3(0.52f, 0.06f, 0.52f), false);
                flames.Add(ModelFactory.Part(g, Shape.Cone, Palette.Fire, new Vector3(0f, 1.1f, 0f), new Vector3(0.38f, 0.6f, 0.38f), false).transform);
                flames.Add(ModelFactory.Part(g, Shape.Cone, Palette.FireCore, new Vector3(0.05f, 1f, 0.02f), new Vector3(0.2f, 0.35f, 0.2f), false).transform);
            }
            else if (k < 0.75f)
            {
                // barricade de fortune : sacs de sable et planches
                for (int i = -1; i <= 1; i++)
                {
                    var bag = ModelFactory.Part(g, Shape.Capsule, Palette.Sandbag, new Vector3(i * 0.45f, 0.18f, 0f), new Vector3(0.22f, 0.12f, 0.2f));
                    bag.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
                ModelFactory.Part(g, Shape.Cube, Palette.Wood, new Vector3(0f, 0.55f, 0f), new Vector3(1.6f, 0.12f, 0.08f)).transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
                ModelFactory.Part(g, Shape.Cube, Palette.Wood, new Vector3(0f, 0.75f, 0.05f), new Vector3(1.5f, 0.12f, 0.08f)).transform.localRotation = Quaternion.Euler(0f, 0f, -11f);
            }
            else if (k < 0.88f)
            {
                // arbre qui a percé le bitume
                ModelFactory.Part(g, Shape.Cylinder, Palette.Trunk, new Vector3(0f, 0.8f, 0f), new Vector3(0.22f, 1.6f, 0.22f));
                ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(0f, 2f, 0f), new Vector3(1.7f, 1.4f, 1.7f));
                ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(0.5f, 1.6f, 0.3f), 1f);
                ModelFactory.Part(g, Shape.Ico, Palette.RubbleDark, new Vector3(0.3f, 0.1f, 0.2f), new Vector3(0.6f, 0.2f, 0.5f));
            }
            else
            {
                // tas de gravats
                ModelFactory.Part(g, Shape.Ico, Palette.Rubble, new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.8f));
                ModelFactory.Part(g, Shape.Ico, Palette.Sidewalk, new Vector3(0.5f, 0.18f, 0.3f), 0.5f);
                ModelFactory.Part(g, Shape.Cube, Palette.RubbleDark, new Vector3(-0.3f, 0.12f, 0.4f), new Vector3(0.7f, 0.1f, 0.3f)).transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
                ModelFactory.Part(g, Shape.Ico, Vine, new Vector3(-0.45f, 0.3f, -0.2f), 0.6f);
            }
            return g;
        }

        static void PlaceProp(Transform t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            t.localPosition = new Vector3(side * Random.Range(3.7f, 4.7f), 0.12f, z);
            t.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        // ------------------------------------------------------------ Chaussée
        Transform MakeDetail()
        {
            var g = ModelFactory.Group("RoadDetail", root);
            float k = Random.value;
            if (k < 0.4f)
            {
                // fissure en zigzag
                Vector3 p = Vector3.zero;
                for (int i = 0; i < 4; i++)
                {
                    float len = Random.Range(0.4f, 0.9f), a = Random.Range(-0.8f, 0.8f);
                    var seg = ModelFactory.Part(g, Shape.Cube, Palette.Crack, p + new Vector3(0f, 0.015f, 0f), new Vector3(0.05f, 0.03f, len), false);
                    seg.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                    p += new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * len;
                }
            }
            else if (k < 0.7f)
            {
                // plaque de mousse
                for (int i = 0; i < 3; i++)
                    ModelFactory.Part(g, Shape.Ico, Palette.Moss, new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f)),
                                      new Vector3(Random.Range(0.5f, 1f), 0.08f, Random.Range(0.5f, 1f)), false);
            }
            else
            {
                // touffe d'herbe sortie d'une fissure
                for (int i = 0; i < 4; i++)
                {
                    var blade = ModelFactory.Part(g, Shape.Cone, Vine, new Vector3(Random.Range(-0.15f, 0.15f), 0.15f, Random.Range(-0.15f, 0.15f)),
                                                  new Vector3(0.12f, Random.Range(0.3f, 0.5f), 0.12f), false);
                    blade.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-17f, 17f));
                }
            }
            g.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            return g;
        }

        /// <summary>Fait défiler le décor vers la caméra (vers les Z négatifs).</summary>
        public void Tick(float scroll, float dt, float speed)
        {
            time += dt;
            float v = speed * 2.5f * dt;

            for (int i = 0; i < dashes.Count; i++)
                dashes[i].localPosition = new Vector3(0f, 0.02f, FarZ - Mathf.Repeat(i * DashSpacing + scroll * 2.5f, DashCount * DashSpacing));

            foreach (var row in rows)
            {
                foreach (var b in row.Buildings)
                {
                    var p = b.localPosition;
                    p.z -= v;
                    if (p.z < RowStart - 6f) p.z += row.Length;
                    b.localPosition = p;
                }
            }

            foreach (var t in props)
            {
                var p = t.localPosition;
                p.z -= v;
                if (p.z < NearZ) PlaceProp(t, FarZ);
                else t.localPosition = p;
            }

            foreach (var t in details)
            {
                var p = t.localPosition;
                p.z -= v;
                if (p.z < NearZ) p.z += FarZ - NearZ;
                t.localPosition = p;
            }

            foreach (var m in ash)
            {
                var p = m.T.localPosition;
                p.y -= m.Fall * dt;
                p.x += Mathf.Sin(scroll + m.Phase) * dt * 0.2f;
                p.z -= v;
                if (p.y < 0f || p.z < NearZ + 4f) p = new Vector3(Random.Range(-11f, 11f), Random.Range(6f, 10f), Random.Range(0f, FarZ));
                m.T.localPosition = p;
            }

            for (int i = 0; i < flames.Count; i++)
            {
                var s = flames[i].localScale;
                float k = 1f + Mathf.Sin(time * 16f + i * 1.7f) * 0.15f + Random.value * 0.08f;
                flames[i].localScale = new Vector3(s.x, (i % 2 == 1 ? 0.35f : 0.6f) * k, s.z);
            }
        }
    }
}

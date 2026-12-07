using System.Collections.Generic;
using UnityEngine;
using Shape = LastRedemption.ModelFactory.Shape;

namespace LastRedemption
{
    /// <summary>
    /// Décor 3D qui défile vers la caméra : route, marquage, trottoirs, arbres, voitures abandonnées
    /// et gravats envahis par la végétation. Tout est généré en code.
    /// </summary>
    public class Background
    {
        const float DashSpacing = 3f;
        const int DashCount = 16;
        const float FarZ = 36f, NearZ = -16f;

        readonly Transform root;
        readonly List<Transform> dashes = new List<Transform>();
        readonly List<Transform> decor = new List<Transform>();

        public Background(Transform parent)
        {
            root = ModelFactory.Group("Background", parent);
            ModelFactory.Part(root, Shape.Cube, Palette.Grass, new Vector3(0f, -0.5f, 10f), new Vector3(60f, 1f, 80f), false);
            ModelFactory.Part(root, Shape.Cube, Palette.Road, new Vector3(0f, -0.48f, 10f), new Vector3(6.4f, 1f, 80f), false);
            for (int s = -1; s <= 1; s += 2)
                ModelFactory.Part(root, Shape.Cube, Palette.Curb, new Vector3(s * 3.3f, 0f, 10f), new Vector3(0.35f, 0.25f, 80f), false);
            for (int i = 0; i < DashCount; i++)
                dashes.Add(ModelFactory.Part(root, Shape.Cube, Palette.RoadLine, Vector3.zero, new Vector3(0.18f, 0.05f, 1.3f), false).transform);
            for (int i = 0; i < 22; i++)
            {
                var d = MakeDecor();
                Place(d, Random.Range(NearZ, FarZ));
                decor.Add(d);
            }
        }

        Transform MakeDecor()
        {
            var g = ModelFactory.Group("Decor", root);
            float k = Random.value;
            if (k < 0.45f)
            {
                // arbre low-poly
                ModelFactory.Part(g, Shape.Cylinder, Palette.Trunk, new Vector3(0f, 0.5f, 0f), new Vector3(0.25f, 1f, 0.25f));
                ModelFactory.Part(g, Shape.Ico, Palette.Leaves[Random.Range(0, Palette.Leaves.Length)], new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 1.5f, 1.6f));
            }
            else if (k < 0.75f)
            {
                // voiture abandonnée, que la végétation reprend
                var c = Palette.CarColors[Random.Range(0, Palette.CarColors.Length)];
                ModelFactory.Part(g, Shape.Cube, c, new Vector3(0f, 0.4f, 0f), new Vector3(1.1f, 0.5f, 2f));
                ModelFactory.Part(g, Shape.Cube, c, new Vector3(0f, 0.8f, -0.1f), new Vector3(0.95f, 0.4f, 1.1f));
                ModelFactory.Part(g, Shape.Cube, Palette.Glass, new Vector3(0f, 0.8f, 0.46f), new Vector3(0.85f, 0.3f, 0.05f), false);
                foreach (var w in new[] { new Vector2(-0.55f, -0.6f), new Vector2(0.55f, -0.6f), new Vector2(-0.55f, 0.6f), new Vector2(0.55f, 0.6f) })
                {
                    var wheel = ModelFactory.Part(g, Shape.Cylinder, Palette.Tire, new Vector3(w.x, 0.2f, w.y), new Vector3(0.4f, 0.15f, 0.4f));
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
                ModelFactory.Part(g, Shape.Ico, Palette.Leaves[0], new Vector3(0.4f, 1f, -0.6f), 0.6f);
            }
            else
            {
                ModelFactory.Part(g, Shape.Ico, Palette.Rubble, new Vector3(0f, 0.25f, 0f), new Vector3(0.7f, 0.5f, 0.7f));
                ModelFactory.Part(g, Shape.Ico, Palette.RubbleDark, new Vector3(0.45f, 0.18f, -0.3f), 0.45f);
                ModelFactory.Part(g, Shape.Ico, Palette.Leaves[2], new Vector3(-0.4f, 0.3f, -0.3f), 0.7f);
            }
            return g;
        }

        static void Place(Transform t, float z)
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            t.localPosition = new Vector3(side * Random.Range(4.3f, 7.8f), 0f, z);
            t.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            t.localScale = Vector3.one * Random.Range(0.8f, 1.3f);
        }

        /// <summary>Fait défiler le décor vers la caméra (vers les Z négatifs).</summary>
        public void Tick(float scroll, float dt, float speed)
        {
            for (int i = 0; i < dashes.Count; i++)
                dashes[i].localPosition = new Vector3(0f, 0.03f, FarZ - Mathf.Repeat(i * DashSpacing + scroll * 2.5f, DashCount * DashSpacing));
            foreach (var d in decor)
            {
                var p = d.localPosition;
                p.z -= speed * 2.5f * dt;
                if (p.z < NearZ) Place(d, FarZ);
                else d.localPosition = p;
            }
        }
    }
}

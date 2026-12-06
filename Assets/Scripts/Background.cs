using System.Collections.Generic;
using UnityEngine;

namespace LastRedemption
{
    /// <summary>
    /// Décor qui défile : route envahie par la végétation, marquage au sol,
    /// voitures abandonnées, buissons et gravats. Tout est généré en code.
    /// </summary>
    public class Background
    {
        const float RoadHalfWidth = 2.9f;
        const float LineSpacing = 2f;

        readonly Transform root;
        readonly List<Transform> lines = new List<Transform>();
        readonly List<Transform> vines = new List<Transform>();
        readonly List<Transform> decor = new List<Transform>();
        float halfH;

        public Background(Transform parent)
        {
            root = new GameObject("Background").transform;
            root.SetParent(parent, false);
            SpriteFactory.CreateScaled("Grass", SpriteFactory.Square, Palette.Grass, Vector2.zero, new Vector2(40f, 60f), -20, root);
            SpriteFactory.CreateScaled("Road", SpriteFactory.Square, Palette.Road, Vector2.zero, new Vector2(RoadHalfWidth * 2f, 60f), -19, root);
            SpriteFactory.CreateScaled("EdgeL", SpriteFactory.Square, Palette.RoadEdge, new Vector2(-RoadHalfWidth, 0f), new Vector2(0.15f, 60f), -18, root);
            SpriteFactory.CreateScaled("EdgeR", SpriteFactory.Square, Palette.RoadEdge, new Vector2(RoadHalfWidth, 0f), new Vector2(0.15f, 60f), -18, root);

            for (int i = 0; i < 14; i++)
                lines.Add(SpriteFactory.CreateScaled("Line", SpriteFactory.Square, Palette.RoadLine, Vector2.zero, new Vector2(0.12f, 1f), -17, root).transform);

            for (int i = 0; i < 24; i++)
            {
                float side = i % 2 == 0 ? -RoadHalfWidth : RoadHalfWidth;
                var v = SpriteFactory.Create("Vine", SpriteFactory.Circle, Palette.Vine, new Vector2(side + Random.Range(-0.2f, 0.2f), 0f),
                                             Random.Range(0.4f, 0.55f), -16, root).transform;
                vines.Add(v);
            }

            for (int i = 0; i < 16; i++) decor.Add(MakeDecor());
        }

        Transform MakeDecor()
        {
            var t = new GameObject("Decor").transform;
            t.SetParent(root, false);
            float r = Random.value;
            if (r < 0.35f)
            {
                var c = Palette.CarColors[Random.Range(0, Palette.CarColors.Length)];
                SpriteFactory.CreateScaled("Car", SpriteFactory.Square, c, Vector2.zero, new Vector2(0.9f, 1.6f), -15, t);
                var glass = new Color(0.08f, 0.12f, 0.12f, 0.8f);
                SpriteFactory.CreateScaled("Windshield", SpriteFactory.Square, glass, new Vector2(0f, 0.27f), new Vector2(0.7f, 0.35f), -14, t);
                SpriteFactory.CreateScaled("RearWindow", SpriteFactory.Square, glass, new Vector2(0f, -0.37f), new Vector2(0.7f, 0.25f), -14, t);
                SpriteFactory.Create("Vine", SpriteFactory.Circle, Palette.Vine, new Vector2(0.3f, -0.6f), 0.5f, -13, t);
            }
            else if (r < 0.7f)
            {
                SpriteFactory.Create("Bush", SpriteFactory.Circle, Palette.GrassDark, Vector2.zero, 1f, -15, t);
                SpriteFactory.Create("Bush", SpriteFactory.Circle, Palette.GrassDark, new Vector2(0.35f, -0.2f), 0.7f, -15, t);
                SpriteFactory.Create("Bush", SpriteFactory.Circle, Palette.Vine, new Vector2(-0.1f, 0.15f), 0.5f, -14, t);
            }
            else
            {
                var light = new Color(0.36f, 0.36f, 0.33f);
                SpriteFactory.CreateScaled("Rubble", SpriteFactory.Square, Palette.Rubble, new Vector2(-0.15f, 0f), new Vector2(0.5f, 0.4f), -15, t);
                SpriteFactory.CreateScaled("Rubble", SpriteFactory.Square, Palette.Rubble, new Vector2(0.27f, -0.2f), new Vector2(0.45f, 0.3f), -15, t);
                SpriteFactory.CreateScaled("Rubble", SpriteFactory.Square, light, new Vector2(0f, 0.25f), new Vector2(0.3f, 0.25f), -14, t);
            }
            Place(t, Random.Range(-10f, 10f));
            return t;
        }

        static void Place(Transform t, float y)
        {
            bool left = Random.value < 0.5f;
            float x = left ? Random.Range(-4.3f, -3.1f) : Random.Range(3.1f, 4.3f);
            t.localPosition = new Vector2(x, y);
            t.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f));
        }

        public void Resize(float halfHeight)
        {
            halfH = halfHeight;
            foreach (var d in decor) Place(d, Random.Range(-halfH - 1f, halfH + 1f));
        }

        /// <summary>Fait défiler le décor de « scroll » unités au total.</summary>
        public void Tick(float scroll, float dt, float speed)
        {
            float span = (halfH + 2f) * 2f;
            float top = halfH + 2f;

            for (int i = 0; i < lines.Count; i++)
            {
                float y = top - Mathf.Repeat(i * LineSpacing + scroll, lines.Count * LineSpacing);
                lines[i].localPosition = new Vector2(0f, y);
            }
            for (int i = 0; i < vines.Count; i++)
            {
                float y = top - Mathf.Repeat(i * 1.7f + scroll, span);
                var p = vines[i].localPosition;
                vines[i].localPosition = new Vector2(p.x, y);
            }
            foreach (var d in decor)
            {
                var p = (Vector2)d.localPosition;
                p.y -= speed * dt;
                if (p.y < -halfH - 1.5f) Place(d, halfH + 1.5f);
                else d.localPosition = p;
            }
        }
    }
}

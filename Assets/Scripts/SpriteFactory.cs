using System.Collections;
using UnityEngine;

namespace LastRedemption
{
    /// <summary>
    /// Génère les sprites en code (carré, cercle, anneau) : aucun asset à importer.
    /// Tu pourras remplacer par de vrais sprites plus tard.
    /// </summary>
    public static class SpriteFactory
    {
        public static Material Material;

        static Sprite square, circle, ring, heart;

        public static Sprite Square => square ? square : (square = Make(SquareTexture(8), 8));
        public static Sprite Circle => circle ? circle : (circle = Make(CircleTexture(128, 0f), 128));
        public static Sprite Ring => ring ? ring : (ring = Make(CircleTexture(128, 0.80f), 128));
        public static Sprite Heart => heart ? heart : (heart = Make(HeartTexture(96), 96));

        static Sprite Make(Texture2D t, int pixelsPerUnit) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);

        static Texture2D SquareTexture(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        static Texture2D CircleTexture(int size, float inner)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - half, y + 0.5f - half).magnitude / half;
                    float a = Mathf.Clamp01((1f - d) * half);
                    if (inner > 0f) a *= Mathf.Clamp01((d - inner) * half);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        /// <summary>Cœur dessiné par l'équation (x² + y² - 1)³ - x²y³ ≤ 0.</summary>
        static Texture2D HeartTexture(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int py = 0; py < size; py++)
            {
                for (int px = 0; px < size; px++)
                {
                    // 4 sous-échantillons pour lisser le bord
                    int inside = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        float x = ((px + 0.25f + (s % 2) * 0.5f) / size - 0.5f) * 2.6f;
                        float y = ((py + 0.25f + (s / 2) * 0.5f) / size - 0.45f) * 2.6f;
                        float a = x * x + y * y - 1f;
                        if (a * a * a - x * x * y * y * y <= 0f) inside++;
                    }
                    pixels[py * size + px] = new Color32(255, 255, 255, (byte)(inside * 255 / 4));
                }
            }
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        /// <summary>Rectangle ou ellipse : comme Create, mais avec une taille différente en X et en Y.</summary>
        public static SpriteRenderer CreateScaled(string name, Sprite sprite, Color color, Vector2 localPos,
                                                  Vector2 size, int order, Transform parent, float angle = 0f)
        {
            var sr = Create(name, sprite, color, localPos, 1f, order, parent);
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            return sr;
        }

        public static SpriteRenderer Create(string name, Sprite sprite, Color color, Vector2 localPos,
                                            float size, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size, size, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (Material) sr.sharedMaterial = Material;
            return sr;
        }
    }

    public static class Effects
    {
        /// <summary>Petit « pop » (grossit puis disparaît) avant de détruire l'objet.</summary>
        public static IEnumerator PopAndDestroy(Transform t, float duration)
        {
            if (!t) yield break;
            Vector3 start = t.localScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!t) yield break;
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float s = k < 0.4f ? Mathf.Lerp(1f, 1.5f, k / 0.4f) : Mathf.Lerp(1.5f, 0f, (k - 0.4f) / 0.6f);
                t.localScale = start * s;
                yield return null;
            }
            if (t) Object.Destroy(t.gameObject);
        }
    }
}

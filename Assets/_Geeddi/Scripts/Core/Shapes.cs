using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Placeholder art made in code: a square, a circle, a triangle and a sky gradient.
    /// Every sprite is 1 x 1 world unit, so transform.localScale is its size in units.
    /// Real art can replace these later without touching gameplay code.
    /// </summary>
    public static class Shapes
    {
        static Sprite square, circle, triangle;

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    var tex = NewTexture(4, 4, FilterMode.Point);
                    var px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(px);
                    tex.Apply(false, true);
                    square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                    square.name = "Square";
                }
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    const int n = 64;
                    var tex = NewTexture(n, n, FilterMode.Bilinear);
                    var px = new Color32[n * n];
                    float r = n * 0.5f;
                    for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                        float a = Mathf.Clamp01(r - d);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                    tex.SetPixels32(px);
                    tex.Apply(false, true);
                    circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                    circle.name = "Circle";
                }
                return circle;
            }
        }

        /// <summary>A triangle pointing up, with its base on the bottom edge.</summary>
        public static Sprite Triangle
        {
            get
            {
                if (triangle == null)
                {
                    const int n = 32;
                    var tex = NewTexture(n, n, FilterMode.Bilinear);
                    var px = new Color32[n * n];
                    for (int y = 0; y < n; y++)
                    {
                        float half = (1f - (y + 0.5f) / n) * n * 0.5f;
                        for (int x = 0; x < n; x++)
                        {
                            float d = Mathf.Abs(x + 0.5f - n * 0.5f);
                            float a = Mathf.Clamp01(half - d + 0.5f);
                            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                        }
                    }
                    tex.SetPixels32(px);
                    tex.Apply(false, true);
                    triangle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                    triangle.name = "Triangle";
                }
                return triangle;
            }
        }

        /// <summary>A vertical gradient, top colour first. The result is 1 x 1 unit.</summary>
        public static Sprite Gradient(Color[] topToBottom, float[] stops)
        {
            const int n = 128;
            var tex = NewTexture(1, n, FilterMode.Bilinear);
            var px = new Color[n];
            for (int y = 0; y < n; y++)
            {
                float t = 1f - y / (float)(n - 1);
                px[y] = Sample(topToBottom, stops, t);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f), n);
            s.name = "Gradient";
            return s;
        }

        static Color Sample(Color[] colors, float[] stops, float t)
        {
            if (colors == null || colors.Length == 0) return Color.black;
            if (colors.Length == 1) return colors[0];
            for (int i = 1; i < colors.Length; i++)
            {
                float a = StopAt(stops, colors.Length, i - 1), b = StopAt(stops, colors.Length, i);
                if (t <= b || i == colors.Length - 1)
                    return Color.Lerp(colors[i - 1], colors[i], Mathf.InverseLerp(a, b, t));
            }
            return colors[colors.Length - 1];
        }

        static float StopAt(float[] stops, int count, int i)
        {
            if (stops != null && stops.Length == count) return stops[i];
            return i / (float)(count - 1);
        }

        static Texture2D NewTexture(int w, int h, FilterMode filter)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = filter;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        /// <summary>Makes a child object that shows one sprite.</summary>
        public static SpriteRenderer Make(string name, Transform parent, Sprite sprite, Color color,
            Vector2 localPos, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }
    }
}

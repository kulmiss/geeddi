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

        static Material unlit;

        /// <summary>A plain material that ignores 2D lights, so the art looks the same on every phone.</summary>
        public static Material Unlit
        {
            get
            {
                if (unlit == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader != null) unlit = new Material(shader);
                }
                return unlit;
            }
        }

        static Sprite glow, darkness, rounded;

        /// <summary>A soft round light, brightest in the middle.</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null) glow = Radial("Glow", d => Mathf.Pow(Mathf.Clamp01(1f - d), 2f));
                return glow;
            }
        }

        /// <summary>Darkness with a clear hole in the middle. The clear part is 13% of the width across.</summary>
        public static Sprite Darkness
        {
            get
            {
                if (darkness == null) darkness = Radial("Darkness", d => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.13f, 0.38f, d)));
                return darkness;
            }
        }

        static Sprite Radial(string name, System.Func<float, float> alpha)
        {
            const int n = 128;
            var tex = NewTexture(n, n, FilterMode.Bilinear);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(Mathf.Sqrt(dx * dx + dy * dy))) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            s.name = name;
            return s;
        }

        /// <summary>A rounded box for buttons and panels. Use it with Image.Type.Sliced.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded == null)
                {
                    const int n = 64;
                    const float r = 22f;
                    var tex = NewTexture(n, n, FilterMode.Bilinear);
                    var px = new Color32[n * n];
                    for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - n * 0.5f) - (n * 0.5f - r));
                        float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - n * 0.5f) - (n * 0.5f - r));
                        float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                    tex.SetPixels32(px);
                    tex.Apply(false, true);
                    rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                        SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                    rounded.name = "Rounded";
                }
                return rounded;
            }
        }

        static Sprite bigCircle;

        /// <summary>A circle that stays sharp at a large size, for the sun and the moon.</summary>
        public static Sprite BigCircle
        {
            get
            {
                if (bigCircle == null) bigCircle = new Ink(-16f, -16f, 16f, 16f, 14f).Oval(0f, 0f, 15.9f, 15.9f).ToSprite("BigCircle");
                return bigCircle;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    const int n = 128;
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

        static readonly System.Collections.Generic.Dictionary<string, Sprite> gradients = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>A vertical gradient, top colour first. The result is 1 x 1 unit.</summary>
        public static Sprite Gradient(Color[] topToBottom, float[] stops)
        {
            string key = stops == null ? "even" : "";
            foreach (var c in topToBottom) key += ColorUtility.ToHtmlStringRGB(c);
            Sprite known;
            if (gradients.TryGetValue(key, out known) && known != null) return known;
            const int n = 128;
            var tex = NewTexture(n, n, FilterMode.Bilinear);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                float t = 1f - y / (float)(n - 1);
                Color c = Sample(topToBottom, stops, t);
                for (int x = 0; x < n; x++) px[y * n + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            s.name = "Gradient";
            gradients[key] = s;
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
            if (Unlit != null) sr.sharedMaterial = Unlit;
            return sr;
        }

        /// <summary>A colour from text such as "#ffb04f".</summary>
        public static Color Hex(string hex)
        {
            int n;
            if (hex == null || hex.Length != 7 || !int.TryParse(hex.Substring(1), System.Globalization.NumberStyles.HexNumber, null, out n))
                return Color.magenta;
            return new Color((n >> 16 & 255) / 255f, (n >> 8 & 255) / 255f, (n & 255) / 255f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// A tiny drawing board. It draws flat silhouettes into a white texture, and the
    /// SpriteRenderer adds the colour. Positions are in "ink pixels": 32 to one world unit,
    /// x to the right and y DOWN, with (0, 0) as the pivot (usually the feet).
    /// All of the game's art is drawn this way, so the app needs no image files.
    /// </summary>
    public class Ink
    {
        public const float PixelsPerUnit = 32f;

        readonly float left, top, scale;
        readonly int w, h;
        readonly float[] cover;
        float[] tone; // brightness of each point, made only when a drawing needs light and shade
        readonly List<Vector2> path = new List<Vector2>();
        readonly List<float> cuts = new List<float>();

        public Ink(float x0, float y0, float x1, float y1, float textureScale = 4f)
        {
            left = x0; top = y0; scale = textureScale;
            w = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) * scale));
            h = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) * scale));
            cover = new float[w * h];
        }

        void Put(int x, int y, float a)
        {
            int i = y * w + x;
            if (a > cover[i]) cover[i] = Mathf.Min(1f, a);
        }

        void Range(float x0, float y0, float x1, float y1, out int ax, out int ay, out int bx, out int by)
        {
            ax = Mathf.Clamp(Mathf.FloorToInt((x0 - left) * scale) - 1, 0, w);
            ay = Mathf.Clamp(Mathf.FloorToInt((y0 - top) * scale) - 1, 0, h);
            bx = Mathf.Clamp(Mathf.CeilToInt((x1 - left) * scale) + 1, 0, w);
            by = Mathf.Clamp(Mathf.CeilToInt((y1 - top) * scale) + 1, 0, h);
        }

        public Ink Oval(float cx, float cy, float rx, float ry, float turn = 0f)
        {
            float r = Mathf.Max(rx, ry), small = Mathf.Min(rx, ry), cs = Mathf.Cos(turn), sn = Mathf.Sin(turn);
            int ax, ay, bx, by;
            Range(cx - r, cy - r, cx + r, cy + r, out ax, out ay, out bx, out by);
            for (int y = ay; y < by; y++)
            for (int x = ax; x < bx; x++)
            {
                float px = left + (x + 0.5f) / scale - cx, py = top + (y + 0.5f) / scale - cy;
                float u = (px * cs + py * sn) / rx, v = (-px * sn + py * cs) / ry;
                float a = (1f - Mathf.Sqrt(u * u + v * v)) * small * scale + 0.5f;
                if (a > 0f) Put(x, y, a);
            }
            return this;
        }

        /// <summary>A line with round ends through the points x, y, x, y, ...</summary>
        public Ink Line(float width, params float[] p)
        {
            for (int i = 0; i + 3 < p.Length; i += 2) Segment(width, p[i], p[i + 1], p[i + 2], p[i + 3]);
            return this;
        }

        /// <summary>A curved line from (x0, y0) to (x1, y1), pulled toward (cx, cy).</summary>
        public Ink Curve(float width, float x0, float y0, float cx, float cy, float x1, float y1)
        {
            const int n = 10;
            Vector2 last = new Vector2(x0, y0);
            for (int i = 1; i <= n; i++)
            {
                Vector2 q = Quad(new Vector2(x0, y0), new Vector2(cx, cy), new Vector2(x1, y1), i / (float)n);
                Segment(width, last.x, last.y, q.x, q.y);
                last = q;
            }
            return this;
        }

        void Segment(float width, float x0, float y0, float x1, float y1)
        {
            float r = width * 0.5f, dx = x1 - x0, dy = y1 - y0, len = dx * dx + dy * dy;
            int ax, ay, bx, by;
            Range(Mathf.Min(x0, x1) - r, Mathf.Min(y0, y1) - r, Mathf.Max(x0, x1) + r, Mathf.Max(y0, y1) + r, out ax, out ay, out bx, out by);
            for (int y = ay; y < by; y++)
            for (int x = ax; x < bx; x++)
            {
                float px = left + (x + 0.5f) / scale, py = top + (y + 0.5f) / scale;
                float t = len > 0f ? Mathf.Clamp01(((px - x0) * dx + (py - y0) * dy) / len) : 0f;
                float ex = px - x0 - dx * t, ey = py - y0 - dy * t;
                float a = (r - Mathf.Sqrt(ex * ex + ey * ey)) * scale + 0.5f;
                if (a > 0f) Put(x, y, a);
            }
        }

        // ---------- light and shade ----------

        /// <summary>A soft patch without an edge, for mist and clouds.</summary>
        public Ink Soft(float cx, float cy, float rx, float ry, float strength)
        {
            int ax, ay, bx, by;
            Range(cx - rx, cy - ry, cx + rx, cy + ry, out ax, out ay, out bx, out by);
            for (int y = ay; y < by; y++)
            for (int x = ax; x < bx; x++)
            {
                float u = (left + (x + 0.5f) / scale - cx) / rx, v = (top + (y + 0.5f) / scale - cy) / ry;
                float d = 1f - u * u - v * v;
                if (d <= 0f) continue;
                int i = y * w + x;
                float a = d * d * strength;
                cover[i] = cover[i] + a * (1f - cover[i]);
            }
            return this;
        }

        /// <summary>
        /// Sunlight from the upper right: edges on that side keep the full colour and the rest is darker.
        /// body is the brightness of the unlit part. Call it after everything is drawn.
        /// </summary>
        public Ink Lit(float width, float body)
        {
            tone = new float[w * h];
            int by = Mathf.Max(1, Mathf.RoundToInt(width * scale)), bx = Mathf.Max(1, by * 2 / 3);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (cover[i] <= 0f) continue;
                float behind = 0f; // how much of the drawing lies between this point and the light
                if (y - by >= 0) behind = cover[(y - by) * w + Mathf.Min(w - 1, x + bx)];
                tone[i] = Mathf.Lerp(1f, body, behind);
            }
            return this;
        }

        /// <summary>Makes the lower part paler or darker, like haze over the land.</summary>
        public Ink Haze(float fromY, float toY, float bottom)
        {
            if (tone == null)
            {
                tone = new float[w * h];
                for (int i = 0; i < tone.Length; i++) tone[i] = 1f;
            }
            for (int y = 0; y < h; y++)
            {
                float t = Mathf.Lerp(1f, bottom, Mathf.InverseLerp(fromY, toY, top + (y + 0.5f) / scale));
                for (int x = 0; x < w; x++) tone[y * w + x] *= t;
            }
            return this;
        }

        // ---------- filled paths ----------

        public Ink Move(float x, float y) { path.Clear(); path.Add(new Vector2(x, y)); return this; }
        public Ink To(float x, float y) { path.Add(new Vector2(x, y)); return this; }

        public Ink Bend(float cx, float cy, float x, float y)
        {
            Vector2 a = path[path.Count - 1], c = new Vector2(cx, cy), b = new Vector2(x, y);
            for (int i = 1; i <= 8; i++) path.Add(Quad(a, c, b, i / 8f));
            return this;
        }

        /// <summary>Fills the path made with Move, To and Bend.</summary>
        public Ink Fill()
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < path.Count; i++)
            {
                x0 = Mathf.Min(x0, path[i].x); x1 = Mathf.Max(x1, path[i].x);
                y0 = Mathf.Min(y0, path[i].y); y1 = Mathf.Max(y1, path[i].y);
            }
            int ax, ay, bx, by;
            Range(x0, y0, x1, y1, out ax, out ay, out bx, out by);
            // Two lines through every row of points. Between each pair of crossings the path is filled.
            var hits = new int[bx - ax + 1];
            for (int y = ay; y < by; y++)
            {
                System.Array.Clear(hits, 0, hits.Length);
                for (int k = 0; k < 2; k++)
                {
                    float py = top + (y + 0.25f + 0.5f * k) / scale;
                    cuts.Clear();
                    for (int i = 0, j = path.Count - 1; i < path.Count; j = i++)
                    {
                        Vector2 a = path[i], b = path[j];
                        if ((a.y > py) != (b.y > py)) cuts.Add((b.x - a.x) * (py - a.y) / (b.y - a.y) + a.x);
                    }
                    cuts.Sort();
                    for (int c = 0; c + 1 < cuts.Count; c += 2)
                    {
                        // In half points, so each point can be half filled from the side.
                        int from = Mathf.CeilToInt(((cuts[c] - left) * scale - ax) * 2f - 0.5f);
                        int to = Mathf.CeilToInt(((cuts[c + 1] - left) * scale - ax) * 2f - 0.5f);
                        from = Mathf.Max(from, 0);
                        to = Mathf.Min(to, (bx - ax) * 2);
                        for (int q = from; q < to; q++) hits[q >> 1]++;
                    }
                }
                for (int x = ax; x < bx; x++) if (hits[x - ax] > 0) Put(x, y, hits[x - ax] * 0.25f);
            }
            return this;
        }

        public Ink Poly(params float[] p)
        {
            path.Clear();
            for (int i = 0; i + 1 < p.Length; i += 2) path.Add(new Vector2(p[i], p[i + 1]));
            return Fill();
        }

        public Ink Block(float x, float y, float width, float height)
        {
            return Poly(x, y, x + width, y, x + width, y + height, x, y + height);
        }

        /// <summary>A block that is partly see-through.</summary>
        public Ink Block(float x, float y, float width, float height, float strength)
        {
            int ax, ay, bx, by;
            Range(x, y, x + width, y + height, out ax, out ay, out bx, out by);
            for (int py = ay; py < by; py++)
            for (int px = ax; px < bx; px++)
            {
                float my = top + (py + 0.5f) / scale;
                if (my >= y && my < y + height) cover[py * w + px] = strength;
            }
            return this;
        }

        /// <summary>A doorway or window with a round top. (x, y) is its bottom-left corner.</summary>
        public Ink Arch(float x, float y, float width, float height)
        {
            float r = width * 0.5f;
            Block(x, y - height + r, width, height - r);
            return Oval(x + r, y - height + r, r, r);
        }

        /// <summary>Fills everything below the curve height(x), where height is measured up from y = 0.</summary>
        public Ink Ground(System.Func<float, float> height)
        {
            for (int x = 0; x < w; x++)
            {
                float level = -height(left + (x + 0.5f) / scale);
                for (int y = 0; y < h; y++)
                {
                    float a = (top + (y + 0.5f) / scale - level) * scale + 0.5f;
                    if (a > 0f) Put(x, y, a);
                }
            }
            return this;
        }

        static Vector2 Quad(Vector2 a, Vector2 c, Vector2 b, float t)
        {
            float u = 1f - t;
            return a * (u * u) + c * (2f * u * t) + b * (t * t);
        }

        public Sprite ToSprite(string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                byte v = tone == null ? (byte)255 : (byte)(Mathf.Clamp01(tone[i]) * 255f);
                px[(h - 1 - y) * w + x] = new Color32(v, v, v, (byte)(cover[i] * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var pivot = new Vector2(-left * scale / w, 1f + top * scale / h);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, scale * PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }
    }
}

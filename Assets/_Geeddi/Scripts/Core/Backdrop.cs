using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// The far scenery: sky, sun or moon, and layers of silhouettes that slide at different
    /// speeds to give depth. Each layer is one drawing, repeated side by side.
    /// It lives on the camera, so it always fills the screen.
    /// </summary>
    public class Backdrop : MonoBehaviour
    {
        const float TileUnits = 24f;
        const float TilePx = TileUnits * Ink.PixelsPerUnit;

        class Layer { public Transform[] tiles; public float speed, y; }

        Camera cam;
        Transform root, sky, sun, glow, sea;
        readonly List<Layer> layers = new List<Layer>();
        WorldData shown;

        public void Show(WorldData world)
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (world == shown && root != null) return;
            shown = world;
            if (root != null) Destroy(root.gameObject);
            layers.Clear();
            sky = sun = glow = sea = null;
            root = new GameObject("Backdrop").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, 0f, 20f);
            if (world == null || world.sky == null || world.sky.Length == 0) return;

            cam.backgroundColor = world.sky[world.sky.Length - 1];
            var stops = world.sky.Length == 4 ? new[] { 0f, 0.42f, 0.76f, 1f } : null;
            sky = Shapes.Make("Sky", root, Shapes.Gradient(world.sky, stops), Color.white, Vector2.zero, Vector2.one, -100).transform;

            bool night = world.style == WorldStyle.Night;
            if (night) AddLayer("stars", Stars, new Color(1f, 0.94f, 0.86f, 0.8f), 0.01f, -99, 5f);
            if (world.showSun)
            {
                Color soft = world.sun;
                soft.a = night ? 0.25f : 0.5f;
                glow = Shapes.Make("Glow", root, Shapes.Glow, soft, Vector2.zero, new Vector2(9f, 9f), -98).transform;
                sun = Shapes.Make(night ? "Moon" : "Sun", root, Shapes.Circle, world.sun, Vector2.zero, night ? new Vector2(2.8f, 2.8f) : new Vector2(3.6f, 3.6f), -97).transform;
            }

            switch (world.style)
            {
                case WorldStyle.Cave:
                    AddLayer("caveFar", () => CaveWall(3, 70, 60), world.far, 0.12f, -90, 0f);
                    AddLayer("caveArt", CaveArt, Shapes.Hex("#7e2320"), 0.2f, -85, 0f);
                    AddLayer("caveMid", () => CaveWall(5, 110, 34), world.mid, 0.32f, -80, 0f);
                    AddLayer("caveNear", () => CaveWall(9, 70, 40), world.near, 0.5f, -70, 0f);
                    break;
                case WorldStyle.Coast:
                    sea = Shapes.Make("Sea", root, Shapes.Square, world.mid, Vector2.zero, Vector2.one, -92).transform;
                    AddLayer("boats", Boats, world.near, 0.1f, -90, -1.6f);
                    AddLayer("dunes", () => Hills(46, 20, 2, 5), world.near, 0.45f, -70, -5f);
                    break;
                case WorldStyle.Town:
                    AddLayer("townFar", () => Town(11, 120, 60), world.far, 0.15f, -90, -5f);
                    AddLayer("townFarLit", () => TownWindows(11, 120, 60), Shapes.Hex("#ffbf66"), 0.15f, -89, -5f);
                    AddLayer("townNear", () => Town(23, 70, 60), world.near, 0.4f, -70, -5f);
                    AddLayer("townNearLit", () => TownWindows(23, 70, 60), Shapes.Hex("#ffb04f"), 0.4f, -69, -5f);
                    break;
                default:
                    AddLayer("hillsFar", () => Hills(130, 26, 1, 2), world.far, 0.08f, -90, -5f);
                    AddLayer("hillsMid", () => Savanna(92, 18, 5, 0.8f, 31), world.mid, 0.2f, -80, -5f);
                    AddLayer("hillsNear", () => Savanna(52, 14, 4, 1.25f, 57), world.near, 0.42f, -70, -5f);
                    break;
            }
            Place();
        }

        void AddLayer(string name, System.Func<Ink> draw, Color color, float speed, int order, float y)
        {
            var layer = new Layer { speed = speed, y = y, tiles = new Transform[3] };
            var sprite = Art.Tile(name, draw);
            for (int i = 0; i < 3; i++)
                layer.tiles[i] = Shapes.Make(name, root, sprite, color, Vector2.zero, Vector2.one, order).transform;
            layers.Add(layer);
        }

        void LateUpdate() { Place(); }

        /// <summary>Fits the scenery to the camera. Runs every frame.</summary>
        public void Place()
        {
            if (root == null || cam == null) return;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect, x = transform.position.x;
            if (sky != null) sky.localScale = new Vector3(w + 0.4f, h + 0.4f, 1f);
            if (sun != null)
            {
                float sunY = shown.style == WorldStyle.Night ? 2.3f : 0.4f;
                sun.localPosition = glow.localPosition = new Vector3(w * 0.17f, sunY, 0f);
            }
            if (sea != null)
            {
                sea.localPosition = new Vector3(0f, -3.2f, 0f);
                sea.localScale = new Vector3(w + 0.4f, 3.8f, 1f);
            }
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                float shift = Mathf.Repeat(x * l.speed, TileUnits);
                for (int k = 0; k < 3; k++)
                    l.tiles[k].localPosition = new Vector3((k - 1) * TileUnits - shift, l.y, 0f);
            }
        }

        // ---------- drawings, each one tile wide and seamless ----------

        static float Rnd(int i)
        {
            float s = Mathf.Sin(i * 127.1f + 11.7f) * 43758.547f;
            return s - Mathf.Floor(s);
        }

        static float Rolling(float x, float baseHeight, float size, int a, int b)
        {
            float t = x / TilePx * Mathf.PI * 2f;
            return baseHeight + size * (0.6f * Mathf.Sin(t * a) + 0.4f * Mathf.Sin(t * b + 2f));
        }

        static Ink Hills(float height, float size, int a, int b)
        {
            return new Ink(0, -height - size - 6, TilePx, 0, 1f).Ground(x => Rolling(x, height, size, a, b));
        }

        static Ink Savanna(float height, float size, int trees, float scale, int seed)
        {
            var k = new Ink(0, -height - size - 110f * scale, TilePx, 0, 1f);
            k.Ground(x => Rolling(x, height, size, 1, 3));
            float gap = TilePx / trees;
            for (int i = 0; i < trees; i++)
            {
                float s = scale * (0.7f + 0.5f * Rnd(seed + i));
                float x = Mathf.Clamp((i + 0.2f + 0.6f * Rnd(seed + 9 + i)) * gap, 72f * s, TilePx - 72f * s);
                Art.Acacia(k, x, -Rolling(x, height, size, 1, 3), s);
            }
            return k;
        }

        static Ink CaveWall(int seed, float longest, float floor)
        {
            var k = new Ink(0, -176, TilePx, 176, 1f);
            for (int i = 0; i < 10; i++)
            {
                float x = (i + 0.5f) * TilePx / 10f, len = longest * (0.4f + 0.6f * Rnd(seed + i));
                k.Move(x - 44, -177).Bend(x - 6, -176 + len * 0.4f, x, -176 + len).Bend(x + 8, -176 + len * 0.4f, x + 44, -177).Fill();
                float up = floor * (0.5f + 0.8f * Rnd(seed + 20 + i));
                k.Move(x - 48, 177).Bend(x - 10, 176 - up * 0.4f, x + 6, 176 - up).Bend(x + 12, 176 - up * 0.4f, x + 48, 177).Fill();
            }
            return k;
        }

        /// <summary>Faded rock paintings on the far wall.</summary>
        static Ink CaveArt()
        {
            var k = new Ink(0, -100, TilePx, 90, 1f);
            for (int i = 0; i < 4; i++)
            {
                float x = 40 + i * TilePx / 4f, y = -30 + 40 * Rnd(i + 70);
                k.Block(x, y, 58, 18);
                for (int j = 0; j < 4; j++) k.Line(4, x + 4 + j * 16, y + 14, x + 4 + j * 16, y + 40);
                k.Poly(x + 50, y + 2, x + 68, y - 22, x + 80, y - 14, x + 60, y + 14);
                k.Curve(3, x + 68, y - 20, x + 52, y - 36, x + 64, y - 50).Curve(3, x + 74, y - 20, x + 92, y - 32, x + 82, y - 50);
            }
            return k;
        }

        static Ink Stars()
        {
            var k = new Ink(0, 0, TilePx, 200, 1f);
            for (int i = 0; i < 70; i++) k.Oval(4 + Rnd(i) * (TilePx - 8), 4 + Rnd(i + 99) * 190, 0.8f + Rnd(i + 7), 0.8f + Rnd(i + 7));
            return k;
        }

        static Ink Boats()
        {
            var k = new Ink(0, -110, TilePx, 20, 1f);
            for (int i = 0; i < 3; i++)
            {
                float x = 120 + i * 250 + 60 * Rnd(i + 3), s = 0.45f + 0.3f * Rnd(i + 8);
                k.Move(x - 60 * s, -16 * s).Bend(x - 10 * s, 2 * s, x + 66 * s, -20 * s).Bend(x + 48 * s, 18 * s, x + 22 * s, 18 * s)
                    .To(x - 30 * s, 18 * s).Bend(x - 52 * s, 12 * s, x - 60 * s, -16 * s).Fill();
                k.Move(x - 46 * s, -22 * s).Bend(x + 6 * s, -70 * s, x + 34 * s, -118 * s).Bend(x + 50 * s, -56 * s, x + 34 * s, -12 * s)
                    .Bend(x - 4 * s, -22 * s, x - 46 * s, -22 * s).Fill();
            }
            return k;
        }

        static void House(int seed, int i, float low, float extra, out float x, out float w, out float h)
        {
            const int count = 8;
            w = TilePx / count - 2f;
            x = i * TilePx / count + 1f;
            h = low + extra * Rnd(seed + i);
        }

        static Ink Town(int seed, float low, float extra)
        {
            var k = new Ink(0, -low - extra - 40, TilePx, 0, 1f);
            for (int i = 0; i < 8; i++)
            {
                float x, w, h;
                House(seed, i, low, extra, out x, out w, out h);
                k.Block(x, -h, w + 1, h);
                for (float q = 0; q < w - 6; q += 14) k.Block(x + q, -h - 6, 8, 7);
                if (Rnd(seed + 40 + i) > 0.75f) k.Block(x + w * 0.4f, -h - 24, 16, 26).Oval(x + w * 0.4f + 8, -h - 24, 8, 10);
            }
            return k;
        }

        static Ink TownWindows(int seed, float low, float extra)
        {
            var k = new Ink(0, -low - extra - 40, TilePx, 0, 1f);
            for (int i = 0; i < 8; i++)
            {
                float x, w, h;
                House(seed, i, low, extra, out x, out w, out h);
                for (float r = 0; r < h - 34; r += 36)
                for (float q = 12; q < w - 16; q += 26)
                    if (Rnd(seed * 31 + i * 17 + (int)(r + q)) > 0.5f) k.Arch(x + q, -h + 32 + r, 10, 18);
            }
            return k;
        }
    }
}

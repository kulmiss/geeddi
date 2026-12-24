using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// The drawings behind the game, world by world: clouds, mountains, hills, trees, mist, cave
    /// walls, boats and houses. Each layer is one wide drawing that repeats without a seam.
    /// Backdrop puts them on the screen and slides them.
    /// </summary>
    public static class Scenery
    {
        public const float TileUnits = 24f;
        const float W = TileUnits * Ink.PixelsPerUnit;
        const float Sharp = 3f; // 96 points per unit, close to the real size on a phone screen

        public struct Part
        {
            public string name;
            public Func<Ink> draw;
            public Color color;
            /// <summary>How much it slides when the camera moves, how fast it drifts by itself, and its height.</summary>
            public float speed, drift, y;
            public int order;
        }

        public static List<Part> Layers(WorldStyle style, Color far, Color mid, Color near, Color[] sky)
        {
            var list = new List<Part>();
            Color low = sky[sky.Length - 1], glow = sky[sky.Length - 2];
            Color cloud = Color.Lerp(glow, low, 0.5f), haze = Color.Lerp(glow, low, 0.35f);
            Color distant = Color.Lerp(far, glow, 0.5f);
            cloud.a = 0.5f;
            haze.a = 0.5f;
            switch (style)
            {
                case WorldStyle.Cave:
                    haze.a = 0.35f;
                    Add(list, "caveFar", () => CaveWall(3, 80, 95), far, 0.12f, 0f, 0f, -90);
                    Add(list, "caveArt", CaveArt, Shapes.Hex("#7e2320"), 0.2f, 0f, 0f, -85);
                    Add(list, "mist1", () => Mist(41, 40, 0.8f), haze, 0.26f, 0.12f, -1.6f, -82);
                    Add(list, "caveMid", () => CaveWall(5, 110, 62), mid, 0.32f, 0f, 0f, -80);
                    Add(list, "mist2", () => Mist(77, 30, 0.6f), haze, 0.4f, 0.2f, -2.8f, -75);
                    Add(list, "caveNear", () => CaveWall(9, 70, 34), near, 0.5f, 0f, 0f, -70);
                    break;
                case WorldStyle.Coast:
                    Add(list, "clouds", () => Clouds(5), cloud, 0.02f, 0.05f, 1.6f, -96);
                    Add(list, "headland", () => Land(24, 16, 3, 0f).Lit(1.4f, 0.86f), distant, 0.05f, 0f, -1.4f, -93);
                    Add(list, "shine", Shine, new Color(1f, 0.84f, 0.6f, 0.4f), 0.03f, 0f, -2.6f, -91);
                    Add(list, "boats", Boats, near, 0.1f, 0.03f, -1.6f, -90);
                    Add(list, "mist1", () => Mist(41, 26, 0.7f), haze, 0.14f, 0.1f, -2f, -88);
                    Add(list, "dunes", Dunes, near, 0.45f, 0f, -5f, -70);
                    break;
                case WorldStyle.Town:
                    Add(list, "clouds", () => Clouds(9), cloud, 0.02f, 0.05f, 1.9f, -96);
                    Add(list, "townBack", () => Town(37, 180, 50, 11).Lit(1.2f, 0.9f), distant, 0.08f, 0f, -5f, -93);
                    Add(list, "townFar", () => Town(11, 140, 60, 8).Lit(1.4f, 0.84f), far, 0.15f, 0f, -5f, -90);
                    Add(list, "townFarLit", () => TownWindows(11, 140, 60, 8), Shapes.Hex("#ffbf66"), 0.15f, 0f, -5f, -89);
                    Add(list, "mist1", () => Mist(41, 34, 0.8f), haze, 0.25f, 0.12f, -1.8f, -80);
                    Add(list, "townNear", () => Town(23, 100, 60, 8).Lit(1.6f, 0.8f), near, 0.4f, 0f, -5f, -70);
                    Add(list, "townNearLit", () => TownWindows(23, 100, 60, 8), Shapes.Hex("#ffb04f"), 0.4f, 0f, -5f, -69);
                    break;
                default:
                    bool night = style == WorldStyle.Night;
                    if (night)
                    {
                        haze.a = 0.3f;
                        cloud.a = 0.22f;
                        Add(list, "stars", Stars, new Color(1f, 0.94f, 0.86f, 0.9f), 0.01f, 0f, 5f, -99);
                    }
                    Add(list, "clouds", () => Clouds(3), cloud, 0.02f, 0.05f, 1.9f, -96);
                    Add(list, "mountains", Mountains, distant, 0.05f, 0f, -5f, -94);
                    Add(list, "hillsFar", () => Land(158, 24, 1, 0.6f).Lit(1.5f, 0.88f), far, 0.09f, 0f, -5f, -90);
                    Add(list, "mist1", () => Mist(41, 30, 0.8f), haze, 0.12f, 0.08f, -1.7f, -86);
                    Add(list, "hillsMid", () => Savanna(134, 16, 5, 0.8f, 31), mid, 0.2f, 0f, -5f, -80);
                    Add(list, "mist2", () => Mist(77, 24, 0.6f), haze, 0.3f, 0.14f, -2.7f, -76);
                    Add(list, "hillsNear", () => Savanna(108, 12, 4, 1.25f, 57), near, 0.42f, 0f, -5f, -70);
                    break;
            }
            // Bright mist down in the gaps, so they never look like ground.
            Color pit = Color.Lerp(glow, low, 0.3f);
            pit.a = style == WorldStyle.Night ? 0.55f : 0.75f;
            Add(list, "pit", Pit, pit, 0.5f, 0.1f, -5f, -60);
            return list;
        }

        static void Add(List<Part> list, string name, Func<Ink> draw, Color color, float speed, float drift, float y, int order)
        {
            list.Add(new Part { name = name, draw = draw, color = color, speed = speed, drift = drift, y = y, order = order });
        }

        /// <summary>A fixed "random" number from 0 to 1, so the scenery is the same every time.</summary>
        public static float Rnd(int i)
        {
            float s = Mathf.Sin(i * 127.1f + 11.7f) * 43758.547f;
            return s - Mathf.Floor(s);
        }

        // ---------- land ----------

        /// <summary>Height of rolling land. Big waves for the shape, small ones so the edge looks natural.</summary>
        static float Rolling(float x, float baseHeight, float size, int seed, float rough)
        {
            float t = x / W * Mathf.PI * 2f, h = 0.6f * Mathf.Sin(t * (1 + seed % 3) + seed) + 0.4f * Mathf.Sin(t * (2 + seed % 4) + 2f + seed);
            h += rough * (0.10f * Mathf.Sin(t * 11 + seed) + 0.06f * Mathf.Sin(t * 23 + seed * 2) + 0.04f * Mathf.Sin(t * 47) + 0.02f * Mathf.Sin(t * 101));
            return baseHeight + size * h;
        }

        static Ink Land(float height, float size, int seed, float rough)
        {
            return new Ink(0, -height - size * 1.3f - 6, W, 0, Sharp).Ground(x => Rolling(x, height, size, seed, rough));
        }

        /// <summary>Flat-topped mountains far away.</summary>
        static Ink Mountains()
        {
            var k = new Ink(0, -270, W, 0, Sharp);
            k.Ground(x => Rolling(x, 160, 14, 2, 0.8f));
            for (int i = 0; i < 4; i++)
            {
                float x = 100 + i * W / 4f + 40 * Rnd(i + 5), half = 50 + 34 * Rnd(i + 15), h = 200 + 40 * Rnd(i + 25);
                x = Mathf.Clamp(x, half * 1.9f + 4, W - half * 1.9f - 4);
                k.Move(x - half * 1.9f, -140).Bend(x - half * 1.1f, -h + 34, x - half, -h + 8).To(x - half * 0.86f, -h)
                    .To(x - half * 0.2f, -h - 3).To(x + half * 0.3f, -h + 2).To(x + half * 0.84f, -h - 1).To(x + half, -h + 10)
                    .Bend(x + half * 1.15f, -h + 40, x + half * 1.9f, -140).Fill();
            }
            return k.Lit(1.6f, 0.9f);
        }

        static Ink Savanna(float height, float size, int trees, float scale, int seed)
        {
            var k = new Ink(0, -height - size - 112f * scale, W, 0, Sharp);
            Func<float, float> land = x => Rolling(x, height, size, seed, 0.35f);
            k.Ground(land);
            // Grass along the edge, so the hill does not look cut out of paper.
            for (float x = 4; x < W - 4; x += 3.1f)
            {
                float g = (2.5f + 5.5f * Rnd((int)(x * 7) + seed)) * scale, lean = (Rnd((int)(x * 5) + seed) - 0.35f) * 5f * scale;
                k.Line(1.1f * scale, x, -land(x) + 2, x + lean, -land(x) - g);
            }
            for (int i = 0; i < trees * 3; i++)
            {
                float x = 30 + (W - 60) * (i + 0.8f * Rnd(seed + i * 3)) / (trees * 3), s = scale * (0.5f + 0.6f * Rnd(seed + i + 60));
                if (Rnd(seed + i + 80) < 0.3f) Mound(k, x, -land(x), s);
                else Bush(k, x, -land(x) + 2, s, seed + i * 11);
            }
            float gap = W / trees;
            for (int i = 0; i < trees; i++)
            {
                float s = scale * (0.7f + 0.5f * Rnd(seed + i));
                float x = Mathf.Clamp((i + 0.2f + 0.6f * Rnd(seed + 9 + i)) * gap, 74f * s, W - 74f * s);
                Tree(k, x, -land(x), s, seed + i);
            }
            return k.Lit(1.5f * scale, 0.76f);
        }

        /// <summary>An acacia with an uneven crown and gaps where the light comes through.</summary>
        static void Tree(Ink k, float x, float y, float s, int seed)
        {
            k.Curve(7 * s, x, y + 4 * s, x - 4 * s, y - 28 * s, x + 4 * s, y - 50 * s);
            k.Curve(4 * s, x + 2 * s, y - 32 * s, x - 10 * s, y - 54 * s, x - 36 * s, y - 72 * s);
            k.Curve(3.4f * s, x + 3 * s, y - 44 * s, x + 14 * s, y - 60 * s, x + 38 * s, y - 74 * s);
            k.Curve(3 * s, x + 3 * s, y - 46 * s, x - 2 * s, y - 60 * s, x - 8 * s, y - 78 * s);
            k.Curve(2.4f * s, x + 8 * s, y - 54 * s, x + 14 * s, y - 66 * s, x + 12 * s, y - 82 * s);
            for (int i = 0; i < 26; i++)
            {
                float u = (i + 0.5f) / 26f * 2f - 1f, arch = Mathf.Sqrt(1f - u * u * 0.94f);
                float cx = x + u * 62 * s, cy = y - (70 + 17 * arch * (0.35f + 0.65f * Rnd(seed * 7 + i))) * s;
                float r = (7 + 6 * Rnd(seed * 5 + i)) * s * (0.6f + 0.4f * arch);
                k.Oval(cx, cy, r * 1.35f, r * 0.62f);
                k.Oval(cx + 3 * s, y - (70 + 4 * Rnd(seed + i * 3)) * s, r * 1.2f, r * 0.4f);
            }
        }

        static void Bush(Ink k, float x, float y, float s, int seed)
        {
            for (int i = 0; i < 7; i++)
            {
                float u = i / 6f * 2f - 1f;
                k.Oval(x + u * 13 * s, y - (5 + 6 * (1 - u * u) * Rnd(seed + i)) * s, 6.5f * s, 5.5f * s);
                k.Line(1.1f * s, x + u * 9 * s, y - 4 * s, x + u * 17 * s, y - (13 + 6 * Rnd(seed + i + 9)) * s);
            }
        }

        /// <summary>A tall termite mound.</summary>
        static void Mound(Ink k, float x, float y, float s)
        {
            k.Move(x - 11 * s, y + 3).Bend(x - 5 * s, y - 14 * s, x - 3 * s, y - 34 * s).Bend(x, y - 42 * s, x + 3 * s, y - 32 * s)
                .Bend(x + 5 * s, y - 12 * s, x + 12 * s, y + 3).Fill();
        }

        static Ink Dunes()
        {
            var k = new Ink(0, -92, W, 0, Sharp);
            Func<float, float> land = x => Rolling(x, 50, 18, 5, 0.1f);
            k.Ground(land);
            for (int i = 0; i < 34; i++)
            {
                float x = 12 + (W - 24) * (i + Rnd(i + 3)) / 35f, s = 0.8f + Rnd(i + 21);
                for (int b = -2; b <= 2; b++) k.Curve(1.2f, x + b, -land(x) + 2, x + b * 1.6f, -land(x) - 7 * s, x + b * 4 * s + 2, -land(x) - 12 * s);
            }
            return k.Lit(1.8f, 0.78f);
        }

        // ---------- sky, mist and water ----------

        static Ink Clouds(int seed)
        {
            var k = new Ink(0, -90, W, 60, 1f);
            for (int i = 0; i < 9; i++)
            {
                float rx = 70 + 80 * Rnd(seed + i), x = rx + (W - rx * 2) * Rnd(seed + 20 + i), y = -60 + 100 * Rnd(seed + 40 + i);
                k.Soft(x, y, rx, 7 + 5 * Rnd(seed + i + 60), 0.9f);
                k.Soft(x + rx * 0.25f, y - 6, rx * 0.55f, 8, 0.7f).Soft(x - rx * 0.3f, y + 5, rx * 0.5f, 5, 0.6f);
            }
            return k;
        }

        static Ink Mist(int seed, float height, float strength)
        {
            var k = new Ink(0, -height * 2, W, height * 2, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float rx = 110 + 90 * Rnd(seed + i), x = rx + (W - rx * 2) * Rnd(seed + i + 10);
                k.Soft(x, (Rnd(seed + i + 20) - 0.5f) * height, rx, height * (0.7f + 0.5f * Rnd(seed + i + 30)), strength);
            }
            return k;
        }

        static Ink Pit()
        {
            var k = new Ink(0, -118, W, 0, 0.5f);
            for (int y = 0; y < 118; y += 2) k.Block(0, -118 + y, W, 2, Mathf.SmoothStep(0f, 1f, y / 48f));
            return k;
        }

        /// <summary>Short bright lines where the sun meets the sea.</summary>
        static Ink Shine()
        {
            var k = new Ink(0, -34, W, 60, 2f);
            for (int i = 0; i < 90; i++)
            {
                float y = -30 + 84 * Rnd(i + 200) * Rnd(i + 400), len = 6 + 26 * Rnd(i + 500), x = 4 + (W - len - 8) * Rnd(i + 600);
                k.Line(0.9f + (y + 30) * 0.012f, x, y, x + len, y);
            }
            return k;
        }

        static Ink Stars()
        {
            var k = new Ink(0, 0, W, 200, Sharp);
            for (int i = 0; i < 110; i++)
            {
                float r = 0.4f + 0.8f * Rnd(i + 7) * Rnd(i + 17);
                k.Oval(4 + Rnd(i) * (W - 8), 4 + Rnd(i + 99) * 190, r, r);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = 20 + Rnd(i + 210) * (W - 40), y = 10 + Rnd(i + 230) * 150;
                k.Oval(x, y, 1.3f, 1.3f).Soft(x, y, 5, 5, 0.3f);
            }
            return k;
        }

        static Ink Boats()
        {
            var k = new Ink(0, -110, W, 20, Sharp);
            for (int i = 0; i < 3; i++)
            {
                float x = 120 + i * 250 + 60 * Rnd(i + 3), s = 0.45f + 0.3f * Rnd(i + 8);
                k.Move(x - 60 * s, -16 * s).Bend(x - 10 * s, 2 * s, x + 66 * s, -20 * s).Bend(x + 48 * s, 18 * s, x + 22 * s, 18 * s)
                    .To(x - 30 * s, 18 * s).Bend(x - 52 * s, 12 * s, x - 60 * s, -16 * s).Fill();
                k.Move(x - 46 * s, -22 * s).Bend(x + 6 * s, -70 * s, x + 34 * s, -118 * s).Bend(x + 50 * s, -56 * s, x + 34 * s, -12 * s)
                    .Bend(x - 4 * s, -22 * s, x - 46 * s, -22 * s).Fill();
                k.Line(3 * s, x - 48 * s, -20 * s, x + 36 * s, -121 * s).Line(3 * s, x - 4 * s, 0, x + 8 * s, -92 * s);
            }
            return k.Lit(1.4f, 0.75f);
        }

        // ---------- cave ----------

        static Ink CaveWall(int seed, float longest, float floor)
        {
            var k = new Ink(0, -178, W, 178, Sharp * 0.75f);
            for (int i = 0; i < 20; i++)
            {
                // A big rock tooth at every second place and a small one between them.
                float size = i % 2 == 0 ? 1f : 0.5f, x = Mathf.Clamp((i + 0.5f) * W / 20f + 12 * (Rnd(seed + i + 50) - 0.5f), 46 * size, W - 46 * size);
                float len = longest * size * (0.4f + 0.6f * Rnd(seed + i)), up = 96 + floor * size * (0.5f + 0.9f * Rnd(seed + 20 + i));
                k.Move(x - 44 * size, -179).Bend(x - 10 * size, -178 + len * 0.3f, x - 4 * size, -178 + len * 0.7f).To(x, -178 + len)
                    .To(x + 4 * size, -178 + len * 0.62f).Bend(x + 9 * size, -178 + len * 0.3f, x + 44 * size, -179).Fill();
                // Low and round, so nobody takes them for spikes.
                k.Move(x - 46 * size, 178 - 95).Bend(x - 34 * size, 178 - up, x, 178 - up).Bend(x + 34 * size, 178 - up, x + 46 * size, 178 - 95).Fill();
            }
            k.Block(0, -178, W, 9).Block(0, 178 - 97, W, 97);
            return k.Lit(1.8f, 0.8f);
        }

        /// <summary>Faded rock paintings on the far wall.</summary>
        static Ink CaveArt()
        {
            var k = new Ink(0, -100, W, 90, Sharp);
            for (int i = 0; i < 4; i++)
            {
                float x = 40 + i * W / 4f, y = -30 + 40 * Rnd(i + 70);
                k.Move(x, y).To(x + 58, y).Bend(x + 66, y + 12, x + 54, y + 19).Bend(x + 28, y + 24, x + 5, y + 19).Bend(x - 5, y + 11, x, y).Fill();
                for (int j = 0; j < 4; j++) k.Line(4, x + 5 + j * 16, y + 14, x + 5 + j * 16, y + 40);
                k.Poly(x + 50, y + 2, x + 68, y - 22, x + 80, y - 14, x + 60, y + 14);
                k.Curve(3, x + 68, y - 20, x + 52, y - 36, x + 64, y - 50).Curve(3, x + 74, y - 20, x + 92, y - 32, x + 82, y - 50);
                k.Curve(2, x, y + 2, x - 8, y + 12, x - 6, y + 30);
            }
            return k;
        }

        // ---------- town ----------

        static void House(int seed, int i, int count, float low, float extra, out float x, out float w, out float h)
        {
            w = W / count - 2f;
            x = i * W / count + 1f;
            h = low + extra * Rnd(seed + i);
        }

        static Ink Town(int seed, float low, float extra, int count)
        {
            var k = new Ink(0, -low - extra - 60, W, 0, Sharp);
            for (int i = 0; i < count; i++)
            {
                float x, w, h;
                House(seed, i, count, low, extra, out x, out w, out h);
                k.Block(x, -h, w + 1, h).Block(x - 0.5f, -h + 12, w + 2, 3);
                for (float q = 0; q < w - 6; q += 14) k.Block(x + q, -h - 6, 8, 7).Oval(x + q + 4, -h - 6, 4, 3);
                if (Rnd(seed + 40 + i) > 0.7f)
                {
                    // A slim tower with a small dome.
                    float t = x + w * 0.4f;
                    k.Block(t, -h - 34, 16, 36).Block(t - 2, -h - 20, 20, 3).Oval(t + 8, -h - 34, 8, 11).Line(1.4f, t + 8, -h - 42, t + 8, -h - 54);
                }
                // Wooden roof beams sticking out of the wall.
                for (float q = 8; q < w - 4; q += 18) k.Oval(x + q, -h + 22, 1.6f, 1.6f);
            }
            return k;
        }

        static Ink TownWindows(int seed, float low, float extra, int count)
        {
            var k = new Ink(0, -low - extra - 40, W, 0, Sharp);
            for (int i = 0; i < count; i++)
            {
                float x, w, h;
                House(seed, i, count, low, extra, out x, out w, out h);
                for (float r = 0; r < h - 34; r += 36)
                for (float q = 12; q < w - 16; q += 26)
                    if (Rnd(seed * 31 + i * 17 + (int)(r + q)) > 0.5f)
                        k.Arch(x + q, -h + 40 + r, 10, 18).Soft(x + q + 5, -h + 32 + r, 16, 18, 0.22f);
            }
            return k;
        }
    }
}

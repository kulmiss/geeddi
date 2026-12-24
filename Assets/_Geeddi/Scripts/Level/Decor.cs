using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Things of Somali life that stand in the levels as decoration: houses, camels, milk vessels,
    /// boats, doors and cloth. They are paler than the ground, stand behind the player and can never
    /// be touched, so they are not mistaken for something dangerous.
    /// </summary>
    public static class Decor
    {
        public struct Item { public string art; public Color color; public float x, y, sx, sy; public int order; }

        static readonly string[][] Sets =
        {
            new[] { "aqal", "camel", "haan", "resting" },           // Dry Plain
            new[] { "wallCow", "wallHerder", "wallGiraffe" },       // Painted Cave
            new[] { "aqalFire", "incenseTree", "camel" },           // Hyena Night
            new[] { "beden", "net", "incenseTree", "haan" },        // The Coast
            new[] { "door", "cloth", "dabqaad", "door", "haan" }    // Old Town
        };

        /// <summary>Half the room each kind needs, in tiles.</summary>
        static float Room(string kind)
        {
            switch (kind)
            {
                case "aqal": case "aqalFire": return 2.6f;
                case "camel": case "beden": return 2.5f;
                case "resting": case "cloth": case "wallCow": case "incenseTree": return 1.7f;
                default: return 1.2f;
            }
        }

        /// <summary>
        /// Chooses what stands on one flat stretch of ground. free tells whether nothing important is
        /// in a column. The same level always gets the same things.
        /// </summary>
        public static List<Item> Plan(WorldStyle style, int x0, int x1, float top, Func<int, bool> free, Color near, Color ground, Color rim)
        {
            var list = new List<Item>();
            var set = Sets[(int)style];
            int turn = x0 / 7 + (int)top;
            for (float x = x0 + 1.5f; x < x1 - 1f; x += 1f)
            {
                string kind = null;
                for (int i = 0; i < set.Length && kind == null; i++)
                {
                    string k = set[(turn + i) % set.Length];
                    float room = Room(k);
                    bool fits = x - 0.6f >= x0 && x + room * 2f <= x1 - 0.3f;
                    for (int c = Mathf.FloorToInt(x); fits && c <= Mathf.FloorToInt(x + room * 2f); c++) fits = free(c);
                    if (fits) kind = k;
                }
                if (kind == null) continue;
                float half = Room(kind);
                Add(list, kind, x + half, top, near, ground, rim, turn);
                turn++;
                x += half * 2f + 3.5f + 4f * Scenery.Rnd(turn + x0);
            }
            return list;
        }

        static void Add(List<Item> list, string kind, float x, float y, Color near, Color ground, Color rim, int turn)
        {
            Color body = Color.Lerp(ground, near, 0.62f), mark = Color.Lerp(near, rim, 0.42f), light = Shapes.Hex("#ffbf66");
            int side = Scenery.Rnd(turn + 40) < 0.5f ? -1 : 1;
            switch (kind)
            {
                case "aqal":
                case "aqalFire":
                    Put(list, "aqal", body, x, y, 1.15f, -9);
                    Put(list, "aqalMats", mark, x, y, 1.15f, -8);
                    Put(list, "aqalDoor", kind == "aqal" ? ground : light, x + 0.3f, y, 1.15f, -7);
                    Put(list, "haan", mark, x + side * 2.2f, y, 0.7f, -7);
                    break;
                case "camel":
                    Put(list, "camel", body, x, y, 1.02f, -9, side);
                    Put(list, "camelLoad", Color.Lerp(body, rim, 0.18f), x, y, 1.02f, -8, side);
                    Put(list, "camelCloth", mark, x, y, 1.02f, -7, side);
                    break;
                case "resting":
                    Put(list, "camel", body, x, y, 0.85f, -9, side);
                    break;
                case "haan":
                    Put(list, "haan", body, x - 0.4f, y, 1f, -9);
                    Put(list, "haanBands", mark, x - 0.4f, y, 1f, -8);
                    Put(list, "haan", body, x + 0.45f, y, 0.75f, -9);
                    Put(list, "haanBands", mark, x + 0.45f, y, 0.75f, -8);
                    break;
                case "beden":
                    Put(list, "bedenHull", body, x, y + 0.5f, 1f, -9, side);
                    Put(list, "bedenStitches", mark, x, y + 0.5f, 1f, -8, side);
                    break;
                case "net": Put(list, "net", Color.Lerp(body, rim, 0.2f), x, y, 1f, -9); break;
                case "incenseTree": Put(list, "incenseTree", body, x, y, 1.15f, -9, side); break;
                case "door":
                    Put(list, "carvedDoor", body, x, y, 1.1f, -9);
                    Put(list, "carving", mark, x, y, 1.1f, -8);
                    break;
                case "cloth":
                    Put(list, "cloth", Color.Lerp(body, Shapes.Hex("#b0302c"), 0.5f), x, y, 1.1f, -9);
                    Put(list, "clothStripes", Color.Lerp(mark, Shapes.Hex("#ffc04a"), 0.5f), x, y, 1.1f, -8);
                    break;
                case "dabqaad":
                    Put(list, "dabqaad", Color.Lerp(body, Shapes.Hex("#ffeccb"), 0.4f), x, y, 1f, -9);
                    Put(list, "dabqaadCuts", body, x, y, 1f, -8);
                    break;
                default: // paintings on the cave wall
                    Color paint = Color.Lerp(near, Shapes.Hex(kind == "wallHerder" ? "#ffc27a" : "#c2402a"), kind == "wallHerder" ? 0.6f : 0.45f);
                    if (kind == "wallCow") Put(list, kind, paint, x - 0.9f, y + 2.1f, 0.95f, -9);
                    else Put(list, kind, paint, x, y + 0.8f, kind == "wallHerder" ? 1.2f : 1f, -9);
                    if (kind == "wallHerder") Put(list, kind, paint, x + 1f, y + 0.8f, 1f, -9);
                    break;
            }
        }

        static void Put(List<Item> list, string art, Color color, float x, float y, float size, int order, int side = 1)
        {
            list.Add(new Item { art = art, color = color, x = x, y = y, sx = size * side, sy = size, order = order });
        }
    }
}

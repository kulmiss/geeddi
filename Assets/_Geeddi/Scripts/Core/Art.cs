using System;
using System.Collections.Generic;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Every silhouette in the game, drawn once with Ink and then reused.
    /// Animated creatures have frames: "bat0", "bat1", "bat2".
    /// To use real art later, return your own sprite from Get for that name.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            Sprite s;
            if (cache.TryGetValue(name, out s) && s != null) return s;
            s = Draw(name).ToSprite(name);
            cache[name] = s;
            return s;
        }

        /// <summary>A waking cow whose back is exactly this long, for the bridge.</summary>
        public static Sprite Cow(int length, bool stripes)
        {
            string name = (stripes ? "cowStripes" : "cow") + length;
            Sprite s;
            if (cache.TryGetValue(name, out s) && s != null) return s;
            s = (stripes ? CowStripes(length) : CowBody(length)).ToSprite(name);
            cache[name] = s;
            return s;
        }

        static readonly Dictionary<string, Sprite> tiles = new Dictionary<string, Sprite>();

        /// <summary>One wide background tile that repeats without a seam.</summary>
        public static Sprite Tile(string name, Func<Ink> draw)
        {
            Sprite s;
            if (tiles.TryGetValue(name, out s) && s != null) return s;
            s = draw().ToSprite(name);
            tiles[name] = s;
            return s;
        }

        /// <summary>Frees the background tiles of the last world. They are large.</summary>
        public static void ForgetTiles()
        {
            foreach (var s in tiles.Values)
                if (s != null)
                {
                    UnityEngine.Object.Destroy(s.texture);
                    UnityEngine.Object.Destroy(s);
                }
            tiles.Clear();
        }

        static Ink Draw(string name)
        {
            int frame = 0;
            char last = name[name.Length - 1];
            if (last >= '0' && last <= '9')
            {
                frame = last - '0';
                name = name.Substring(0, name.Length - 1);
            }
            float swing = frame - 1; // -1, 0, 1
            switch (name)
            {
                case "cow": return CowBody(58);
                case "cowStripes": return CowStripes(58);
                case "antelope": return Antelope(swing * 5f);
                case "dog": return Dog(swing * 6f);
                case "qori": return Qori(swing);
                case "qoriTeeth":
                {
                    var k = new Ink(20, -100, 66, -50);
                    for (int i = 0; i < 4; i++) k.Poly(45 + i * 4, -68, 48 + i * 4, -68, 46.5f + i * 4, -62);
                    return k;
                }
                case "qoriEye": return new Ink(20, -100, 56, -60).Oval(37, -81, 3, 3);
                case "scorpion":
                {
                    var k = new Ink(-30, -42, 32, 2);
                    for (int i = 0; i < 4; i++) k.Curve(2, -8 + i * 5, -6, -12 + i * 7, -9, -13 + i * 8 + swing * 2, 0);
                    k.Oval(0, -7, 14, 6).Curve(5, -11, -8, -26, -12, -22, -26).Curve(5, -22, -26, -18, -36, -8, -31);
                    return k.Line(3, 11, -8, 20, -14).Oval(23, -16, 6, 4, -0.4f);
                }
                case "scorpionHot": return new Ink(-30, -42, 32, 2).Poly(-9, -36, 0, -27, -10, -27).Oval(8, -10, 1.8f, 1.8f);
                case "crab":
                {
                    var k = new Ink(-32, -34, 32, 2);
                    for (int i = 0; i < 3; i++)
                    {
                        k.Curve(2.2f, -9, -7, -18 - i * 2, -10, -20 + i * 4 + swing * 2, 0);
                        k.Curve(2.2f, 9, -7, 18 + i * 2, -10, 20 - i * 4 - swing * 2, 0);
                    }
                    k.Oval(0, -10, 15, 9).Line(3, -11, -14, -20, -22).Line(3, 11, -14, 20, -22);
                    return k.Oval(-21, -25, 6, 5).Oval(21, -25, 6, 5).Line(2, -4, -17, -5, -23).Line(2, 4, -17, 5, -23);
                }
                case "crabHot": return new Ink(-32, -34, 32, 2).Oval(-5, -24, 2.4f, 2.4f).Oval(5, -24, 2.4f, 2.4f);
                case "bat":
                {
                    float f = swing * 12f;
                    var k = new Ink(-36, -40, 36, 24);
                    k.Move(0, -6).Bend(-14, -16 - f, -32, -8 - f).Bend(-24, -f * 0.4f, -22, 5).Bend(-14, 0, -9, 7).To(9, 7)
                        .Bend(14, 0, 22, 5).Bend(24, -f * 0.4f, 32, -8 - f).Bend(14, -16 - f, 0, -6).Fill();
                    return k.Poly(-6, -4, -6, -14, 0, -8, 6, -14, 6, -4).Oval(0, 0, 7, 9);
                }
                case "batHot": return new Ink(-10, -10, 10, 10).Oval(-3, -3, 1.6f, 1.6f).Oval(3, -3, 1.6f, 1.6f);
                case "crow":
                {
                    float f = swing * 12f;
                    var k = new Ink(-36, -42, 34, 24);
                    k.Oval(0, 0, 16, 7, -0.1f).Oval(14, -5, 6.5f, 6.5f).Poly(-12, 0, -30, -3, -28, 7);
                    return k.Move(-8, -2).Bend(-14, -16 - f, -26, -14 - f * 1.6f).Bend(-2, -10 - f, 8, -2).Fill();
                }
                case "crowHot": return new Ink(8, -14, 34, 4).Poly(19, -8, 30, -4, 19, -1).Oval(15, -6, 1.5f, 1.5f);
                case "acacia": return Acacia(new Ink(-70, -100, 70, 6), 0, 0, 1);
                case "thorn":
                {
                    var k = new Ink(-18, -34, 18, 2);
                    k.Curve(3, -13, 2, -8, -20, 6, -22).Curve(3, -2, 2, 0, -26, 12, -26).Curve(3, 12, 2, 8, -18, -10, -18);
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -13 + i * 4.4f, y = -8 - (i * 37 % 11) * 1.4f, side = i % 2 == 0 ? 6 : -6;
                        k.Poly(x - 2.5f, y + 3, x + side, y - 9, x + 2.5f, y + 3);
                    }
                    return k;
                }
                case "thornHot": return new Ink(-18, -34, 18, 2).Poly(-8, -18, -12, -30, -4, -18).Poly(8, -16, 13, -27, 11, -13);
                case "spike": return new Ink(-17, -30, 17, 2).Poly(-16, 2, -9, -25, -3, 2).Poly(-6, 2, 1, -29, 8, 2).Poly(4, 2, 11, -23, 16, 2);
                case "spikeHot": return new Ink(-17, -30, 17, 2).Poly(1, -29, 8, 2, 4, 2).Poly(-9, -25, -3, 2, -6, 2).Poly(11, -23, 16, 2, 13, 2);
                case "dhowHull":
                {
                    var k = new Ink(-64, -126, 72, 22);
                    k.Line(3, -4, 0, 8, -92).Line(3, -48, -20, 36, -121);
                    return k.Move(-60, -16).Bend(-10, 2, 66, -20).Bend(48, 18, 22, 18).To(-30, 18).Bend(-52, 12, -60, -16).Fill();
                }
                case "dhowSail":
                    return new Ink(-64, -126, 72, 22).Move(-46, -22).Bend(6, -70, 34, -118).Bend(50, -56, 34, -12).Bend(-4, -22, -46, -22).Fill();
                case "rock":
                    return new Ink(-90, -132, 90, 4).Move(-80, 3).Bend(-90, -50, -66, -88).Bend(-52, -112, -24, -120).Bend(20, -132, 52, -106)
                        .Bend(76, -86, 78, -44).Bend(80, -20, 82, 3).Fill().Oval(-70, -4, 16, 9).Oval(72, -4, 14, 10).Lit(3f, 0.7f);
                case "rockFace":
                {
                    var k = new Ink(-74, -122, 74, 2).Move(-60, -8).Bend(-78, -46, -58, -80).Bend(-44, -104, -18, -110).Bend(18, -118, 46, -96)
                        .Bend(66, -78, 67, -44).Bend(68, -20, 60, -8).Bend(0, 2, -60, -8).Fill();
                    return k.Haze(-110, 0, 0.72f);
                }
                case "rockCracks":
                    return new Ink(-74, -122, 74, 2).Line(1.1f, -56, -78, -44, -70, -46, -58, -36, -50).Line(1f, 60, -60, 50, -54, 52, -44)
                        .Line(1.1f, 20, -112, 24, -102, 18, -94).Line(1f, -52, -20, -38, -16, -30, -20).Line(1f, 30, -10, 40, -18, 52, -16)
                        .Oval(-30, -100, 1.6f, 1.2f).Oval(44, -84, 1.6f, 1.2f).Oval(-58, -40, 1.4f, 1.6f).Oval(8, -9, 1.8f, 1.1f);
                case "wave":
                    return new Ink(-24, -66, 24, 4).Move(-23, 4).Bend(-16, -20, -8, -40).Bend(-2, -62, 14, -60).Bend(4, -52, 8, -38).Bend(14, -18, 23, 4).Fill();
                case "heart":
                    return new Ink(-14, -28, 14, 1).Oval(-5.5f, -19, 6.5f, 6.5f).Oval(5.5f, -19, 6.5f, 6.5f).Poly(-11.6f, -16.5f, 11.6f, -16.5f, 0, -1);
                case "arrow": return new Ink(-16, -16, 16, 16).Line(5, -11, 0, 10, 0).Line(5, 2, -9, 11, 0, 2, 9);
                case "pause": return new Ink(-16, -16, 16, 16).Line(5, -5, -8, -5, 8).Line(5, 5, -8, 5, 8);
                case "gear":
                    return new Ink(-16, -16, 16, 16).Line(3.5f, -11, -5, 11, -5).Line(3.5f, -11, 6, 11, 6).Oval(5, -5, 5, 5).Oval(-5, 6, 5, 5);
                case "lock": return new Ink(-16, -18, 16, 14).Block(-10, -3, 20, 15).Curve(4, -6, -3, -7, -15, 0, -15).Curve(4, 0, -15, 7, -15, 6, -3);
                case "window": return new Ink(-6, -20, 6, 0).Arch(-5, 0, 10, 18);
                case "door": return new Ink(-46, -146, 46, 0).Arch(-43, 0, 86, 142);
                case "ring":
                {
                    // A thin circle, for the touch buttons.
                    var k = new Ink(-16, -16, 16, 16, 8f);
                    for (int i = 0; i < 48; i++)
                    {
                        float a = i / 48f * Mathf.PI * 2f, b = (i + 1) / 48f * Mathf.PI * 2f;
                        k.Line(0.7f, Mathf.Cos(a) * 15.4f, Mathf.Sin(a) * 15.4f, Mathf.Cos(b) * 15.4f, Mathf.Sin(b) * 15.4f);
                    }
                    return k;
                }
                // Small things on and in the ground. Three kinds of each.
                case "tuft":
                {
                    var k = new Ink(-14, -14, 14, 2);
                    for (int i = 0; i < 9; i++)
                    {
                        float r = Scenery.Rnd(frame * 20 + i), x = (i - 4) * 1.5f;
                        k.Curve(1.1f, x, 2, x * 1.2f, -5 * r, x * 1.6f + (r - 0.4f) * 5, -3 - 9 * r);
                    }
                    return k;
                }
                case "pebble":
                {
                    var k = new Ink(-14, -8, 14, 2);
                    for (int i = 0; i < 3 + frame; i++)
                    {
                        float r = 1.5f + 2.6f * Scenery.Rnd(frame * 9 + i), x = -9 + i * 5.4f;
                        k.Oval(x, -r * 0.4f, r * 1.3f, r);
                    }
                    return k;
                }
                case "earth":
                {
                    var k = new Ink(-40, -20, 40, 20);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Scenery.Rnd(frame * 30 + i), b = Scenery.Rnd(frame * 30 + i + 10), c = Scenery.Rnd(frame * 30 + i + 20);
                        k.Oval(-34 + 68 * a, -16 + 32 * b, 1.5f + 4 * c * c, 1.2f + 2.4f * c * c, a - 0.5f);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float y = -10 + 18 * Scenery.Rnd(frame * 7 + i + 90);
                        k.Curve(0.9f, -36, y, -6, y - 6 + 12 * Scenery.Rnd(frame + i * 3), 34, y + 2);
                    }
                    return k;
                }
                case "edge":
                {
                    // Light that fades into the ground.
                    var k = new Ink(0, 0, 32, 14, 2f);
                    for (int y = 0; y < 14; y++) k.Block(0, y, 32, 14 - y, Mathf.Pow(1f - y / 14f, 2.2f));
                    return k;
                }
                case "flame":
                {
                    float f = swing * 3f;
                    return new Ink(-14, -44, 14, 2).Move(-11, -2).Bend(-15, -20, f, -40).Bend(15, -18, 11, -2).Bend(0, 4, -11, -2).Fill();
                }
                case "gleam": return new Ink(-7, -7, 7, 7).Curve(1.5f, -4.3f, -1.6f, -3.4f, -4.2f, -0.6f, -4.5f);
                case "foldIdle": return new Ink(-40, -54, 12, -16).Curve(1.2f, -4, -33, -9, -30, -15, -28.5f);
                case "foldRun": return new Ink(-40, -54, 12, -16).Curve(1.2f, -4, -33, -14, -29, -29, -30.5f);
                case "foldSkid": return new Ink(-40, -54, 12, -16).Curve(1.2f, -4, -33, -9, -34, -12, -42);
                // The girl and her family.
                case "limb": return new Ink(-3, -3, 3, 11).Line(4, 0, 0, 0, 8.5f);
                case "arm": return new Ink(-3, -3, 3, 9).Line(3, 0, 0, 0, 6.5f);
                case "dress": return new Ink(-14, -38, 14, -8).Move(-6, -35).To(5, -35).Bend(6, -24, 10, -12).To(-10, -12).Bend(-7, -24, -6, -35).Fill();
                case "robe": return new Ink(-14, -38, 14, -2).Move(-6, -35).To(5, -35).Bend(7, -20, 8, -6).To(-8, -6).Bend(-8, -20, -6, -35).Fill();
                case "head": return new Ink(-6, -50, 10, -32).Oval(2.5f, -41, 4.6f, 5.6f);
                case "wrapIdle": return Wrap(-18, -28);
                case "wrapRun": return Wrap(-34, -31);
                case "wrapSkid": return Wrap(-13, -45);
                case "shawl": return new Ink(-14, -40, 14, -16).Move(-6, -37).To(5, -36).Bend(8, -28, 4, -20).To(-7, -24).Bend(-9, -31, -6, -37).Fill();
                case "tent": return new Ink(-60, -50, 60, 2).Move(-56, 2).Bend(-50, -46, 0, -46).Bend(50, -46, 56, 2).Fill();
            }
            Debug.LogError("Geeddi: no drawing named " + name);
            return new Ink(-8, -8, 8, 8).Oval(0, 0, 8, 8);
        }

        static Ink Wrap(float tailX, float tailY)
        {
            return new Ink(-40, -54, 12, -16).Move(4, -49).Bend(-9, -52, -8, -38).Bend(-14, -30, tailX, tailY)
                .Bend(-16, -23, -9, -24).Bend(4, -20, 7, -31).Bend(3, -36, 4, -49).Fill();
        }

        public static Ink Acacia(Ink k, float x, float y, float s)
        {
            k.Curve(7 * s, x, y + 4 * s, x - 3 * s, y - 30 * s, x + 4 * s, y - 52 * s);
            k.Curve(4 * s, x + 2 * s, y - 34 * s, x - 10 * s, y - 54 * s, x - 34 * s, y - 72 * s);
            k.Curve(4 * s, x + 4 * s, y - 48 * s, x + 14 * s, y - 60 * s, x + 34 * s, y - 76 * s);
            k.Line(4 * s, x + 3 * s, y - 46 * s, x, y - 70 * s);
            return k.Move(x - 64 * s, y - 68 * s).Bend(x - 52 * s, y - 86 * s, x - 24 * s, y - 86 * s)
                .Bend(x - 6 * s, y - 100 * s, x + 18 * s, y - 92 * s).Bend(x + 58 * s, y - 94 * s, x + 66 * s, y - 72 * s)
                .Bend(x + 30 * s, y - 64 * s, x + 4 * s, y - 70 * s).Bend(x - 30 * s, y - 62 * s, x - 64 * s, y - 68 * s).Fill();
        }

        // The back of the cow is the line y = 0, from x = 0 to x = L.
        static Ink CowBody(float L)
        {
            var k = new Ink(-12, -70, L + 42, 52);
            float[] legs = { 0.05f, 0.17f, 0.8f, 0.92f };
            for (int i = 0; i < 4; i++) k.Line(5, L * legs[i] + 3, 18, L * legs[i] + 3, 48);
            k.Move(0, 0).To(L, 0).Bend(L + 8, 14, L - 4, 25).Bend(L / 2, 32, 6, 26).Bend(-5, 14, 0, 0).Fill();
            k.Poly(L - 10, 2, L + 10, -32, L + 24, -24, L + 3, 20);
            k.Curve(2.4f, 0, 3, -9, 12, -7, 34);
            k.Poly(L + 8, -34, L + 20, -36, L + 38, -18, L + 33, -12, L + 16, -20);
            return k.Curve(3, L + 12, -34, L - 6, -50, L + 8, -66).Curve(3, L + 18, -35, L + 38, -46, L + 28, -66);
        }

        static Ink CowStripes(float L)
        {
            var k = new Ink(-12, -70, L + 42, 52);
            for (int i = 0; i < 4; i++) k.Line(1.8f, L - 3 + i * 4, -5 - i * 6, L + 9 + i * 4, 3 - i * 6);
            for (float q = 14; q < L - 14; q += 20) k.Curve(2, q, 5, q + 4, 13, q, 21);
            return k;
        }

        static Ink Antelope(float s)
        {
            var k = new Ink(-12, -68, 84, 48);
            k.Line(3.4f, 8, 8, 2 - s, 24, -2 - s, 44).Line(3.4f, 14, 8, 14 + s, 26, 10 + s, 44);
            k.Line(3.4f, 46, 6, 50 - s, 24, 46 - s, 44).Line(3.4f, 52, 6, 58 + s, 24, 57 + s, 44);
            k.Move(0, 0).Bend(26, 5, 50, -6).Bend(62, 4, 52, 14).Bend(28, 20, 6, 15).Bend(-4, 10, 0, 0).Fill();
            k.Poly(44, 0, 58, -27, 66, -25, 56, 10).Poly(56, -33, 65, -34, 80, -22, 77, -18, 62, -22);
            return k.Curve(2.6f, 59, -32, 50, -48, 46, -64).Curve(2.6f, 63, -33, 56, -48, 54, -65);
        }

        static Ink Dog(float s)
        {
            var k = new Ink(-18, -36, 80, 44);
            k.Line(4, 6, 14, -s, 26, -1 - s, 40).Line(4, 12, 14, 14 + s, 28, 11 + s, 40);
            k.Line(4, 42, 14, 46 - s, 28, 44 - s, 40).Line(4, 47, 14, 54 + s, 26, 54 + s, 40);
            k.Move(0, 4).Bend(24, -1, 46, 1).Bend(58, 8, 46, 20).Bend(26, 14, 6, 19).Bend(-4, 12, 0, 4).Fill();
            k.Poly(40, 4, 50, -16, 60, -12, 52, 12).Poly(48, -20, 60, -20, 76, -10, 74, -5, 56, -6).Poly(49, -18, 47, -31, 56, -20);
            return k.Curve(3.4f, 1, 6, -14, -2, -8, -16);
        }

        static Ink Qori(float st)
        {
            var k = new Ink(-44, -110, 68, 4);
            k.Line(9, -12, -30, -16 + st * 12, -14, -14 + st * 18, -4).Line(9, -4, -30, 2 - st * 12, -15, -4 - st * 18, -4);
            k.Move(-20, -28).Bend(-28, -58, 2, -80).Bend(24, -90, 32, -70).Bend(26, -46, 4, -26).Bend(-10, -20, -20, -28).Fill();
            k.Poly(-18, -52, -20, -64, -10, -63, -9, -75, 0, -73, 4, -85, 12, -80, 14, -68);
            k.Poly(16, -86, 13, -104, 25, -92, 30, -106, 36, -89, 62, -76, 60, -68, 44, -66, 26, -62);
            k.Poly(44, -65, 58, -66, 52, -59, 40, -60);
            k.Line(7, 16, -60, 34, -46, 38 + st * 8, -26);
            for (int q = -4; q <= 4; q += 4) k.Line(2, 38 + st * 8, -26, 42 + st * 8 + q, -17);
            return k.Line(7, 2, -60, 18, -44, 14 - st * 9, -24);
        }
    }
}

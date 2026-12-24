using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Drawings of Somali things: the aqal, the loaded camel, milk vessels, the dabqaad, the
    /// beden, carved doors and woven patterns. Art.Get finds them by name.
    /// They are simple shapes drawn from written descriptions. Sources are in docs/CULTURE.md.
    /// The ground is y = 0 and up is negative, as everywhere in Ink.
    /// </summary>
    public static class SomaliArt
    {
        /// <summary>Returns null when the name is not one of these drawings.</summary>
        public static Ink Draw(string name)
        {
            switch (name)
            {
                // The nomads' house: a round frame of bent branches, covered with woven mats.
                case "aqal": return Aqal(new Ink(-62, -72, 62, 4), 0, 0, 1f).Lit(2f, 0.8f);
                case "aqalMats":
                {
                    var k = new Ink(-62, -72, 62, 4);
                    for (int row = 0; row < 3; row++)
                    {
                        float y = -14 - row * 17, half = Dome(y) - 3;
                        for (float x = -half; x < half - 4; x += 8) k.Line(1.7f, x, y, x + 4, y - 5, x + 8, y);
                        k.Line(1.1f, -half, y + 3.5f, half, y + 3.5f).Line(1.1f, -half, y - 8.5f, half, y - 8.5f);
                    }
                    return k;
                }
                case "aqalDoor": return new Ink(-14, -40, 14, 2).Move(-11, 1).Bend(-12, -34, 0, -35).Bend(12, -34, 11, 1).Fill();
                case "camel": return Camel(new Ink(-66, -118, 78, 4));
                case "camelLoad": return CamelLoad(new Ink(-66, -132, 78, 4));
                case "camelCloth":
                {
                    var k = new Ink(-66, -132, 78, 4);
                    for (int i = 0; i < 5; i++) k.Line(2f, -27 + i * 10, -76, -29 + i * 11, -50);
                    return k.Line(2f, -31, -55, 21, -55).Curve(2.2f, 33, -74, 38, -67, 43, -72).Oval(39, -64, 2.6f, 3.4f);
                }
                case "camelPacked": return CamelLoad(Camel(new Ink(-66, -132, 78, 4)));
                // A tall milk vessel, woven so tightly that it holds milk, with straps and a cup as lid.
                case "haan":
                    return new Ink(-14, -46, 14, 2).Move(-6, 1).Bend(-14, -14, -7, -30).To(-5, -35).To(5, -35).To(7, -30).Bend(14, -14, 6, 1).Fill()
                        .Move(-6.5f, -34).Bend(-5, -44, 0, -44).Bend(5, -44, 6.5f, -34).Fill();
                case "haanBands":
                {
                    var k = new Ink(-14, -46, 14, 2);
                    for (float x = -8; x < 7; x += 4) k.Line(1.1f, x, -18, x + 2, -22, x + 4, -18);
                    return k.Line(1.2f, -9.5f, -14, 9.5f, -14).Line(1.2f, -8.5f, -26, 8.5f, -26).Line(1.2f, -6, -35, 6, -35);
                }
                // The incense burner: a carved white stone cup on a foot, with a handle.
                case "dabqaad":
                    return new Ink(-20, -40, 20, 2).Poly(-11, 1, -7, -12, 7, -12, 11, 1).Poly(-6, -10, -13, -30, 13, -30, 6, -10)
                        .Curve(2.6f, 11, -27, 20, -20, 7, -12).Curve(2.6f, -11, -27, -20, -20, -7, -12);
                case "dabqaadCuts":
                {
                    var k = new Ink(-20, -40, 20, 2);
                    for (int i = -1; i <= 1; i++) k.Poly(i * 6 - 2.4f, -26, i * 6 + 2.4f, -26, i * 5, -19).Poly(i * 5 - 2, -3, i * 5 + 2, -3, i * 4, -9);
                    return k;
                }
                // A frankincense tree: short, many stems from one foot, small bunches of leaves at the ends.
                case "incenseTree":
                {
                    var k = new Ink(-46, -84, 46, 4);
                    float[] tip = { -34, -46, -18, -62, 0, -72, 17, -64, 35, -50 };
                    k.Oval(0, -1, 11, 5);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = tip[i * 2], y = tip[i * 2 + 1];
                        k.Curve(5.5f, (i - 2) * 2.5f, 0, x * 0.35f, y * 0.35f, x * 0.6f, y * 0.72f);
                        k.Curve(2.6f, x * 0.6f, y * 0.72f, x * 0.8f, y * 0.85f, x, y).Curve(2.2f, x * 0.6f, y * 0.72f, x * 0.55f, y * 0.9f, x * 0.6f - 5, y - 4);
                        for (int q = 0; q < 6; q++)
                        {
                            float a = q * 1.05f + i;
                            k.Oval(x + Mathf.Cos(a) * 5, y + Mathf.Sin(a) * 3.5f, 4, 2.2f, a).Oval(x * 0.6f - 5 + Mathf.Cos(a) * 4, y - 4 + Mathf.Sin(a) * 3, 3.2f, 1.8f, a);
                        }
                    }
                    return k.Lit(1.2f, 0.8f);
                }
                // The old Somali sailing boat with its tall stern post.
                case "beden": return Beden(new Ink(-72, -132, 78, 22), 0, 0, 1f);
                case "bedenHull": return BedenHull(new Ink(-72, -132, 78, 22), 0, 0, 1f);
                case "bedenStitches":
                {
                    // The planks were sewn together with coconut rope.
                    var k = new Ink(-72, -132, 78, 22);
                    for (float x = -40; x < 40; x += 6) k.Line(1f, x, 5, x + 3, 9);
                    return k;
                }
                case "net":
                {
                    var k = new Ink(-34, -44, 34, 4);
                    k.Line(3, -30, 2, -28, -40).Line(3, 30, 2, 28, -40);
                    for (int i = 0; i < 5; i++) k.Curve(1f, -28, -38 + i * 8, 0, -26 + i * 9, 28, -38 + i * 8);
                    for (int i = 1; i < 9; i++) k.Line(1f, -28 + i * 6.2f, -37 + 5 * Mathf.Sin(i / 9f * 3.14f), -28 + i * 6.2f, -4);
                    return k;
                }
                // Striped cotton cloth, as woven on the Benaadir coast, hung up to dry.
                case "cloth":
                    return new Ink(-46, -72, 46, 4).Line(2.6f, -42, 2, -42, -68).Line(2.6f, 42, 2, 42, -68).Curve(1.2f, -42, -66, 0, -60, 42, -66)
                        .Move(-32, -64).To(-6, -62).Bend(-9, -40, -5, -20).Bend(-20, -15, -34, -21).Bend(-30, -42, -32, -64).Fill()
                        .Move(2, -62).To(30, -64).Bend(27, -42, 32, -26).Bend(18, -21, 1, -27).Bend(5, -44, 2, -62).Fill();
                case "clothStripes":
                {
                    var k = new Ink(-46, -72, 46, 4);
                    for (int i = 0; i < 4; i++) k.Curve(i % 2 == 0 ? 2.4f : 1.2f, -29 + i * 7, -62, -27 + i * 6, -40, -30 + i * 8, -20);
                    for (int i = 0; i < 4; i++) k.Curve(i % 2 == 0 ? 1.2f : 2.4f, 6 + i * 7, -61, 8 + i * 6, -42, 6 + i * 8, -26);
                    return k;
                }
                // Carved wooden door of the old coast towns.
                case "carvedDoor":
                    return new Ink(-32, -82, 32, 2).Block(-29, -78, 58, 79).Poly(-32, -78, 32, -78, 29, -82, -29, -82);
                // Houses and the round minaret, for the world map.
                case "oldTown":
                {
                    var k = new Ink(-60, -112, 60, 4);
                    k.Block(-56, -46, 34, 48).Block(-58, -48, 38, 4).Block(20, -58, 36, 60).Block(18, -60, 40, 4).Block(-24, -30, 46, 32);
                    Scenery.RoundTower(k, 0, -28, 0.8f);
                    return k;
                }
                case "carving": return Carving(new Ink(-32, -82, 32, 2));
                case "rosette": return Rosette(new Ink(-12, -12, 12, 12), 0, 0, 10);
                // One woven strip, 1 unit wide. It repeats without a seam.
                case "weave":
                {
                    var k = new Ink(0, 0, 32, 10);
                    for (int i = 0; i < 4; i++) k.Poly(i * 8, 5, i * 8 + 4, 1.6f, i * 8 + 8, 5, i * 8 + 4, 8.4f);
                    return k.Block(0, 0, 32, 0.9f).Block(0, 9.1f, 32, 0.9f);
                }
                // The girl and her family.
                case "dressBands":
                    return new Ink(-14, -38, 14, -8).Line(1.6f, -9, -14.5f, 9, -14.5f).Line(0.9f, -8.4f, -17.5f, 8.2f, -17.5f)
                        .Line(1.3f, -3.5f, -24, -5, -18).Line(1.3f, 1, -24, 1, -18).Line(1.3f, 5, -24, 6, -18);
                case "necklace":
                    return new Ink(-8, -40, 12, -24).Oval(-1.5f, -33.5f, 1.4f, 1.4f).Oval(0.8f, -32, 1.6f, 1.6f).Oval(3.6f, -31.6f, 1.9f, 1.9f).Oval(6, -33, 1.4f, 1.4f);
                case "wrapCloth":
                {
                    // The checked cloth that men wear around the waist.
                    var k = new Ink(-14, -38, 14, -2);
                    for (int i = 0; i < 3; i++) k.Line(1f, -7 + i * 0.3f, -19 + i * 5, 7 - i * 0.1f, -19 + i * 5);
                    return k.Line(1f, -4, -21, -5, -7).Line(1f, 0, -21, 0, -7).Line(1f, 4, -21, 4.6f, -7);
                }
                case "cap": return new Ink(-6, -54, 12, -40).Move(-2.2f, -43.5f).To(-1.6f, -48.5f).Bend(2.5f, -50.5f, 6.4f, -48.5f).To(7, -44.5f).Bend(2, -46, -2.2f, -43.5f).Fill();
                // Rock paintings, in the manner of Laas Geel.
                case "wallCow": return WallCow(new Ink(-12, -60, 80, 50), 0, 0, 1f);
                case "wallHerder": return WallHerder(new Ink(-16, -44, 16, 4), 0, 0, 1f);
                case "wallGiraffe": return WallGiraffe(new Ink(-20, -88, 44, 4), 0, 0, 1f);
            }
            return null;
        }

        static float Dome(float y) { return 57f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(-y / 64f, 2.4f))); }

        /// <summary>The aqal as one shape. The background scenery uses it too.</summary>
        public static Ink Aqal(Ink k, float x, float y, float s)
        {
            k.Move(x - 57 * s, y + 3 * s);
            for (int i = 1; i <= 24; i++)
            {
                float a = Mathf.PI * (1f - i / 25f);
                k.To(x + Mathf.Cos(a) * 57 * s, y - Mathf.Pow(Mathf.Sin(a), 0.84f) * 64 * s);
            }
            k.To(x + 57 * s, y + 3 * s).Fill();
            // Ends of the branches that hold the mats down.
            return k.Line(2 * s, x - 20 * s, y - 58 * s, x - 26 * s, y - 69 * s).Line(2 * s, x + 14 * s, y - 60 * s, x + 21 * s, y - 70 * s);
        }

        public static Ink Camel(Ink k) { return Camel(k, 0, 0, 1f); }

        /// <summary>A camel with one hump, walking to the right.</summary>
        public static Ink Camel(Ink k, float x, float y, float s)
        {
            float[] legs = { -30, -36, -33, -23, -20, -25, 14, 20, 15, 23, 17, 27 }; // hip, knee, foot
            for (int i = 0; i < 4; i++)
            {
                k.Line(6 * s, x + legs[i * 3] * s, y - 46 * s, x + legs[i * 3 + 1] * s, y - 24 * s);
                k.Line(3.6f * s, x + legs[i * 3 + 1] * s, y - 24 * s, x + legs[i * 3 + 2] * s, y);
                k.Oval(x + (legs[i * 3 + 2] + 1.5f) * s, y - 1.5f * s, 4.4f * s, 2.4f * s);
            }
            k.Move(x - 38 * s, y - 58 * s).Bend(x - 34 * s, y - 72 * s, x - 20 * s, y - 73 * s).Bend(x - 12 * s, y - 92 * s, x - 3 * s, y - 91 * s)
                .Bend(x + 8 * s, y - 88 * s, x + 14 * s, y - 72 * s).Bend(x + 28 * s, y - 72 * s, x + 32 * s, y - 62 * s)
                .Bend(x + 30 * s, y - 44 * s, x + 14 * s, y - 42 * s).Bend(x - 8 * s, y - 36 * s, x - 28 * s, y - 44 * s).Bend(x - 40 * s, y - 48 * s, x - 38 * s, y - 58 * s).Fill();
            // The long curved neck, the head and the tail.
            k.Curve(12 * s, x + 25 * s, y - 60 * s, x + 44 * s, y - 52 * s, x + 47 * s, y - 78 * s);
            k.Curve(8 * s, x + 47 * s, y - 76 * s, x + 48 * s, y - 92 * s, x + 52 * s, y - 100 * s);
            k.Move(x + 46 * s, y - 101 * s).Bend(x + 50 * s, y - 109 * s, x + 58 * s, y - 106 * s).Bend(x + 70 * s, y - 103 * s, x + 74 * s, y - 97 * s)
                .Bend(x + 74 * s, y - 91 * s, x + 67 * s, y - 91 * s).Bend(x + 56 * s, y - 91 * s, x + 48 * s, y - 94 * s).Fill();
            k.Oval(x + 47.5f * s, y - 106 * s, 3.4f * s, 1.8f * s, 0.9f);
            return k.Curve(2.4f * s, x - 37 * s, y - 60 * s, x - 45 * s, y - 50 * s, x - 42 * s, y - 38 * s);
        }

        public static Ink CamelLoad(Ink k) { return CamelLoad(k, 0, 0, 1f); }

        /// <summary>The packed house: rolled mats and the bent branches of the aqal rising over the camel.</summary>
        public static Ink CamelLoad(Ink k, float x, float y, float s)
        {
            for (int i = 0; i < 4; i++)
                k.Curve(2.2f * s, x + (-46 + i * 6) * s, y - (62 + i * 4) * s, x + (-28 + i * 6) * s, y - (150 - i * 8) * s, x + (30 + i * 3) * s, y - (92 - i * 7) * s);
            k.Move(x - 32 * s, y - 78 * s).Bend(x - 6 * s, y - 104 * s, x + 20 * s, y - 78 * s).To(x + 22 * s, y - 52 * s).Bend(x - 4 * s, y - 45 * s, x - 32 * s, y - 52 * s).Fill();
            k.Line(8 * s, x - 32 * s, y - 80 * s, x + 20 * s, y - 80 * s).Line(6 * s, x - 26 * s, y - 89 * s, x + 14 * s, y - 89 * s);
            return k.Oval(x - 34 * s, y - 60 * s, 5 * s, 9 * s, 0.1f).Oval(x + 24 * s, y - 60 * s, 4.4f * s, 8 * s, -0.1f);
        }

        public static Ink BedenHull(Ink k, float x, float y, float s)
        {
            k.Move(x - 58 * s, y - 14 * s).Bend(x - 8 * s, y + 2 * s, x + 70 * s, y - 22 * s).Bend(x + 52 * s, y + 18 * s, x + 24 * s, y + 18 * s)
                .To(x - 40 * s, y + 18 * s).Bend(x - 54 * s, y + 12 * s, x - 58 * s, y - 14 * s).Fill();
            // The tall stern post with the rudder.
            k.Poly(x - 62 * s, y - 50 * s, x - 56 * s, y - 50 * s, x - 48 * s, y + 16 * s, x - 57 * s, y + 16 * s);
            return k.Line(3 * s, x - 4 * s, y, x + 8 * s, y - 92 * s).Line(3 * s, x - 48 * s, y - 20 * s, x + 36 * s, y - 121 * s);
        }

        public static Ink Beden(Ink k, float x, float y, float s)
        {
            BedenHull(k, x, y, s);
            return k.Move(x - 46 * s, y - 24 * s).Bend(x + 6 * s, y - 70 * s, x + 34 * s, y - 118 * s).Bend(x + 50 * s, y - 56 * s, x + 34 * s, y - 14 * s)
                .Bend(x - 4 * s, y - 24 * s, x - 46 * s, y - 24 * s).Fill();
        }

        /// <summary>A flower with twelve petals in a ring, a pattern of the old coast carvers.</summary>
        static Ink Rosette(Ink k, float x, float y, float r)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                k.Oval(x + Mathf.Cos(a) * r * 0.58f, y + Mathf.Sin(a) * r * 0.58f, r * 0.3f, r * 0.1f, a);
            }
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f, b = a + Mathf.PI / 12f;
                k.Line(r * 0.09f, x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r);
            }
            return k;
        }

        static Ink Carving(Ink k)
        {
            k.Line(1.2f, -25, 0, -25, -66, 25, -66, 25, 0).Line(1.4f, 0, 0, 0, -62);
            for (int i = 0; i < 6; i++) k.Poly(-24 + i * 8, -72, -20 + i * 8, -75.5f, -16 + i * 8, -72, -20 + i * 8, -68.5f);
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 3; row++)
                    if (row == 1) for (int q = 0; q < 2; q++) k.Oval(side * 12.5f - 4 + q * 8, -31, 1.8f, 1.8f);
                    else Rosette(k, side * 12.5f, row == 0 ? -48 : -14, 8.5f);
            return k;
        }

        // ---------- rock paintings ----------

        /// <summary>Painted cattle have a striped neck, curved horns and no detail in the face.</summary>
        public static Ink WallCow(Ink k, float x, float y, float s)
        {
            k.Move(x, y).To(x + 50 * s, y).Bend(x + 56 * s, y + 10 * s, x + 46 * s, y + 18 * s).Bend(x + 24 * s, y + 24 * s, x + 4 * s, y + 18 * s).Bend(x - 5 * s, y + 10 * s, x, y).Fill();
            for (int j = 0; j < 4; j++) k.Line(3.4f * s, x + (5 + j * 14) * s, y + 14 * s, x + (5 + j * 14) * s, y + 40 * s);
            for (int j = 0; j < 5; j++) k.Line(1.6f * s, x + (49 + j * 3.6f) * s, y + (15 - j * 6) * s, x + (45 + j * 3.6f) * s, y - (3 + j * 5) * s);
            k.Oval(x + 67 * s, y - 20 * s, 7 * s, 4 * s, 0.5f);
            k.Curve(2.4f * s, x + 62 * s, y - 23 * s, x + 46 * s, y - 38 * s, x + 58 * s, y - 52 * s).Curve(2.4f * s, x + 67 * s, y - 24 * s, x + 84 * s, y - 34 * s, x + 74 * s, y - 52 * s);
            return k.Curve(1.8f * s, x, y + 2 * s, x - 8 * s, y + 12 * s, x - 6 * s, y + 30 * s);
        }

        /// <summary>A person with raised arms, standing among the cattle.</summary>
        public static Ink WallHerder(Ink k, float x, float y, float s)
        {
            k.Line(3 * s, x - 5 * s, y, x - 2 * s, y - 15 * s).Line(3 * s, x + 5 * s, y, x + 2 * s, y - 15 * s);
            k.Poly(x - 6 * s, y - 32 * s, x + 6 * s, y - 32 * s, x + 4 * s, y - 13 * s, x - 4 * s, y - 13 * s).Oval(x, y - 37 * s, 3.2f * s, 3.8f * s);
            return k.Line(2.2f * s, x - 5 * s, y - 31 * s, x - 12 * s, y - 28 * s, x - 13 * s, y - 40 * s).Line(2.2f * s, x + 5 * s, y - 31 * s, x + 12 * s, y - 28 * s, x + 13 * s, y - 40 * s);
        }

        public static Ink WallGiraffe(Ink k, float x, float y, float s)
        {
            k.Line(2.8f * s, x - 12 * s, y, x - 11 * s, y - 28 * s).Line(2.8f * s, x - 6 * s, y, x - 7 * s, y - 28 * s).Line(2.8f * s, x + 9 * s, y, x + 9 * s, y - 32 * s).Line(2.8f * s, x + 15 * s, y, x + 13 * s, y - 32 * s);
            k.Poly(x - 15 * s, y - 38 * s, x + 14 * s, y - 45 * s, x + 17 * s, y - 28 * s, x - 13 * s, y - 25 * s);
            k.Line(5 * s, x + 13 * s, y - 38 * s, x + 26 * s, y - 76 * s).Oval(x + 31 * s, y - 77 * s, 7 * s, 3 * s, 0.35f);
            return k.Line(1.6f * s, x + 26 * s, y - 79 * s, x + 25 * s, y - 86 * s).Line(1.8f * s, x - 14 * s, y - 36 * s, x - 18 * s, y - 22 * s);
        }
    }
}

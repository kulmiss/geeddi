using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Geeddi
{
    /// <summary>
    /// Turns the text map of a LevelData into a playable level.
    /// Tile (column 0, bottom row) has its bottom-left corner at world position (0, 0).
    /// </summary>
    public class LevelBuilder
    {
        public Transform Root { get; private set; }
        public Vector2 PlayerStart { get; private set; }
        public Rect Bounds { get; private set; }
        public int BeadCount { get; private set; }
        public readonly List<Painting> Paintings = new List<Painting>();
        public readonly List<Chaser> Chasers = new List<Chaser>();

        static Tile tile;
        string[] rows;
        int width, height;
        WorldData world;
        GameDatabase database;

        char At(int x, int y)
        {
            if (x < 0 || y < 0 || y >= height) return '.';
            string row = rows[height - 1 - y];
            return x < row.Length ? row[x] : '.';
        }

        /// <summary>Top of the ground in this column, or NaN over a gap.</summary>
        public float GroundTop(float worldX)
        {
            int x = Mathf.FloorToInt(worldX);
            if (x < 0) x = 0;
            for (int y = height - 1; y >= 0; y--)
                if (At(x, y) == '#') return y + 1;
            return float.NaN;
        }

        public void Build(LevelData data, WorldData inWorld, GameDatabase db)
        {
            world = inWorld;
            database = db;
            rows = data.Rows();
            height = rows.Length;
            width = 0;
            for (int i = 0; i < rows.Length; i++) width = Mathf.Max(width, rows[i].Length);
            Bounds = new Rect(0f, -1.6f, width, Mathf.Max(height, 10) + 1.6f); // shows some earth below, where the thumbs are
            PlayerStart = new Vector2(2.5f, 2f);
            Root = new GameObject("Level - " + data.displayName).transform;

            BuildTilemap();
            BuildSolids();
            BuildThinPlatforms();
            BuildMovers();
            if (world.sea) BuildSea();

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Vector2 cell = new Vector2(x + 0.5f, y); // middle of the tile's bottom edge
                switch (At(x, y))
                {
                    case 'P': PlayerStart = cell; break;
                    case '^': Hazard.Create(Root, cell, world); break;
                    case 'v': Hazard.CreateWave(Root, cell, world); break;
                    case 'o': Bead.Create(Root, cell + new Vector2(0f, 0.5f)); BeadCount++; break;
                    case 'C': Checkpoint.Create(Root, cell, world.style); break;
                    case 'E': ExitGate.Create(Root, cell, world); break;
                    case 'S': if (data.enemy != null) PatrolEnemy.Create(Root, cell, data.enemy); break;
                    case '1': case '2': case '3': case '4': BuildPainting(At(x, y) - '1', x, cell); break;
                    case 'Q': Chasers.Add(Chaser.Create(Root, cell.x, DogAfter(x), cell.y)); break;
                }
            }
        }

        float DogAfter(int x)
        {
            for (int cx = x; cx < width; cx++)
            for (int y = 0; y < height; y++)
                if (At(cx, y) == '3') return cx + 0.5f;
            return float.MaxValue;
        }

        void BuildTilemap()
        {
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(Root, false);
            gridGo.AddComponent<Grid>();
            var mapGo = new GameObject("Ground Tilemap");
            mapGo.transform.SetParent(gridGo.transform, false);
            var map = mapGo.AddComponent<Tilemap>();
            var renderer = mapGo.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = 1;
            if (Shapes.Unlit != null) renderer.sharedMaterial = Shapes.Unlit;

            if (tile == null) tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Shapes.Square;
            tile.color = world.ground;
            tile.colliderType = Tile.ColliderType.None; // the solid boxes below do the collisions

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (At(x, y) == '#')
                {
                    map.SetTile(new Vector3Int(x, y, 0), tile);
                    // Continue the ground below the level, so tall screens never show an edge.
                    if (y == 0) for (int d = 1; d <= 3; d++) map.SetTile(new Vector3Int(x, -d, 0), tile);
                }

            // The lit edge along the top of every stretch of ground.
            for (int y = 0; y < height; y++)
            {
                int x = 0;
                while (x < width)
                {
                    if (At(x, y) != '#' || At(x, y + 1) == '#') { x++; continue; }
                    int from = x;
                    while (x < width && At(x, y) == '#' && At(x, y + 1) != '#') x++;
                    Strip(from, x, y + 1f);
                    if (world.style == WorldStyle.Town) Windows(from, x, y);
                    Details(from, x, y);
                    foreach (var d in Decor.Plan(world.style, from, x, y + 1f, Free, world.near, world.ground, world.rim))
                        Shapes.Make(d.art, Root, Art.Get(d.art), d.color, new Vector2(d.x, d.y), new Vector2(d.sx, d.sy), d.order);
                }
            }
        }

        void Strip(float x0, float x1, float top)
        {
            Color shine = world.rim;
            shine.a = 0.4f;
            Shapes.Make("Shine", Root, Art.Get("edge"), shine, new Vector2(x0, top), new Vector2(x1 - x0, 1f), 2);
            Shapes.Make("Edge", Root, Shapes.Square, world.rim, new Vector2((x0 + x1) * 0.5f, top - 0.05f), new Vector2(x1 - x0, 0.1f), 2);
        }

        /// <summary>Grass, stones and earth, so the ground is not an empty dark block.</summary>
        void Details(int x0, int x1, int y)
        {
            float top = y + 1f;
            int seed = x0 * 13 + y * 7;
            bool grass = world.style != WorldStyle.Cave && world.style != WorldStyle.Town;
            for (float x = x0 + 0.7f; x < x1 - 0.6f; x += 1.1f + 1.3f * Scenery.Rnd(seed))
            {
                seed++;
                int kind = (int)(Scenery.Rnd(seed + 50) * 2.99f), column = Mathf.FloorToInt(x);
                // Keep clear of thorns, so nothing harmless looks dangerous.
                if (Danger(column - 1, y + 1) || Danger(column, y + 1) || Danger(column + 1, y + 1)) continue;
                bool stone = !grass || Scenery.Rnd(seed + 90) < 0.25f;
                Shapes.Make("Detail", Root, Art.Get((stone ? "pebble" : "tuft") + kind), world.ground, new Vector2(x, top), Vector2.one, 1);
            }
            Color earth = world.rim;
            for (float x = x0 + 1.3f; x < x1 - 1.2f; x += 2.1f)
                for (int row = 0; row < 3; row++)
                {
                    seed++;
                    float deep = 0.85f + row * 1.25f + 0.4f * Scenery.Rnd(seed + 9);
                    earth.a = 0.14f - 0.035f * row;
                    Shapes.Make("Earth", Root, Art.Get("earth" + (int)(Scenery.Rnd(seed) * 2.99f)), earth, new Vector2(x, top - deep), Vector2.one, 2);
                }
        }

        /// <summary>True when a column has nothing that matters for playing, so decoration may stand there.</summary>
        bool Free(int x)
        {
            for (int y = 0; y < height; y++)
            {
                if ("^vCQP-".IndexOf(At(x, y)) >= 0) return false;
                // The doorway and the painted rocks are wide, and walking enemies must be easy to see.
                for (int near = -9; near <= 9; near++)
                    if (At(x + near, y) == 'E') return false;
                for (int near = -3; near <= 3; near++)
                    if ("S1234".IndexOf(At(x + near, y)) >= 0) return false;
            }
            return true;
        }

        bool Danger(int x, int y)
        {
            char c = At(x, y);
            return c == '^' || c == 'v';
        }

        void Windows(int x0, int x1, int y)
        {
            if (y < 1) return;
            var window = Art.Get("window");
            for (int x = x0 + 1; x < x1 - 1; x += 3)
                if ((x * 7 + y) % 5 != 0)
                    Shapes.Make("Window", Root, window, Shapes.Hex("#ffbf66"), new Vector2(x + 0.5f, y - 0.6f), Vector2.one, 2);
        }

        /// <summary>
        /// Joins ground tiles into as few boxes as possible. Large boxes have no seams,
        /// so the player never catches on the edge between two tiles.
        /// </summary>
        void BuildSolids()
        {
            var go = new GameObject("Ground Colliders");
            go.transform.SetParent(Root, false);
            // Stretches of the same height become one box each, from the bottom to the top.
            // Floating blocks are not used in the levels, so this covers everything.
            int x = 0;
            while (x < width)
            {
                float top = GroundTop(x + 0.5f);
                int from = x;
                while (x < width && SameTop(GroundTop(x + 0.5f), top)) x++;
                if (float.IsNaN(top)) continue;
                AddBox(go, from, -3f, x - from, top + 3f);
            }
            AddBox(go, -1f, -10f, 1f, 60f); // so the player cannot walk out of the level on the left
        }

        static bool SameTop(float a, float b)
        {
            return float.IsNaN(a) ? float.IsNaN(b) : a == b;
        }

        static void AddBox(GameObject go, float x, float y, float w, float h)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(w, h);
            box.offset = new Vector2(x + w * 0.5f, y + h * 0.5f);
        }

        void BuildThinPlatforms()
        {
            foreach (var run in Runs('-'))
            {
                var go = new GameObject("Thin Platform");
                go.transform.SetParent(Root, false);
                go.transform.position = new Vector3(run.center.x, run.y + 1f, 0f);
                Shapes.Make("Board", go.transform, Shapes.Square, world.ground, new Vector2(0f, -0.2f), new Vector2(run.width, 0.4f), 1);
                Shapes.Make("Edge", go.transform, Shapes.Square, world.rim, new Vector2(0f, -0.05f), new Vector2(run.width, 0.1f), 2);
                Color weave = world.rim;
                weave.a = 0.7f;
                for (int i = 0; i < run.width; i++) Shapes.Make("Weave", go.transform, Art.Get("weave"), weave, new Vector2(i - run.width * 0.5f, -0.1f), new Vector2(1f, 0.8f), 2);
                var box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(run.width, 0.3f);
                box.offset = new Vector2(0f, -0.15f);
                OneWay.Apply(box);
            }
        }

        void BuildMovers()
        {
            foreach (var run in Runs('m'))
            {
                var go = new GameObject("Dhow");
                go.transform.SetParent(Root, false);
                Shapes.Make("Sail", go.transform, Art.Get("dhowSail"), Shapes.Hex("#ffdca8"), new Vector2(0f, -0.4f), new Vector2(0.8f, 0.8f), -2);
                Shapes.Make("Hull", go.transform, Art.Get("bedenHull"), world.ground, new Vector2(0f, -0.4f), new Vector2(1f, 0.8f), -1);
                Shapes.Make("Stitches", go.transform, Art.Get("bedenStitches"), world.rim, new Vector2(0f, -0.4f), new Vector2(1f, 0.8f), 0);
                Shapes.Make("Deck", go.transform, Shapes.Square, world.ground, new Vector2(0f, -0.15f), new Vector2(Motion.PlatformWidth, 0.3f), 1);
                Shapes.Make("Edge", go.transform, Shapes.Square, world.rim, new Vector2(0f, -0.05f), new Vector2(Motion.PlatformWidth, 0.1f), 2);
                MovingPlatform.Add(go, run.xMin, run.xMax, Motion.PlatformWidth, run.y + 1f, MovingPlatform.DhowSpeed);
            }
        }

        void BuildSea()
        {
            Color deep = Color.Lerp(world.mid, world.ground, 0.35f);
            Shapes.Make("Sea", Root, Shapes.Square, deep, new Vector2(width * 0.5f, -1.2f), new Vector2(width + 40f, 4.6f), 0);
            Shapes.Make("Surface", Root, Shapes.Square, world.hazardTip, new Vector2(width * 0.5f, 1.08f), new Vector2(width + 40f, 0.07f), 0);
        }

        /// <summary>Every sideways run of one character.</summary>
        List<Rect> Runs(char c)
        {
            var list = new List<Rect>();
            for (int y = 0; y < height; y++)
            {
                int x = 0;
                while (x < width)
                {
                    if (At(x, y) != c) { x++; continue; }
                    int from = x;
                    while (x < width && At(x, y) == c) x++;
                    list.Add(new Rect(from, y, x - from, 1f));
                }
            }
            return list;
        }

        void BuildPainting(int kind, int x, Vector2 cell)
        {
            if (database.paintings == null || kind >= database.paintings.Length || database.paintings[kind] == null) return;
            var data = database.paintings[kind];
            var region = new Rect(cell.x, cell.y - 1f, 0f, 0f);
            if (data.power == PaintingPower.CowBridge || data.power == PaintingPower.HerdPlatform)
            {
                float best = float.MaxValue;
                foreach (var run in Runs('~'))
                    if (run.xMin >= x && run.xMin < best) { best = run.xMin; region = run; }
            }
            Paintings.Add(Painting.Create(Root, cell, data, region));
        }
    }
}

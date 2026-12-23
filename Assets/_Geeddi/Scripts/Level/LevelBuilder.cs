using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Geeddi
{
    /// <summary>
    /// Turns the text map of a LevelData into a playable level: a Tilemap for the ground,
    /// solid boxes to stand on, and the thorns, beads, checkpoints, enemies, painting and exit.
    /// Tile (column 0, bottom row) has its bottom-left corner at world position (0, 0).
    /// </summary>
    public class LevelBuilder
    {
        public Transform Root { get; private set; }
        public Vector2 PlayerStart { get; private set; }
        public Rect Bounds { get; private set; }
        public int BeadCount { get; private set; }
        public readonly List<Painting> Paintings = new List<Painting>();

        string[] rows;
        int width, height;
        LevelData level;

        char At(int x, int y)
        {
            if (x < 0 || y < 0 || y >= height) return '.';
            string row = rows[height - 1 - y];
            return x < row.Length ? row[x] : '.';
        }

        public void Build(LevelData data)
        {
            level = data;
            rows = data.Rows();
            height = rows.Length;
            width = 0;
            for (int i = 0; i < rows.Length; i++) width = Mathf.Max(width, rows[i].Length);
            Bounds = new Rect(0f, 0f, width, Mathf.Max(height, 10));
            PlayerStart = new Vector2(2.5f, 2f);

            Root = new GameObject("Level - " + data.displayName).transform;
            var world = data.world;
            Color ground = world != null ? world.ground : Color.black;

            BuildTilemap(ground);
            BuildSolids();

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Vector2 cell = new Vector2(x + 0.5f, y); // middle of the tile's bottom edge
                switch (At(x, y))
                {
                    case 'P': PlayerStart = cell; break;
                    case '^': Hazard.Create(Root, cell, world); break;
                    case 'o': Bead.Create(Root, cell + new Vector2(0f, 0.5f)); BeadCount++; break;
                    case 'C': Checkpoint.Create(Root, cell); break;
                    case 'E': ExitGate.Create(Root, cell); break;
                    case 'S': if (data.enemy != null) PatrolEnemy.Create(Root, cell, data.enemy); break;
                    case 'W': BuildPainting(x, y, cell); break;
                }
            }
        }

        void BuildTilemap(Color ground)
        {
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(Root, false);
            gridGo.AddComponent<Grid>();
            var mapGo = new GameObject("Ground Tilemap");
            mapGo.transform.SetParent(gridGo.transform, false);
            var map = mapGo.AddComponent<Tilemap>();
            var renderer = mapGo.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = 0;

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = Shapes.Square;
            tile.color = ground;
            tile.colliderType = Tile.ColliderType.None; // the solid boxes below do the collisions

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (At(x, y) == '#') map.SetTile(new Vector3Int(x, y, 0), tile);
        }

        /// <summary>
        /// Joins ground tiles into as few boxes as possible. Large boxes have no seams,
        /// so the player never catches on the edge between two tiles.
        /// </summary>
        void BuildSolids()
        {
            var go = new GameObject("Ground Colliders");
            go.transform.SetParent(Root, false);
            var open = new Dictionary<long, RectInt>(); // boxes that can still grow upward
            for (int y = 0; y <= height; y++)
            {
                var next = new Dictionary<long, RectInt>();
                int x = 0;
                while (x < width)
                {
                    if (At(x, y) != '#') { x++; continue; }
                    int start = x;
                    while (x < width && At(x, y) == '#') x++;
                    long key = ((long)start << 32) | (uint)x;
                    RectInt r;
                    if (open.TryGetValue(key, out r))
                    {
                        r.height += 1;
                        open.Remove(key);
                    }
                    else r = new RectInt(start, y, x - start, 1);
                    next[key] = r;
                }
                foreach (var done in open.Values) AddBox(go, done);
                open = next;
            }
            // Invisible wall on the left, so the player cannot walk out of the level.
            var wall = go.AddComponent<BoxCollider2D>();
            wall.size = new Vector2(1f, 60f);
            wall.offset = new Vector2(-0.5f, 20f);
        }

        static void AddBox(GameObject go, RectInt r)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(r.width, r.height);
            box.offset = new Vector2(r.x + r.width * 0.5f, r.y + r.height * 0.5f);
        }

        void BuildPainting(int x, int y, Vector2 cell)
        {
            if (level.painting == null) return;
            // The bridge is the first run of '~' to the right of the painting, on any row.
            int bx0 = -1, bx1 = -1, by = 0;
            for (int cx = x; cx < width && bx0 < 0; cx++)
            for (int cy = 0; cy < height; cy++)
                if (At(cx, cy) == '~') { bx0 = cx; by = cy; break; }
            if (bx0 >= 0)
            {
                bx1 = bx0;
                while (bx1 < width && At(bx1, by) == '~') bx1++;
            }
            var bridge = bx0 >= 0 ? new Rect(bx0, by, bx1 - bx0, 1f) : new Rect(cell.x, cell.y - 1f, 0f, 0f);
            Paintings.Add(Painting.Create(Root, cell, level.painting, bridge));
        }
    }
}

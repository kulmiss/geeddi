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
        const float TileUnits = Scenery.TileUnits;

        class Layer { public Transform[] tiles; public float speed, drift, y; }

        Camera cam;
        Transform root, sky, sun, glow, sea;
        readonly List<Layer> layers = new List<Layer>();
        WorldData shown;
        Transform[] dust;

        public void Show(WorldData world)
        {
            if (cam == null) cam = GetComponent<Camera>();
            if (world == shown && root != null) return;
            shown = world;
            if (root != null) Destroy(root.gameObject);
            layers.Clear();
            Art.ForgetTiles(); // one world's scenery is enough to keep in memory
            sky = sun = glow = sea = null;
            dust = null;
            root = new GameObject("Backdrop").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, 0f, 20f);
            if (world == null || world.sky == null || world.sky.Length == 0) return;

            cam.backgroundColor = world.sky[world.sky.Length - 1];
            var stops = world.sky.Length == 4 ? new[] { 0f, 0.42f, 0.76f, 1f } : null;
            sky = Shapes.Make("Sky", root, Shapes.Gradient(world.sky, stops), Color.white, Vector2.zero, Vector2.one, -100).transform;

            bool night = world.style == WorldStyle.Night;
            if (world.showSun)
            {
                Color soft = world.sun;
                soft.a = night ? 0.25f : 0.45f;
                glow = Shapes.Make("Glow", root, Shapes.Glow, soft, Vector2.zero, night ? new Vector2(9f, 9f) : new Vector2(15f, 12f), -98).transform;
                sun = Shapes.Make(night ? "Moon" : "Sun", root, Shapes.BigCircle, world.sun, Vector2.zero, night ? new Vector2(2.8f, 2.8f) : new Vector2(3.6f, 3.6f), -97).transform;
            }
            if (world.style == WorldStyle.Coast)
                sea = Shapes.Make("Sea", root, Shapes.Square, world.mid, Vector2.zero, Vector2.one, -92).transform;
            foreach (var part in Scenery.Layers(world.style, world.far, world.mid, world.near, world.sky)) AddLayer(part);
            AddDust(world);
            Place();
        }

        void AddLayer(Scenery.Part part)
        {
            var layer = new Layer { speed = part.speed, drift = part.drift, y = part.y, tiles = new Transform[3] };
            var sprite = Art.Tile(part.name, part.draw);
            for (int i = 0; i < 3; i++)
                layer.tiles[i] = Shapes.Make(part.name, root, sprite, part.color, Vector2.zero, Vector2.one, part.order).transform;
            layers.Add(layer);
        }

        /// <summary>Bright specks that float in the air.</summary>
        void AddDust(WorldData world)
        {
            Color c = world.style == WorldStyle.Night ? Shapes.Hex("#ffe9a8") : world.rim;
            c.a = 0.55f;
            dust = new Transform[14];
            for (int i = 0; i < dust.Length; i++)
            {
                float size = 0.07f + 0.09f * Scenery.Rnd(i + 300);
                dust[i] = Shapes.Make("Dust", root, Shapes.Glow, c, Vector2.zero, new Vector2(size, size), 9).transform;
            }
        }

        void LateUpdate() { Place(); }

        /// <summary>Fits the scenery to the camera. Runs every frame.</summary>
        public void Place()
        {
            if (root == null || cam == null) return;
            // The scenery is made for a picture 10 units high and grows with a wider view.
            float size = cam.orthographicSize / 5f;
            root.localScale = new Vector3(size, size, 1f);
            float h = 10f, w = h * cam.aspect, x = transform.position.x;
            if (sky != null) sky.localScale = new Vector3(w + 0.4f, h + 0.4f, 1f);
            if (sun != null)
            {
                float sunY = shown.style == WorldStyle.Night ? 2.5f : shown.style == WorldStyle.Coast ? 0.6f : 1.7f;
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
                float shift = Mathf.Repeat(x * l.speed + Time.time * l.drift, TileUnits);
                for (int k = 0; k < 3; k++)
                    l.tiles[k].localPosition = new Vector3((k - 1) * TileUnits - shift, l.y, 0f);
            }
            for (int i = 0; dust != null && i < dust.Length; i++)
            {
                float speed = 0.25f + 0.5f * Scenery.Rnd(i + 330), wide = w + 2f;
                float px = Mathf.Repeat(Scenery.Rnd(i) * 40f - x * 1.05f - Time.time * speed, wide) - wide * 0.5f;
                float py = (Scenery.Rnd(i + 360) - 0.35f) * h * 0.8f + Mathf.Sin(Time.time * speed * 1.7f + i) * 0.4f;
                dust[i].localPosition = new Vector3(px, py, 0f);
            }
        }
    }
}

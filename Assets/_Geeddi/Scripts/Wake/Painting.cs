using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// A cave painting on a rock. When the player stands close and presses Wake, it comes alive
    /// for a few seconds, blinks as a warning, then goes back to the wall.
    /// The cow becomes a bridge. Other powers are added world by world.
    /// </summary>
    public class Painting : MonoBehaviour
    {
        public PaintingData data;
        public bool IsAwake { get { return timeLeft > 0f; } }

        SpriteRenderer[] wallArt;
        GameObject alive;         // what appears when the painting wakes
        SpriteRenderer[] aliveArt;
        float timeLeft;

        public static Painting Create(Transform parent, Vector2 bottomCentre, PaintingData data, Rect bridge)
        {
            var go = new GameObject("Painting - " + data.displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;

            // The rock and the painted cow on it.
            Shapes.Make("Rock", go.transform, Shapes.Circle, data.rock, new Vector2(0f, 1.3f), new Vector2(4.2f, 3.6f), -3);
            var art = new GameObject("Wall Art");
            art.transform.SetParent(go.transform, false);
            art.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            DrawCow(art.transform, data.paint, -2, 1f);

            var p = go.AddComponent<Painting>();
            p.data = data;
            p.wallArt = art.GetComponentsInChildren<SpriteRenderer>();

            // The living version.
            p.alive = new GameObject("Alive");
            p.alive.transform.SetParent(parent, false);
            if (data.power == PaintingPower.CowBridge && bridge.width > 0f)
            {
                p.alive.transform.position = new Vector3(bridge.center.x, bridge.yMax, 0f);
                float w = bridge.width + 0.2f;
                Shapes.Make("Back", p.alive.transform, Shapes.Square, data.awake, new Vector2(0f, -0.22f), new Vector2(w, 0.44f), 2);
                Shapes.Make("Shine", p.alive.transform, Shapes.Square, Shapes.Hex("#fff7e0"), new Vector2(0f, -0.04f), new Vector2(w, 0.08f), 3);
                Shapes.Make("Head", p.alive.transform, Shapes.Circle, data.awake, new Vector2(w * 0.5f + 0.2f, 0.1f), new Vector2(0.7f, 0.6f), 2);
                Shapes.Make("LegA", p.alive.transform, Shapes.Square, data.awake, new Vector2(-w * 0.4f, -0.9f), new Vector2(0.22f, 1.0f), 1);
                Shapes.Make("LegB", p.alive.transform, Shapes.Square, data.awake, new Vector2(w * 0.4f, -0.9f), new Vector2(0.22f, 1.0f), 1);
                var box = p.alive.AddComponent<BoxCollider2D>();
                box.size = new Vector2(w, 0.44f);
                box.offset = new Vector2(0f, -0.22f);
            }
            p.aliveArt = p.alive.GetComponentsInChildren<SpriteRenderer>();
            p.alive.SetActive(false);
            return p;
        }

        static void DrawCow(Transform parent, Color c, int order, float s)
        {
            Shapes.Make("Body", parent, Shapes.Circle, c, new Vector2(0f, 0f), new Vector2(1.5f * s, 0.7f * s), order);
            Shapes.Make("Head", parent, Shapes.Circle, c, new Vector2(0.85f * s, 0.2f * s), new Vector2(0.45f * s, 0.4f * s), order);
            Shapes.Make("HornA", parent, Shapes.Triangle, c, new Vector2(0.78f * s, 0.52f * s), new Vector2(0.1f * s, 0.34f * s), order);
            Shapes.Make("HornB", parent, Shapes.Triangle, c, new Vector2(0.96f * s, 0.52f * s), new Vector2(0.1f * s, 0.34f * s), order);
            Shapes.Make("LegA", parent, Shapes.Square, c, new Vector2(-0.5f * s, -0.5f * s), new Vector2(0.12f * s, 0.6f * s), order);
            Shapes.Make("LegB", parent, Shapes.Square, c, new Vector2(0.5f * s, -0.5f * s), new Vector2(0.12f * s, 0.6f * s), order);
        }

        /// <summary>True when the player is close enough and the painting is asleep.</summary>
        public bool CanWake(Vector2 playerFeet)
        {
            return !IsAwake && Mathf.Abs(playerFeet.x - transform.position.x) < data.wakeRadius
                           && Mathf.Abs(playerFeet.y - transform.position.y) < 4f;
        }

        public void Wake(PlayerController player)
        {
            timeLeft = data.awakeSeconds;
            alive.SetActive(true);
            SetAlpha(wallArt, 0.22f);
            SetAlpha(aliveArt, 1f);
            if (data.power == PaintingPower.AntelopeHighJump && player != null) player.jumpBoost = 1.42f;
        }

        /// <summary>Sends the painting back to the wall at once. Used when the player is hurt.</summary>
        public void Sleep()
        {
            bool was = IsAwake;
            timeLeft = 0f;
            alive.SetActive(false);
            SetAlpha(wallArt, 1f);
            if (was && data.power == PaintingPower.AntelopeHighJump && GameManager.I != null && GameManager.I.Player != null)
                GameManager.I.Player.jumpBoost = 1f;
        }

        void Update()
        {
            if (timeLeft <= 0f) return;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) { Sleep(); return; }
            if (timeLeft < data.warningSeconds)
                SetAlpha(aliveArt, 0.45f + 0.4f * Mathf.Sin(timeLeft * 16f));
        }

        static void SetAlpha(SpriteRenderer[] list, float a)
        {
            for (int i = 0; i < list.Length; i++)
            {
                Color c = list[i].color;
                c.a = a;
                list[i].color = c;
            }
        }
    }
}

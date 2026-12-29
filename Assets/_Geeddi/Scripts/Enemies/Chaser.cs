using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Qori Ismaris. He waits until the player passes his start point, then hunts her along the
    /// ground, and stays close behind when she runs fast. He cannot be fought. Waking a dog painting sends him running.
    /// If she runs past the dog without waking it, he speeds up.
    /// </summary>
    public class Chaser : MonoBehaviour
    {
        public const float StartGap = 12.5f, FastSpeed = 8.5f, FleeSpeed = 6.6f;
        public const float PastDog = 4.5f, HalfWidth = 0.9f, ReachUp = 2.3f;

        enum Mode { Waiting, Hunting, Fleeing, Gone }

        public float startX, dogX;
        /// <summary>True while he is after the player, so a dog painting is worth waking.</summary>
        public bool Hunting { get { return mode == Mode.Hunting; } }

        /// <summary>True once a dog has chased him off for good.</summary>
        public bool Finished { get { return mode == Mode.Fleeing || mode == Mode.Gone; } }
        public float X { get { return x; } }

        Mode mode = Mode.Waiting;
        GameObject visual;
        float x, y;

        public static Chaser Create(Transform parent, float startX, float dogX, float groundY)
        {
            var go = new GameObject("Qori Ismaris");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Chaser>();
            c.startX = startX;
            c.dogX = dogX;
            c.y = groundY;
            c.visual = new GameObject("Visual");
            c.visual.transform.SetParent(go.transform, false);
            var body = Shapes.Make("Body", c.visual.transform, Art.Get("qori1"), Shapes.Hex("#0c0519"), Vector2.zero, Vector2.one, 14);
            Flipbook.Add(body, "qori", 9f);
            Shapes.Make("Teeth", c.visual.transform, Art.Get("qoriTeeth"), Shapes.Hex("#fff0c9"), Vector2.zero, Vector2.one, 15);
            var glow = Shapes.Make("EyeGlow", c.visual.transform, Shapes.Glow, new Color(1f, 0.83f, 0.24f, 0.7f), new Vector2(37f, 81f) / 32f, new Vector2(0.9f, 0.9f), 15);
            glow.name = "EyeGlow";
            Shapes.Make("Eye", c.visual.transform, Art.Get("qoriEye"), Shapes.Hex("#ffd33d"), Vector2.zero, Vector2.one, 16);
            c.visual.SetActive(false);
            return c;
        }

        void FixedUpdate()
        {
            var game = GameManager.I;
            if (game == null || game.Player == null || game.State != GameState.Playing || game.Down != DownKind.None || mode == Mode.Gone) return;
            float dt = Time.fixedDeltaTime;
            Vector2 player = game.Player.Feet;

            if (mode == Mode.Waiting)
            {
                if (player.x <= startX) return;
                mode = Mode.Hunting;
                x = player.x - StartGap;
                visual.SetActive(true);
                visual.transform.localScale = Vector3.one;
                Sound.Play("howl");
            }

            if (mode == Mode.Fleeing)
            {
                x -= FleeSpeed * dt;
                visual.transform.localScale = new Vector3(-1f, 1f, 1f);
                if (x < player.x - 22f)
                {
                    mode = Mode.Gone;
                    visual.SetActive(false);
                }
            }
            else x += (player.x > dogX + PastDog ? FastSpeed : Motion.Hunt(player.x - x)) * dt;

            float ground = GroundHeight();
            if (!float.IsNaN(ground)) y = Mathf.MoveTowards(y, ground, 14f * dt);
            transform.position = new Vector3(x, y, 0f);

            if (mode == Mode.Hunting && Mathf.Abs(player.x - x) < HalfWidth && player.y < y + ReachUp && player.y > y - 2f)
                game.Hurt();
        }

        /// <summary>Height of the ground under him, or NaN over a gap, which he leaps.</summary>
        float GroundHeight()
        {
            return GameManager.I.GroundTop(x);
        }

        public void Distract()
        {
            if (mode == Mode.Hunting) mode = Mode.Fleeing;
        }

        /// <summary>
        /// Puts him back after the player was hurt, unless a dog already chased him off. If she starts
        /// again beyond the dog he stays away, because there she has no way to get rid of him.
        /// </summary>
        public void ResetChase(float startsAt)
        {
            if (mode != Mode.Hunting) return;
            mode = startsAt > dogX ? Mode.Gone : Mode.Waiting;
            visual.SetActive(false);
        }
    }
}

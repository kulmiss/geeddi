using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// A cave painting on a rock. When the player stands close and presses Wake, it comes alive
    /// for a few seconds, blinks as a warning, then goes back to the wall.
    ///   Cow: becomes a bridge.        Antelope: runs beside her and she jumps twice as high.
    ///   Dog: chases Qori Ismaris off. Herd: carries her across a wide gap.
    /// </summary>
    public class Painting : MonoBehaviour
    {
        public const float HighJump = 1.42f;

        public PaintingData data;
        public bool IsAwake { get { return timeLeft > 0f; } }
        public float TimeLeft { get { return timeLeft; } }

        SpriteRenderer wallArt, ring;
        GameObject alive;
        SpriteRenderer[] aliveArt;
        MovingPlatform herd;
        float timeLeft, dogX;

        public static Painting Create(Transform parent, Vector2 bottomCentre, PaintingData data, Rect region)
        {
            var go = new GameObject("Painting - " + data.displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre;
            var p = go.AddComponent<Painting>();
            p.data = data;

            string art = ArtName(data.power);
            Shapes.Make("Rock", go.transform, Art.Get("rock"), Color.Lerp(data.rock, Color.black, 0.55f), Vector2.zero, Vector2.one, -6);
            Shapes.Make("Face", go.transform, Art.Get("rockFace"), data.rock, Vector2.zero, Vector2.one, -5);
            Shapes.Make("Cracks", go.transform, Art.Get("rockCracks"), Color.Lerp(data.rock, Color.black, 0.45f), Vector2.zero, Vector2.one, -5);
            p.ring = Shapes.Make("Ring", go.transform, Shapes.Glow, new Color(1f, 0.94f, 0.79f, 0f), new Vector2(0f, 1.8f), new Vector2(5.6f, 4.6f), -4);
            // The drawings have their back at y = 0, so they are lifted onto the rock face.
            p.wallArt = Shapes.Make("Art", go.transform, Art.Get(art), data.paint, new Vector2(-1.15f, 1.85f), new Vector2(0.8f, 0.8f), -3);

            p.alive = new GameObject("Alive");
            p.alive.transform.SetParent(parent, false);
            p.BuildAlive(region);
            p.aliveArt = p.alive.GetComponentsInChildren<SpriteRenderer>();
            p.alive.SetActive(false);
            return p;
        }

        static string ArtName(PaintingPower power)
        {
            switch (power)
            {
                case PaintingPower.AntelopeHighJump: return "antelope1";
                case PaintingPower.DogDistract: return "dog1";
                default: return "cow";
            }
        }

        void BuildAlive(Rect region)
        {
            var t = alive.transform;
            Color light = Shapes.Hex("#fff7e0"), red = Shapes.Hex("#c43a22");
            switch (data.power)
            {
                case PaintingPower.CowBridge:
                {
                    if (region.width <= 0f) return;
                    t.position = new Vector3(region.xMin, region.yMax, 0f);
                    int length = Mathf.RoundToInt(region.width * Ink.PixelsPerUnit);
                    Shapes.Make("Cow", t, Art.Cow(length, false), data.awake, Vector2.zero, Vector2.one, 6);
                    Shapes.Make("Stripes", t, Art.Cow(length, true), red, Vector2.zero, Vector2.one, 7);
                    Shapes.Make("Back", t, Shapes.Square, light, new Vector2(region.width * 0.5f, -0.05f), new Vector2(region.width, 0.1f), 7);
                    var box = alive.AddComponent<BoxCollider2D>();
                    box.size = new Vector2(region.width + 0.2f, 0.4f);
                    box.offset = new Vector2(region.width * 0.5f, -0.2f);
                    break;
                }
                case PaintingPower.HerdPlatform:
                {
                    if (region.width <= 0f) return;
                    float w = Motion.HerdWidth;
                    for (int i = 0; i < 2; i++)
                    {
                        float x = -w * 0.5f + i * w * 0.5f;
                        Color c = i == 0 ? Shapes.Hex("#f2b765") : data.awake;
                        Shapes.Make("Cow", t, Art.Cow(62, false), c, new Vector2(x, 0f), Vector2.one, 6 - i);
                        Shapes.Make("Stripes", t, Art.Cow(62, true), red, new Vector2(x, 0f), Vector2.one, 7);
                    }
                    Shapes.Make("Back", t, Shapes.Square, light, new Vector2(0f, -0.05f), new Vector2(w, 0.1f), 7);
                    herd = MovingPlatform.Add(alive, region.xMin, region.xMax, w, region.yMax, MovingPlatform.HerdSpeed);
                    break;
                }
                case PaintingPower.AntelopeHighJump:
                    Flipbook.Add(Shapes.Make("Antelope", t, Art.Get("antelope1"), data.awake, new Vector2(-0.9f, 0f), new Vector2(0.9f, 0.9f), 6), "antelope", 10f);
                    break;
                case PaintingPower.DogDistract:
                    Flipbook.Add(Shapes.Make("Dog", t, Art.Get("dog1"), data.awake, new Vector2(-1f, 0f), Vector2.one, 16), "dog", 14f);
                    break;
            }
        }

        /// <summary>True when the player is close enough and the painting is asleep and useful.</summary>
        public bool CanWake(Vector2 playerFeet)
        {
            if (IsAwake || Mathf.Abs(playerFeet.x - transform.position.x) >= data.wakeRadius
                || Mathf.Abs(playerFeet.y - transform.position.y) >= 4f) return false;
            return data.power != PaintingPower.DogDistract || (GameManager.I != null && GameManager.I.Hunted);
        }

        public void Wake(PlayerController player)
        {
            timeLeft = data.awakeSeconds;
            alive.SetActive(true);
            SetAlpha(wallArt, 0.22f);
            for (int i = 0; i < aliveArt.Length; i++) SetAlpha(aliveArt[i], 1f);
            Sound.Play("wake");
            if (data.power == PaintingPower.AntelopeHighJump) player.jumpBoost = HighJump;
            if (data.power == PaintingPower.HerdPlatform && herd != null) herd.Restart(GameManager.I.LevelTime);
            if (data.power == PaintingPower.DogDistract)
            {
                dogX = transform.position.x;
                GameManager.I.DistractHunters();
            }
        }

        /// <summary>Sends the painting back to the wall at once. Used when the player is hurt.</summary>
        public void Sleep()
        {
            bool was = IsAwake;
            timeLeft = 0f;
            alive.SetActive(false);
            SetAlpha(wallArt, 1f);
            if (was && data.power == PaintingPower.AntelopeHighJump && GameManager.I != null && GameManager.I.Player != null)
            {
                // Another antelope may still be awake.
                bool more = false;
                var all = GameManager.I.Paintings;
                for (int i = 0; all != null && i < all.Count; i++) more |= all[i].IsAwake && all[i].data.power == PaintingPower.AntelopeHighJump;
                if (!more) GameManager.I.Player.jumpBoost = 1f;
            }
        }

        void FixedUpdate()
        {
            if (timeLeft <= 0f) return;
            timeLeft -= Time.fixedDeltaTime;
            if (timeLeft <= 0f) Sleep();
        }

        void Update()
        {
            var game = GameManager.I;
            if (game == null || game.Player == null) return;
            Vector2 feet = game.Player.transform.position;

            float shine = CanWake(feet) ? 0.55f + 0.25f * Mathf.Sin(Time.time * 5f) : 0f;
            SetAlpha(ring, Mathf.MoveTowards(ring.color.a, shine, Time.deltaTime * 3f));
            if (!IsAwake) return;

            float a = timeLeft < data.warningSeconds ? 0.55f + 0.4f * Mathf.Sin(timeLeft * 16f) : 1f;
            for (int i = 0; i < aliveArt.Length; i++) SetAlpha(aliveArt[i], a);

            if (data.power == PaintingPower.AntelopeHighJump)
            {
                int dir = game.Player.Facing;
                Vector3 want = new Vector3(feet.x - dir * 1.9f, feet.y + 1.25f, 0f);
                alive.transform.position = timeLeft > data.awakeSeconds - 0.1f ? want
                    : Vector3.Lerp(alive.transform.position, want, 1f - Mathf.Exp(-10f * Time.deltaTime));
                alive.transform.localScale = new Vector3(dir, 1f, 1f);
            }
            else if (data.power == PaintingPower.DogDistract)
            {
                dogX -= 7.8f * Time.deltaTime;
                float ground = game.GroundTop(dogX);
                float y = float.IsNaN(ground) ? alive.transform.position.y : ground + 1.25f;
                alive.transform.position = new Vector3(dogX, y, 0f);
                alive.transform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        static void SetAlpha(SpriteRenderer r, float a)
        {
            Color c = r.color;
            c.a = a;
            r.color = c;
        }
    }
}

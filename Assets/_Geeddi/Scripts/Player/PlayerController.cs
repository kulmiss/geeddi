using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// Moves the girl. The feel comes from PlayerTuning: she builds speed, skids when she turns
    /// or stops, jumps in one heavy arc and lands with weight.
    /// Coyote time lets a jump work just after leaving a ledge. Jump buffer remembers a press made
    /// just before landing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CapsuleCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        public PlayerTuning tuning;

        /// <summary>1 is a normal jump. A painting can raise it for a while.</summary>
        public float jumpBoost = 1f;
        /// <summary>While true the player cannot move. Used by pause and end screens.</summary>
        public bool frozen;

        public bool Grounded { get; private set; }
        public bool Skidding { get; private set; }
        public int Facing { get; private set; }
        public Vector2 Velocity { get { return Body.GetVelocity(rb); } }
        /// <summary>The middle of her feet.</summary>
        public Vector2 Feet { get { return rb != null ? rb.position : (Vector2)transform.position; } }

        Rigidbody2D rb;
        Transform visual;
        SpriteRenderer[] renderers;
        ContactFilter2D groundFilter;
        readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        float coyote, buffer, fallSpeed, lean, squash, blink;

        const float Height = 1.5f, Width = 0.6f;

        /// <summary>Builds the player from placeholder shapes. feet is where she stands.</summary>
        public static PlayerController Create(PlayerTuning tuning, Vector2 feet)
        {
            var go = new GameObject("Player");
            go.transform.position = feet;

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f; // gravity is applied by hand, so rising and falling can differ
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(Width, Height);
            col.offset = new Vector2(0f, Height * 0.5f);
            var slippery = new PhysicsMaterial2D("PlayerNoFriction");
            slippery.friction = 0f;      // stops her sticking to walls
            slippery.bounciness = 0f;
            col.sharedMaterial = slippery;

            var player = go.AddComponent<PlayerController>();
            player.tuning = tuning;
            player.BuildVisual();
            return player;
        }

        void BuildVisual()
        {
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            visual = v.transform;
            Color skin = Shapes.Hex("#2a1026"), dress = Shapes.Hex("#180720"), scarf = Shapes.Hex("#d8362f");
            Shapes.Make("Dress", visual, Shapes.Square, dress, new Vector2(0f, 0.5f), new Vector2(0.5f, 1.0f), 10);
            Shapes.Make("Head", visual, Shapes.Circle, skin, new Vector2(0.04f, 1.27f), new Vector2(0.44f, 0.44f), 11);
            Shapes.Make("Scarf", visual, Shapes.Square, scarf, new Vector2(0f, 1.0f), new Vector2(0.54f, 0.16f), 12);
            Shapes.Make("ScarfTail", visual, Shapes.Square, scarf, new Vector2(-0.42f, 0.98f), new Vector2(0.4f, 0.1f), 12);
            renderers = v.GetComponentsInChildren<SpriteRenderer>();
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            Facing = 1;
            groundFilter = new ContactFilter2D();
            groundFilter.useTriggers = false; // beads, thorns and enemies are triggers, so they are not ground
        }

        void Update()
        {
            if (tuning == null) return;
            if (GameInput.ConsumeJump() && !frozen) buffer = tuning.jumpBuffer;
            UpdateVisual(Time.deltaTime);
        }

        void FixedUpdate()
        {
            if (tuning == null) return;
            float dt = Time.fixedDeltaTime;
            Vector2 v = Body.GetVelocity(rb);

            bool wasGrounded = Grounded;
            Grounded = v.y <= 0.01f && TouchesGround();

            // Heavy landing: lose some speed and squash.
            if (Grounded && !wasGrounded && fallSpeed > tuning.hardLandingSpeed)
            {
                v.x *= tuning.hardLandingSlow;
                squash = 1f;
            }
            fallSpeed = Grounded ? 0f : Mathf.Max(0f, -v.y);

            // Running. The rate depends on what she is doing.
            float dir = frozen ? 0f : GameInput.Move;
            float rate;
            if (!Grounded) rate = tuning.airAcceleration;
            else if (Mathf.Abs(dir) < 0.01f) rate = tuning.stopDeceleration;
            else if (dir * v.x < 0f) rate = tuning.turnDeceleration;
            else rate = tuning.acceleration;
            v.x = Mathf.MoveTowards(v.x, dir * tuning.maxSpeed, rate * dt);

            bool fast = Mathf.Abs(v.x) > 1.3f;
            Skidding = Grounded && fast && Mathf.Sign(v.x) != (Mathf.Abs(dir) < 0.01f ? 0f : Mathf.Sign(dir));
            if (fast && Grounded) Facing = v.x > 0f ? 1 : -1;
            else if (Mathf.Abs(dir) > 0.01f) Facing = dir > 0f ? 1 : -1;

            // Jumping.
            coyote = Grounded ? tuning.coyoteTime : coyote - dt;
            buffer -= dt;
            if (buffer > 0f && coyote > 0f)
            {
                v.y = tuning.jumpSpeed * jumpBoost;
                buffer = 0f;
                coyote = 0f;
                Grounded = false;
            }
            else
            {
                float g = v.y > 0f ? tuning.gravityUp : tuning.gravityDown;
                v.y = Mathf.Max(v.y - g * dt, -tuning.maxFallSpeed);
            }

            Body.SetVelocity(rb, v);
        }

        bool TouchesGround()
        {
            int n = rb.Cast(Vector2.down, groundFilter, hits, 0.06f);
            for (int i = 0; i < n; i++)
                if (hits[i].normal.y > 0.7f) return true;
            return false;
        }

        void UpdateVisual(float dt)
        {
            if (visual == null) return;
            Vector2 v = Body.GetVelocity(rb);
            float run = Mathf.Clamp(v.x / Mathf.Max(0.01f, tuning.maxSpeed), -1f, 1f);

            // Lean into the run, lean back in a skid. Degrees around Z, positive is anticlockwise.
            float target = Skidding ? 17f * Mathf.Sign(v.x) : !Grounded ? -4f * Facing : -11f * run;
            lean = Mathf.Lerp(lean, target, Mathf.Min(1f, dt * 12f));
            squash = Mathf.Max(0f, squash - dt * 5f);

            visual.localRotation = Quaternion.Euler(0f, 0f, lean);
            visual.localScale = new Vector3(Facing * (1f + squash * 0.22f), 1f - squash * 0.3f, 1f);

            // Blink while she is safe after being hurt.
            bool show = true;
            if (blink > 0f)
            {
                blink -= dt;
                show = Mathf.Sin(blink * 30f) > -0.2f;
            }
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = show;
        }

        /// <summary>Puts her at a checkpoint, standing still, and blinking for a moment.</summary>
        public void Respawn(Vector2 feet, float blinkSeconds)
        {
            transform.position = feet;
            rb.position = feet;
            Body.SetVelocity(rb, Vector2.zero);
            coyote = buffer = fallSpeed = squash = 0f;
            jumpBoost = 1f;
            blink = blinkSeconds;
        }
    }
}

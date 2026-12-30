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
        Figure figure;
        ContactFilter2D groundFilter;
        readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        float coyote, buffer, fallSpeed, lean, squash, blink, carry, lastCarry, dustTime;
        int puff, hanging;
        float lastY;
        DownKind down;
        bool inSea;
        float downTime;
        MovingPlatform platform;

        const float Height = 1.5f, Width = 0.6f;

        static PhysicsMaterial2D slippery;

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
            if (slippery == null)
            {
                slippery = new PhysicsMaterial2D("PlayerNoFriction");
                slippery.friction = 0f;      // stops her sticking to walls
                slippery.bounciness = 0f;
            }
            col.sharedMaterial = slippery;

            var player = go.AddComponent<PlayerController>();
            player.tuning = tuning;
            player.BuildVisual();
            return player;
        }

        void BuildVisual()
        {
            figure = Figure.Create(transform, Shapes.Hex("#d8362f"), false, 10);
            visual = figure.transform;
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
            if (down != DownKind.None) { MoveWhileDown(v, dt); return; }

            bool wasGrounded = Grounded;
            v.x -= carry; // from here on, v.x is her own speed, without the platform's
            carry = 0f;
            platform = null;
            Grounded = v.y <= 0.01f && TouchesGround();
            // Hanging on the very edge of a block counts as standing, so she can always jump away.
            hanging = !Grounded && Mathf.Abs(rb.position.y - lastY) < 0.0005f ? hanging + 1 : 0;
            lastY = rb.position.y;
            if (hanging > 8) Grounded = true;
            if (!Grounded && wasGrounded) v.x += lastCarry; // she keeps the push when she leaves a platform

            // Heavy landing: lose some speed and squash.
            if (Grounded && !wasGrounded && fallSpeed > tuning.hardLandingSpeed)
            {
                v.x *= Motion.LandingKeep(fallSpeed, tuning.hardLandingSpeed, tuning.hardLandingSlow);
                squash = Mathf.Clamp01((fallSpeed - 6f) / 12f); // a longer fall bends her knees more
                puff = 7;
                Sound.Play("land");
            }
            fallSpeed = Grounded ? 0f : Mathf.Max(0f, -v.y);

            // Running. The rate depends on what she is doing.
            float dir = frozen ? 0f : GameInput.Move;
            v.x = Motion.Run(v.x, dir, Grounded, tuning.maxSpeed, tuning.sprintSpeed, tuning.acceleration, tuning.sprintAcceleration,
                tuning.turnDeceleration, tuning.stopDeceleration, tuning.airAcceleration, tuning.airDrag, dt);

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
                Sound.Play("jump");
                if (platform != null) v.x += platform.SpeedX;
                platform = null;
            }
            else
            {
                float g = v.y > 0f ? tuning.gravityUp : tuning.gravityDown;
                v.y = Mathf.Max(v.y - g * dt, -tuning.maxFallSpeed);
            }

            if (platform != null) carry = platform.SpeedX;
            lastCarry = carry;
            v.x += carry;
            Body.SetVelocity(rb, v);
        }

        /// <summary>Starts the short scene after she is hurt. The GameManager ends it with Respawn.</summary>
        public void GoDown(DownKind kind, bool sea)
        {
            down = kind;
            downTime = 0f;
            inSea = sea;
            frozen = true;
            Skidding = false;
            buffer = coyote = carry = lastCarry = 0f;
            if (kind == DownKind.Hit)
            {
                Body.SetVelocity(rb, new Vector2(-Facing * 3.6f, 8.5f)); // thrown back, away from what she ran into
                for (int i = 0; i < 8; i++) Dust.Puff(Feet + Vector2.up * 0.6f, -Facing);
            }
            else if (sea)
                for (int i = 0; i < 16; i++) Dust.Splash(new Vector2(Feet.x, 1.05f));
            else
                for (int i = 0; i < 6; i++) Dust.Puff(Feet, 0f);
        }

        void MoveWhileDown(Vector2 v, float dt)
        {
            if (down == DownKind.Fell)
            {
                // She does not drop like a stone any more. The mist or the water takes her slowly.
                v.x = Mathf.MoveTowards(v.x, 0f, 12f * dt);
                v.y = Mathf.MoveTowards(v.y, inSea ? -1.1f : -2.2f, 90f * dt);
            }
            else
            {
                platform = null;
                Grounded = v.y <= 0.01f && TouchesGround();
                float still = Grounded && platform != null ? platform.SpeedX : 0f; // a boat carries her on
                platform = null;
                v.x = Mathf.MoveTowards(v.x, still, (Grounded ? 16f : 1f) * dt);
                v.y = Mathf.Max(v.y - tuning.gravityDown * dt, -tuning.maxFallSpeed);
            }
            Body.SetVelocity(rb, v);
        }

        void ShowDown(float dt)
        {
            float before = downTime;
            downTime += dt;
            if (down == DownKind.Hit)
            {
                // Falls onto her back and stays there.
                float turn = Mathf.SmoothStep(0f, 1f, downTime / 0.38f);
                visual.localRotation = Quaternion.Euler(0f, 0f, 82f * Facing * turn);
                visual.localPosition = new Vector3(Facing * 0.7f * turn, 0.31f * turn, 0f);
                visual.localScale = new Vector3(Facing, 1f, 1f);
                figure.Pose(0f, downTime < 0.38f, dt, true, false, 0f);
                if (before < 0.4f && downTime >= 0.4f)
                {
                    Sound.Play("land");
                    for (int i = 0; i < 7; i++) Dust.Puff(Feet, -Facing * 0.5f);
                }
                figure.Show(true);
                return;
            }
            // Arms up, swaying, getting smaller and paler until the mist or the sea has closed over her.
            float t = Mathf.Clamp01(downTime / 1.05f);
            visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(downTime * 7f) * 9f);
            float size = inSea ? 1f : 1f - 0.45f * t;
            visual.localScale = new Vector3(Facing * size, size, 1f);
            figure.Pose(0f, true, dt, true, false, 1f);
            figure.Show(true);
            figure.Fade(1f - t * t);
        }

        bool TouchesGround()
        {
            int n = rb.Cast(Vector2.down, groundFilter, hits, 0.06f);
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].normal.y < 0.7f) continue;
                // A thin platform only counts when her feet are above it, not while she passes through.
                var col = hits[i].collider;
                if (col.usedByEffector && rb.position.y < col.bounds.max.y - 0.08f) continue;
                found = true;
                var moving = col.GetComponent<MovingPlatform>();
                if (moving != null) platform = moving;
            }
            return found;
        }

        void UpdateVisual(float dt)
        {
            if (visual == null) return;
            if (down != DownKind.None) { ShowDown(dt); return; }
            Vector2 v = Body.GetVelocity(rb);
            float run = Mathf.Clamp((v.x - carry) / Mathf.Max(0.01f, tuning.maxSpeed), -1.5f, 1.5f); // she leans more at top speed

            // Lean into the run, lean back in a skid. Degrees around Z, positive is anticlockwise.
            float target = Skidding ? 17f * Mathf.Sign(v.x) : !Grounded ? -4f * Facing : -11f * run;
            lean = Mathf.Lerp(lean, target, Mathf.Min(1f, dt * 12f));
            squash = Mathf.Max(0f, squash - dt * 4f);

            // Dust at her feet when she lands, skids or runs at full speed.
            dustTime -= dt;
            if (Grounded && dustTime <= 0f && (Skidding && Mathf.Abs(v.x - carry) > 3f || Mathf.Abs(v.x - carry) > tuning.maxSpeed + 1.2f))
            {
                puff = Mathf.Max(puff, 1);
                dustTime = Skidding ? 0.04f : 0.12f;
            }
            for (; puff > 0; puff--) Dust.Puff(Feet, Skidding ? Mathf.Sign(v.x) : -Facing * 0.4f);

            visual.localRotation = Quaternion.Euler(0f, 0f, lean);
            visual.localScale = new Vector3(Facing * (1f + squash * 0.18f), 1f - squash * 0.26f, 1f);

            // Blink while she is safe after being hurt.
            bool show = true;
            if (blink > 0f)
            {
                blink -= dt;
                show = Mathf.Sin(blink * 30f) > -0.2f;
            }
            figure.Pose(v.x - carry, !Grounded, dt, v.y > 0f, Skidding, 0f);
            figure.Show(show);
        }

#if UNITY_EDITOR
        // For the robot player: her exact movement state, and a jump press that is not one frame late.
        public LevelSim.State CopyState()
        {
            Vector2 v = Body.GetVelocity(rb);
            return new LevelSim.State
            {
                x = rb.position.x, y = rb.position.y, vx = v.x, vy = v.y, coyote = coyote, buffer = buffer,
                fall = fallSpeed, carry = carry, lastCarry = lastCarry, grounded = Grounded, awake = -1, hunter = -1
            };
        }

        public void RobotJump() { buffer = tuning.jumpBuffer; }
#endif

        /// <summary>Puts her at a checkpoint, standing still, and blinking for a moment.</summary>
        public void Respawn(Vector2 feet, float blinkSeconds)
        {
            transform.position = feet;
            rb.position = feet;
            Body.SetVelocity(rb, Vector2.zero);
            coyote = buffer = fallSpeed = squash = carry = lastCarry = 0f;
            platform = null;
            Grounded = false;
            jumpBoost = 1f;
            blink = blinkSeconds;
            down = DownKind.None;
            frozen = false;
            if (visual == null) return;
            visual.localPosition = Vector3.zero;
            figure.Fade(1f);
        }
    }
}

using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// A platform that glides left and right and carries the player: a dhow deck or the painted herd.
    /// Its position comes from the level clock, so it is the same on every try.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        public const float DhowSpeed = Motion.DhowSpeed, HerdSpeed = 2.4f;

        float x0, x1, width, top, topSpeed, startTime;
        Rigidbody2D rb;

        /// <summary>Sideways speed now, in units per second. The player adds this to her own.</summary>
        public float SpeedX { get; private set; }

        public static MovingPlatform Add(GameObject go, float x0, float x1, float width, float top, float topSpeed)
        {
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 0.3f);
            box.offset = new Vector2(0f, -0.15f);
            OneWay.Apply(box);
            var p = go.AddComponent<MovingPlatform>();
            p.rb = body;
            p.x0 = x0; p.x1 = x1; p.width = width; p.top = top; p.topSpeed = topSpeed;
            go.transform.position = p.At(0f);
            return p;
        }

        Vector2 At(float time)
        {
            return new Vector2(Motion.PlatformLeft(x0, x1, width, time, topSpeed) + width * 0.5f, top);
        }

        /// <summary>Starts again from the left end. Used when the herd wakes.</summary>
        public void Restart(float levelTime)
        {
            startTime = levelTime;
            SpeedX = 0f;
            transform.position = At(0f);
            rb.position = At(0f);
        }

        void FixedUpdate()
        {
            if (GameManager.I == null) return;
            float t = GameManager.I.LevelTime - startTime;
            Vector2 now = At(t), before = At(Mathf.Max(0f, t - Time.fixedDeltaTime));
            SpeedX = (now.x - before.x) / Time.fixedDeltaTime;
            rb.MovePosition(now);
        }
    }

    /// <summary>Makes a collider solid only from above, so the player can jump up through it.</summary>
    public static class OneWay
    {
        public static void Apply(Collider2D collider)
        {
            var effector = collider.gameObject.GetComponent<PlatformEffector2D>();
            if (effector == null)
            {
                effector = collider.gameObject.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.useSideFriction = false;
                effector.surfaceArc = 160f;
            }
            collider.usedByEffector = true;
        }
    }
}

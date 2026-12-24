using System;

namespace Geeddi
{
    /// <summary>
    /// Where moving things are at a given level time. The game objects and the automatic
    /// level checker both use these, so they always agree.
    /// </summary>
    public static class Motion
    {
        public const float PlatformWidth = 4f;
        public const float DhowSpeed = 1.6f;
        public const float HerdWidth = 4.4f;
        public const float WavePeriod = 3.4f;
        public const float WaveHeight = 1.7f;

        /// <summary>
        /// Her sideways speed after one step. She starts quickly, then keeps gaining speed slowly while
        /// the arrow is held. In the air she keeps the speed she took off with.
        /// </summary>
        public static float Run(float v, float dir, bool grounded, float walk, float sprint, float start, float gain,
            float turn, float stop, float air, float drag, float dt)
        {
            float speed = Math.Abs(v);
            if (!grounded)
            {
                if (dir == 0f) return Toward(v, 0f, drag * dt);
                return dir * v > 0f && speed >= walk ? v : Toward(v, dir * walk, air * dt);
            }
            if (dir == 0f) return Toward(v, 0f, stop * dt);
            if (dir * v < 0f) return Toward(v, 0f, turn * dt);
            return speed < walk ? Toward(v, dir * walk, start * dt) : Toward(v, dir * sprint, gain * dt);
        }

        /// <summary>How much speed is left after a landing. A long fall costs more.</summary>
        public static float LandingKeep(float fallSpeed, float hard, float most)
        {
            if (fallSpeed <= hard) return 1f;
            return 1f - (1f - most) * Math.Min(1f, (fallSpeed - hard) / 12f);
        }

        /// <summary>
        /// Speed of Qori Ismaris. He runs faster when she is far ahead, so he stays close behind her.
        /// </summary>
        public static float Hunt(float gap)
        {
            return Math.Max(4.6f, Math.Min(7.2f, 4.6f + (gap - 7.5f) * 0.6f));
        }

        static float Toward(float v, float goal, float by)
        {
            return v < goal ? Math.Min(goal, v + by) : Math.Max(goal, v - by);
        }

        /// <summary>Left edge of a platform that glides from x0 to x1 - width and back.</summary>
        public static float PlatformLeft(float x0, float x1, float width, float time, float topSpeed)
        {
            float span = Math.Max(0f, x1 - x0 - width);
            if (span <= 0f) return x0;
            float period = span * (float)Math.PI / topSpeed;
            return x0 + span * (0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * time / period));
        }

        /// <summary>Distance of a walking enemy from its home, between -range and range.</summary>
        public static float Patrol(float range, float speed, float time, out int direction)
        {
            direction = 1;
            if (range <= 0f) return 0f;
            float p = speed * time % (range * 4f);
            if (p <= range) return p;
            if (p <= range * 3f) { direction = -1; return range * 2f - p; }
            return p - range * 4f;
        }

        /// <summary>Height of a flying enemy above its home.</summary>
        public static float Fly(float height, float bob, float time, float homeX)
        {
            return height + (float)Math.Sin(time * 2.2f + homeX) * bob;
        }

        /// <summary>How high a wave stands now, in tiles. 0 means it is down.</summary>
        public static float Wave(float time, float x)
        {
            float s = (float)Math.Sin(2.0 * Math.PI * (time / WavePeriod) + x * 0.35f);
            return s <= 0f ? 0f : s * WaveHeight;
        }
    }
}

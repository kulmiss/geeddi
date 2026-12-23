using System;

namespace Geeddi
{
    /// <summary>
    /// Where moving things are at a given level time. The game objects and the automatic
    /// level checker both use these, so they always agree.
    /// </summary>
    public static class Motion
    {
        public const float PlatformWidth = 3f;
        public const float HerdWidth = 4.4f;
        public const float WavePeriod = 3.4f;
        public const float WaveHeight = 1.7f;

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

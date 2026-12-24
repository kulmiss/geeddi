#if UNITY_EDITOR || GEEDDI_SIM
using System;
using System.Collections.Generic;

namespace Geeddi
{
    /// <summary>
    /// A small copy of the game's rules, without Unity's physics, for testing in the Editor only.
    /// It answers "if she does this now, what happens in the next second?". The robot player and
    /// the level checker use it to find out whether a level can be finished.
    /// The movement numbers must match PlayerTuning and PlayerController.
    /// </summary>
    public class LevelSim
    {
        public const float Dt = 0.02f, Half = 0.3f, Tall = 1.5f;

        public class Rules
        {
            public float maxSpeed = 5.2f, sprint = 7.6f, accel = 17f, gain = 2.6f, turn = 36f, stop = 22f, air = 13f, drag = 8f;
            public float jump = 16.1f, up = 42f, down = 42f, maxFall = 24f, coyote = 0.1f, buffer = 0.13f;
            public float hardLanding = 11f, landingSlow = 0.7f, highJump = 1.42f;
            /// <summary>How far from the middle of her feet the ground can still hold her.</summary>
            public float feet = 0.2f;
        }

        public class Foe { public float x, y, speed, range, w, h, fly, bob; public bool flies; }
        public class Run { public float x0, x1, top; }
        public class Paint { public int kind; public float x, y, awake, radius; public Run region; }
        public class Hunter { public float start, dog; }

        /// <summary>Everything that changes while playing. Copying the struct copies the whole moment.</summary>
        public struct State
        {
            public float x, y, vx, vy, time, coyote, buffer, fall, carry, lastCarry;
            public bool grounded, hurt, done;
            /// <summary>Which painting is awake (or -1), since when, and for how much longer.</summary>
            public int awake;
            public float awakeSince, awakeLeft;
            /// <summary>Which hunter is active (or -1) and where he is. Hunters before "passed" are finished.</summary>
            public int hunter, passed;
            public float hunterX;
        }

        public Rules rules = new Rules();
        public int width, height;
        public float startX, startY, exitX;
        public readonly List<float> checkpoints = new List<float>();
        public readonly List<float[]> spikes = new List<float[]>();
        public readonly List<float[]> waves = new List<float[]>();
        public readonly List<float[]> beads = new List<float[]>();
        public readonly List<Foe> foes = new List<Foe>();
        public readonly List<Run> thin = new List<Run>(), movers = new List<Run>();
        public readonly List<Paint> paints = new List<Paint>();
        public readonly List<Hunter> hunters = new List<Hunter>();
        float[] tops; // height of the ground per column, or -99 over a gap
        string[] rows;

        char At(int x, int y)
        {
            if (x < 0 || y < 0 || y >= height || x >= width) return '.';
            return rows[height - 1 - y][x];
        }

        /// <summary>
        /// Makes plans safer: she does not count on the very last bit of a ledge or on a late jump.
        /// Use it for the robot's own imagination, not for the rules she is tested against.
        /// </summary>
        public LevelSim Careful()
        {
            rules.feet = 0.05f;
            rules.coyote = 0.06f;
            return this;
        }

        public LevelSim(string[] map, Foe foe)
        {
            rows = map;
            height = rows.Length;
            width = rows[0].Length;
            tops = new float[width];
            for (int x = 0; x < width; x++)
            {
                tops[x] = -99f;
                for (int y = height - 1; y >= 0 && tops[x] < 0f; y--) if (At(x, y) == '#') tops[x] = y + 1;
            }
            var bridges = Runs('~');
            foreach (var r in Runs('-')) thin.Add(r);
            foreach (var r in Runs('m')) movers.Add(r);
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                char c = At(x, y);
                float mx = x + 0.5f;
                if (c == 'P') { startX = mx; startY = y; }
                else if (c == 'E') exitX = mx;
                else if (c == 'C') checkpoints.Add(mx);
                else if (c == '^') spikes.Add(new[] { mx, (float)y });
                else if (c == 'v') waves.Add(new[] { mx, (float)y });
                else if (c == 'o') beads.Add(new[] { mx, y + 0.5f });
                else if (c == 'S' && foe != null)
                    foes.Add(new Foe { x = mx, y = y, speed = foe.speed, range = foe.range, w = foe.w, h = foe.h, flies = foe.flies, fly = foe.fly, bob = foe.bob });
                else if (c >= '1' && c <= '4')
                {
                    var p = new Paint { kind = c - '1', x = mx, y = y, radius = 2.5f };
                    p.awake = p.kind == 3 ? 18f : p.kind == 2 ? 4f : 8f;
                    if (p.kind == 0 || p.kind == 3)
                        foreach (var r in bridges) if (r.x0 >= x && (p.region == null || r.x0 < p.region.x0)) p.region = r;
                    paints.Add(p);
                }
                else if (c == 'Q') hunters.Add(new Hunter { start = mx, dog = float.MaxValue });
            }
            foreach (var h in hunters)
                foreach (var p in paints)
                    if (p.kind == 2 && p.x >= h.start) h.dog = Math.Min(h.dog, p.x);
            checkpoints.Sort();
        }

        List<Run> Runs(char c)
        {
            var list = new List<Run>();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (At(x, y) != c) continue;
                    int from = x;
                    while (At(x, y) == c) x++;
                    list.Add(new Run { x0 = from, x1 = x, top = y + 1 });
                }
            return list;
        }

        public State Begin(float x, float y, float time)
        {
            return new State { x = x, y = y, time = time, awake = -1, hunter = -1 };
        }

        float Top(float x)
        {
            int i = (int)Math.Floor(x);
            if (i < 0) return 99f;
            return i >= width ? -99f : tops[i];
        }

        /// <summary>Highest surface she can land on between two heights. Also gives its sideways speed.</summary>
        bool Surface(ref State s, float from, float to, out float top, out float speed)
        {
            top = -99f; speed = 0f;
            // The capsule is round underneath, so only the middle part of her feet holds her up.
            for (int i = -1; i <= 1; i++)
            {
                float a = Top(s.x + i * rules.feet);
                if (a <= from + 0.12f && a >= to && a > top) top = a;
            }
            foreach (var r in thin) if (On(s.x, r.x0, r.x1) && r.top <= from + 0.06f && r.top >= to && r.top > top) top = r.top;
            foreach (var r in movers) Ride(ref s, r, Motion.PlatformWidth, Motion.DhowSpeed, s.time, from, to, ref top, ref speed);
            if (s.awake >= 0)
            {
                var p = paints[s.awake];
                if (p.region != null && p.kind == 0 && On(s.x, p.region.x0 - 0.1f, p.region.x1 + 0.1f) && p.region.top <= from + 0.12f && p.region.top >= to && p.region.top > top) top = p.region.top;
                if (p.region != null && p.kind == 3) Ride(ref s, p.region, Motion.HerdWidth, 2.4f, s.time - s.awakeSince, from, to, ref top, ref speed);
            }
            return top > -50f;
        }

        bool On(float x, float x0, float x1) { return x + rules.feet > x0 && x - rules.feet < x1; }

        void Ride(ref State s, Run r, float w, float topSpeed, float t, float from, float to, ref float top, ref float speed)
        {
            float left = Motion.PlatformLeft(r.x0, r.x1, w, t, topSpeed);
            if (!On(s.x, left, left + w) || r.top > from + 0.06f || r.top < to || r.top <= top) return;
            top = r.top;
            speed = (left - Motion.PlatformLeft(r.x0, r.x1, w, Math.Max(0f, t - Dt), topSpeed)) / Dt;
        }

        /// <summary>One physics step. dir is -1, 0 or 1. wake presses the Wake button.</summary>
        public void Step(ref State s, float dir, bool jump, bool wake)
        {
            if (s.hurt || s.done) return;
            s.time += Dt;

            if (s.awake >= 0)
            {
                s.awakeLeft -= Dt;
                if (s.awakeLeft <= 0f) s.awake = -1;
            }
            if (wake)
            {
                int p = CanWake(s);
                if (p >= 0 && paints[p].kind == 2) { s.passed = s.hunter + 1; s.hunter = -1; }
                else if (p >= 0)
                {
                    s.awake = p;
                    s.awakeSince = s.time;
                    s.awakeLeft = paints[p].awake;
                }
            }

            // Movement, in the same order as PlayerController.FixedUpdate.
            bool was = s.grounded;
            s.vx -= s.carry;
            s.carry = 0f;
            float top, speed = 0f;
            s.grounded = s.vy <= 0.01f && Surface(ref s, s.y, s.y - 0.06f, out top, out speed);
            if (!s.grounded) speed = 0f;
            if (!s.grounded && was) s.vx += s.lastCarry;
            if (s.grounded && !was && s.fall > rules.hardLanding) s.vx *= Motion.LandingKeep(s.fall, rules.hardLanding, rules.landingSlow);
            s.fall = s.grounded ? 0f : Math.Max(0f, -s.vy);

            s.vx = Motion.Run(s.vx, dir, s.grounded, rules.maxSpeed, rules.sprint, rules.accel, rules.gain, rules.turn, rules.stop, rules.air, rules.drag, Dt);
            if (jump) s.buffer = rules.buffer;
            s.coyote = s.grounded ? rules.coyote : s.coyote - Dt;
            s.buffer -= Dt;
            bool boosted = s.awake >= 0 && paints[s.awake].kind == 1;
            if (s.buffer > 0f && s.coyote > 0f)
            {
                s.vy = rules.jump * (boosted ? rules.highJump : 1f);
                s.buffer = s.coyote = 0f;
                s.vx += speed;
                speed = 0f;
                s.grounded = false;
            }
            else s.vy = Math.Max(s.vy - (s.vy > 0f ? rules.up : rules.down) * Dt, -rules.maxFall);
            s.carry = s.lastCarry = speed;
            s.vx += speed;

            // Sideways, stopping at walls.
            float nx = s.x + s.vx * Dt;
            float edge = nx + (s.vx >= 0f ? Half : -Half);
            if (Top(edge) > s.y + 0.12f) { s.vx = 0f; s.carry = 0f; }
            else s.x = nx;

            // Up and down.
            float ny = s.y + s.vy * Dt;
            if (s.vy <= 0f && Surface(ref s, s.y, ny, out top, out speed)) { s.y = top; s.vy = 0f; }
            else s.y = ny;
            // Falling along a wall pushes her out of it.
            if (Top(s.x + Half) > s.y + 0.2f && Top(s.x) <= s.y + 0.12f) s.x = Math.Min(s.x, (float)Math.Floor(s.x + Half) - Half);
            if (Top(s.x - Half) > s.y + 0.2f && Top(s.x) <= s.y + 0.12f) s.x = Math.Max(s.x, (float)Math.Ceiling(s.x - Half) + Half);

            Dangers(ref s);
            if (s.x > exitX - 0.6f) s.done = true;
        }

        void Dangers(ref State s)
        {
            if (s.y < -0.4f) s.hurt = true;
            foreach (var q in spikes) if (q[0] < s.x + 1f && q[0] > s.x - 1f && Touch(s, q[0], 0.4f, q[1] + 0.02f, q[1] + 0.475f)) s.hurt = true;
            foreach (var q in waves)
            {
                if (q[0] > s.x + 1f || q[0] < s.x - 1f) continue;
                float h = Motion.Wave(s.time, q[0]);
                if (h > 0.4f && Touch(s, q[0], 0.35f, q[1], q[1] + h * 0.8f)) s.hurt = true;
            }
            foreach (var f in foes)
            {
                if (Math.Abs(f.x - s.x) > f.range + 2f) continue;
                int d;
                float fx = f.x + Motion.Patrol(f.range, f.speed, s.time, out d);
                float fy = f.y + (f.flies ? Motion.Fly(f.fly, f.bob, s.time, f.x) : 0f);
                if (Touch(s, fx, f.w * 0.5f, fy, fy + f.h)) s.hurt = true;
            }
            if (s.hunter < 0 && s.passed < hunters.Count && s.x > hunters[s.passed].start)
            {
                s.hunter = s.passed;
                s.hunterX = s.x - 12.5f;
            }
            if (s.hunter >= 0)
            {
                s.hunterX += (s.x > hunters[s.hunter].dog + 4.5f ? 8.5f : Motion.Hunt(s.x - s.hunterX)) * Dt;
                float g = Top(s.hunterX);
                if (Math.Abs(s.x - s.hunterX) < 0.95f && (g < -50f || s.y < g + 2.3f)) s.hurt = true;
            }
        }

        /// <summary>True when standing still for half a second would end badly.</summary>
        public bool SurelyHurt(State s)
        {
            for (int i = 0; i < 25; i++) Step(ref s, 0f, false, false);
            return s.hurt;
        }

        static bool Touch(State s, float x, float half, float y0, float y1)
        {
            return Math.Abs(s.x - x) < half + Half && s.y < y1 && s.y + Tall > y0;
        }

        public int CanWake(State s)
        {
            for (int i = 0; i < paints.Count; i++)
            {
                var p = paints[i];
                if (s.awake == i || Math.Abs(s.x - p.x) >= p.radius || Math.Abs(s.y - p.y) >= 4f) continue;
                if (p.kind == 2 && s.hunter < 0) continue;
                return i;
            }
            return -1;
        }
    }

    /// <summary>
    /// The robot player's brain. Many times a second it imagines about forty short plans
    /// (run, wait, jump now, jump a little later, ...), keeps the safe ones, and starts the one
    /// that gets furthest.
    /// </summary>
    public class RobotBrain
    {
        struct Plan { public int wait, run, back; public bool jump, again, halt; }

        const int Horizon = 85; // steps to look ahead, 1.7 seconds
        const int Tail = 32;    // then check that she could still stop safely
        readonly LevelSim sim;
        readonly List<Plan> plans = new List<Plan>();
        Plan best;
        int age = 999;

        public RobotBrain(LevelSim sim)
        {
            this.sim = sim;
            plans.Add(new Plan { run = 999 });
            for (int r = 0; r <= 40; r += 4)
            {
                plans.Add(new Plan { run = r, jump = true });
                plans.Add(new Plan { run = r, jump = true, again = true });
                plans.Add(new Plan { run = r, jump = true, halt = true });
            }
            for (int w = 6; w <= 66; w += 10)
            {
                plans.Add(new Plan { wait = w, run = 999 });
                plans.Add(new Plan { wait = w, run = 2, jump = true });
                plans.Add(new Plan { wait = w, run = 14, jump = true });
                plans.Add(new Plan { wait = w, run = 14, jump = true, halt = true });
            }
            for (int r = 48; r <= 72; r += 6) plans.Add(new Plan { run = r, jump = true });
            for (int r = 5; r <= 65; r += 10) plans.Add(new Plan { run = r, halt = true });
            plans.Add(new Plan { wait = 999 });
            for (int b = 8; b <= 32; b += 12)
            {
                plans.Add(new Plan { back = b, wait = 10, run = 999 });
                plans.Add(new Plan { back = b, run = 16, jump = true });
                // Step back for a run-up, then jump.
                for (int more = -8; more <= 20; more += 4)
                    plans.Add(new Plan { back = b, run = b + more, jump = true, halt = true });
                plans.Add(new Plan { back = b, wait = 999 });
            }
        }

        /// <summary>Steps through a plan: go back, then wait, then run, then jump and keep running.</summary>
        static void Read(Plan p, int step, bool grounded, ref bool jumped, out float dir, out bool jump)
        {
            jump = false;
            if (step < p.back) { dir = -1f; return; }
            step -= p.back;
            if (step < p.wait) { dir = 0f; return; }
            step -= p.wait;
            // "halt" means stop: after running, or after landing when the plan has a jump.
            dir = p.halt && step >= p.run && (!p.jump || jumped && grounded) ? 0f : 1f;
            if (!p.jump || step < p.run) return;
            if (!jumped) { jump = true; jumped = true; }
            else if (p.again && grounded) jump = true;
        }

        float Score(Plan p, int from, LevelSim.State s)
        {
            bool jumped = from > 0 && jumpedNow;
            float wasted = 0f; // pushing against a wall costs time, so she jumps now and not later
            for (int i = 0; i < Horizon; i++)
            {
                float dir; bool jump;
                Read(p, from + i, s.grounded, ref jumped, out dir, out jump);
                sim.Step(ref s, dir, jump, WakeWanted(s));
                if (s.hurt) return -1000f + i;
                if (s.done) return 10000f - i;
                if (s.grounded && dir != 0f && Math.Abs(s.vx) < 0.05f) wasted += 0.1f;
            }
            // The plan must not end in a hopeless place: from there she lets go and must still be safe.
            float reached = s.x;
            for (int i = 0; i < Tail; i++)
            {
                sim.Step(ref s, 0f, false, WakeWanted(s));
                if (s.hurt) return -500f + i;
            }
            return reached - wasted - (p.wait > 0 ? 2f : 0f) - Math.Min(p.wait, 80) * 0.03f - (p.back > 0 ? 2f : 0f) - p.back * 0.05f;
        }

        /// <summary>A dog is always worth waking. The others wait until the last one is asleep again.</summary>
        public bool WakeWanted(LevelSim.State s)
        {
            int p = sim.CanWake(s);
            return p >= 0 && (s.awake < 0 || sim.paints[p].kind == 2);
        }

        /// <summary>Decides what to do in this step.</summary>
        public void Think(LevelSim.State now, out float dir, out bool jump)
        {
            // After five seconds without progress she tries something else, as a player would.
            if (now.x > furthest + 0.5f || now.x < furthest - 25f) { furthest = now.x; stuck = 0; }
            if (++stuck > 250)
            {
                int beat = stuck - 250;
                if (beat > 20 + 8 * (nudges % 5) || sim.SurelyHurt(now)) { stuck = 0; age = 999; nudges++; }
                dir = beat % 2 == 0 ? 0f : -1f;
                jump = false;
                return;
            }

            // The rest of the current plan competes with every new one.
            float top = age < 500 ? Score(best, age, now) + 0.4f : float.MinValue;
            if (age % 4 == 0 || top < -500f || age >= 500)
            {
                foreach (var p in plans)
                {
                    float v = Score(p, 0, now);
                    if (v <= top) continue;
                    top = v;
                    best = p;
                    age = 0;
                    jumpedNow = false;
                }
            }
            Read(best, age, now.grounded, ref jumpedNow, out dir, out jump);
            age++;
        }

        bool jumpedNow;
        float furthest;
        int stuck, nudges;

        public void Forget() { age = 999; }
    }
}
#endif

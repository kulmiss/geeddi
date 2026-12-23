#if UNITY_EDITOR
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// A robot player for testing in the Editor only. It is never part of the phone build.
    /// It runs right, jumps gaps, walls, thorns and enemies, wakes paintings, and reports
    /// whether it reached the exit. Start it with the menu Geeddi > Run Self Test.
    /// </summary>
    public class SelfTestBot : MonoBehaviour
    {
        const string Flag = "Geeddi.SelfTest";
        const float TimeLimit = 150f;

        readonly RaycastHit2D[] rayHits = new RaycastHit2D[8];
        ContactFilter2D solid;
        int errors, wakes, jumps, hurts, lastLives = -1;
        float maxSpeed, apex, groundY, startX = float.NaN, endX, elapsed;
        string firstError = "";
        bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            new GameObject("SelfTestBot").AddComponent<SelfTestBot>();
            Debug.Log("GEEDDI-TEST: robot player started.");
        }

        void OnEnable()
        {
            solid = new ContactFilter2D();
            solid.useTriggers = false;
            Application.logMessageReceived += OnLog;
        }

        void OnDisable() { Application.logMessageReceived -= OnLog; }

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (message.StartsWith("GEEDDI-TEST")) return;
            errors++;
            if (firstError.Length == 0) firstError = message + " | " + stack;
        }

        void Update()
        {
            var game = GameManager.I;
            if (finished || game == null || game.Player == null) return;
            if (game.WakeTarget != null)
            {
                GameInput.PressWake();
                wakes++;
            }
        }

        void FixedUpdate()
        {
            var game = GameManager.I;
            if (finished) return;
            elapsed += Time.fixedDeltaTime;
            if (game == null || game.Player == null)
            {
                if (elapsed > 10f) Finish(false, "the level never loaded");
                return;
            }
            var player = game.Player;
            Vector2 feet = player.transform.position;

            if (float.IsNaN(startX)) startX = feet.x;
            endX = Mathf.Max(endX, feet.x);
            if (lastLives >= 0 && game.Lives < lastLives) hurts++;
            lastLives = game.Lives;
            maxSpeed = Mathf.Max(maxSpeed, Mathf.Abs(player.Velocity.x));
            if (player.Grounded) groundY = feet.y;
            else apex = Mathf.Max(apex, feet.y - groundY);

            if (game.State == GameState.LevelComplete) { Finish(true, "reached the exit"); return; }
            if (game.State == GameState.GameOver) { Finish(false, "lost all lives"); return; }
            if (elapsed > TimeLimit) { Finish(false, "ran out of time"); return; }
            if (game.State != GameState.Playing) return;

            GameInput.RightHeld = true;
            if (!player.Grounded) return;

            bool jump = false;
            if (!Solid(feet + new Vector2(0.38f, 0.5f), Vector2.down, 3f)) jump = true;          // a gap ahead
            if (Solid(feet + new Vector2(0.32f, 0.4f), Vector2.right, 0.7f)) jump = true;        // a wall ahead
            var near = Physics2D.OverlapBoxAll(feet + new Vector2(0.9f, 0.6f), new Vector2(1.0f, 1.2f), 0f);
            for (int i = 0; i < near.Length; i++)
                if (near[i].GetComponent<Hazard>() != null || near[i].GetComponent<PatrolEnemy>() != null) jump = true;

            if (jump)
            {
                GameInput.PressJump();
                jumps++;
            }
        }

        bool Solid(Vector2 origin, Vector2 dir, float distance)
        {
            int n = Physics2D.Raycast(origin, dir, solid, rayHits, distance);
            for (int i = 0; i < n; i++)
                if (rayHits[i].collider.GetComponent<PlayerController>() == null) return true;
            return false;
        }

        void Finish(bool pass, string why)
        {
            finished = true;
            GameInput.RightHeld = false;
            bool ok = pass && errors == 0;
            var game = GameManager.I;
            string stats = game == null ? "" : " | lives left " + game.Lives + " | beads " + game.Beads + "/" + game.BeadTotal;
            Debug.Log("GEEDDI-TEST RESULT: " + (ok ? "PASS" : "FAIL") + " (" + why + ")"
                + " | seconds " + elapsed.ToString("0.0")
                + " | distance " + (endX - startX).ToString("0.0") + " tiles"
                + stats + " | times hurt " + hurts
                + " | jumps " + jumps + " | wakes " + wakes
                + " | top speed " + maxSpeed.ToString("0.00")
                + " | highest jump " + apex.ToString("0.00")
                + " | errors " + errors + (errors > 0 ? " | first error: " + firstError : ""));
            UnityEditor.SessionState.SetBool(Flag, false);
            if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(ok ? 0 : 1);
            else UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Geeddi
{
    /// <summary>
    /// The automatic test. It opens every screen, then a robot player plays all levels in the
    /// real game, and pictures of everything are saved in Logs/shots.
    /// It exists in the Editor only and is never part of the phone build.
    /// Start it with the menu Geeddi > Run Self Test.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SelfTestBot : MonoBehaviour
    {
        const string Flag = "Geeddi.SelfTest";
        const float Speed = 4f, LevelLimit = 150f;
        const int Tries = 4;

        LevelSim sim;
        RobotBrain brain;
        bool playing;
        int errors, hurts, lastLives, passed, failed;
        string firstError = "", where = "";
        float lastX, lastY;
        readonly List<string> stuck = new List<string>();
        float clock, furthest;
        string folder;

        /// <summary>Unity stops Play mode without focus unless this is on, and a batch run never has focus.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void KeepRunning()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            SaveGame.Frozen = true;
            Application.runInBackground = true;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; // no stand-in graphics in the pictures
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!UnityEditor.SessionState.GetBool(Flag, false)) return;
            new GameObject("SelfTestBot").AddComponent<SelfTestBot>();
            Debug.Log("GEEDDI-TEST: started.");
        }

        void OnEnable() { Application.logMessageReceived += OnLog; }
        void OnDisable() { Application.logMessageReceived -= OnLog; }

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (message.StartsWith("GEEDDI-TEST")) return;
            errors++;
            if (firstError.Length == 0) firstError = message + " | " + stack;
        }

        IEnumerator Start()
        {
            folder = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "shots");
            Directory.CreateDirectory(folder);
            for (int i = 0; i < 5; i++) yield return null;

            var game = GameManager.I;
            if (game == null || game.database == null || game.database.worlds.Length == 0)
            {
                Finish("the game did not start");
                yield break;
            }

            var pages = new[] { Page.Main, Page.Story, Page.Map, Page.Unlock, Page.Levels, Page.Settings, Page.Ending };
            foreach (var page in pages)
            {
                game.ScreensForTest.Open(page);
                for (int i = 0; i < 40; i++) yield return null;
                Shot("screen_" + page);
            }
            Debug.Log("GEEDDI-TEST: all menu screens opened, errors so far " + errors);

            yield return Rules(game);
            yield return Accidents(game, 0, "gap");
            yield return Accidents(game, 3, "sea");

            for (int w = 0; w < game.database.worlds.Length; w++)
                for (int l = 0; l < game.database.worlds[w].levels.Length; l++)
                    yield return PlayLevel(game, w, l);

            Finish(stuck.Count == 0 ? "all levels finished" : "not finished: " + string.Join(", ", stuck.ToArray()));
        }

        void Expect(string what, bool ok)
        {
            Debug.Log("GEEDDI-TEST: " + (ok ? "ok: " : "WRONG: ") + what);
            if (ok) return;
            failed++;
            stuck.Add(what);
        }

        /// <summary>Checks for mistakes that were found once and must not come back.</summary>
        IEnumerator Rules(GameManager game)
        {
            game.StartLevel(0, 0);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.4f);
            GameInput.PressBack();
            for (int i = 0; i < 3; i++) yield return null;
            Expect("the back button pauses the game", game.State == GameState.Paused);
            GameInput.PressBack();
            for (int i = 0; i < 3; i++) yield return null;
            Expect("the back button continues the game", game.State == GameState.Playing);

            GameInput.RightHeld = true;
            game.Hurt();
            yield return new WaitForSeconds(1.25f);
            float x = game.Player.Feet.x;
            yield return new WaitForSeconds(0.5f);
            Expect("she keeps running after an accident when the arrow is still held", game.Down == DownKind.None && game.Player.Feet.x > x + 0.8f);
            GameInput.RightHeld = false;

            game.StartLevel(1, 1);
            yield return null;
            var antelopes = game.Paintings.FindAll(p => p.data.power == PaintingPower.AntelopeHighJump);
            antelopes[0].Wake(game.Player);
            antelopes[1].Wake(game.Player);
            antelopes[0].Sleep();
            Expect("the second antelope still gives a high jump when the first sleeps", game.Player.jumpBoost > 1.2f);
            antelopes[1].Sleep();
            Expect("the high jump ends with the last antelope", game.Player.jumpBoost < 1.01f);

            antelopes[0].Wake(game.Player);
            Time.timeScale = Speed;
            yield return new WaitForSeconds(antelopes[0].data.awakeSeconds + 0.4f);
            Time.timeScale = 1f;
            Expect("the high jump ends when the antelope goes back by itself", !antelopes[0].IsAwake && game.Player.jumpBoost < 1.01f);

            game.Pause();
            var old = game.ScreensForTest.GetComponentsInChildren<UnityEngine.UI.Button>();
            game.Resume();
            Expect("a second finger cannot press a button of a closed screen", old.Length > 0 && !old[0].isActiveAndEnabled);

            game.StartLevel(2, 0);
            yield return null;
            var fire = game.Hunters[0].transform.parent.GetComponentsInChildren<Checkpoint>();
            System.Array.Sort(fire, (a, b) => a.SpawnPoint.x.CompareTo(b.SpawnPoint.x));
            game.Player.GetComponent<Rigidbody2D>().position = fire[0].SpawnPoint + Vector2.up * 0.1f;
            yield return new WaitForSeconds(0.3f);
            bool hunted = game.Hunted;
            game.Hurt();
            yield return new WaitForSeconds(1.5f);
            Expect("Qori Ismaris stays away when she starts again beyond the dog", hunted && !game.Hunted && game.Player.Feet.x > fire[0].SpawnPoint.x - 1f);
        }

        /// <summary>Hurts her once by touch and once by a fall, takes pictures, and checks that the game waits before the next try.</summary>
        IEnumerator Accidents(GameManager game, int w, string place)
        {
            game.StartLevel(w, 0);
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.5f);
            for (int kind = 0; kind < 2; kind++)
            {
                int lives = game.Lives;
                if (kind == 0) game.Hurt();
                else
                {
                    float x = 0.5f;
                    while (x < 200f && !float.IsNaN(game.GroundTop(x + 0.5f))) x += 1f; // the middle of the first gap
                    game.Player.GetComponent<Rigidbody2D>().position = new Vector2(x + 1.5f, 1f);
                }
                yield return new WaitForSeconds(0.55f);
                Shot("down_" + (kind == 0 ? "hit_" : "fall_") + place);
                bool waits = game.Down != DownKind.None && game.Lives == lives - 1;
                yield return new WaitForSeconds(1.2f);
                bool again = game.Down == DownKind.None && game.State == GameState.Playing && game.Player.Grounded;
                string result = (kind == 0 ? "hit" : "fall") + " in world " + (w + 1) + ": waits " + waits + ", then tries again " + again;
                if (waits && again) Debug.Log("GEEDDI-TEST: " + result);
                else { failed++; stuck.Add(result); }
                yield return new WaitForSeconds(1.8f);
            }
        }

        IEnumerator PlayLevel(GameManager game, int w, int l)
        {
            string name = (w + 1) + "-" + (l + 1);
            var data = game.database.worlds[w].levels[l];
            LevelSim.Foe foe = null;
            if (data.enemy != null)
                foe = new LevelSim.Foe { speed = data.enemy.speed, range = data.enemy.patrolTiles, w = data.enemy.size.x, h = data.enemy.size.y,
                    flies = data.enemy.flies, fly = data.enemy.flyHeight, bob = data.enemy.bobHeight };
            bool done = false;
            hurts = 0;
            float total = 0f;
            bool photographed = false, atEnd = false;
            where = "";
            furthest = 0f;
            for (int tryNumber = 1; tryNumber <= Tries && !done; tryNumber++)
            {
                game.StartLevel(w, l);
                sim = new LevelSim(data.Rows(), foe).Careful();
                brain = new RobotBrain(sim);
                lastLives = game.Lives;
                clock = 0f;
                playing = true;
                while (game.State == GameState.Playing && clock < LevelLimit)
                {
                    Time.timeScale = Speed;
                    if (!photographed && game.Player.Feet.x > sim.width * 0.38f)
                    {
                        photographed = true;
                        Shot("level_" + name);
                    }
                    if (!atEnd && game.Player.Feet.x > sim.exitX - 3.5f)
                    {
                        atEnd = true;
                        Shot("level_" + name + "_end");
                    }
                    yield return null;
                }
                playing = false;
                total += clock;
                done = game.State == GameState.LevelComplete;
                if (clock >= LevelLimit) break;
            }
            if (game.State == GameState.GameOver) where += " " + lastX.ToString("0.0") + "/" + lastY.ToString("0.0");
            if (done) passed++;
            else { failed++; stuck.Add(name); }
            Debug.Log("GEEDDI-TEST: level " + name + (done ? " finished" : " NOT FINISHED, got to tile " + furthest.ToString("0") + " of " + sim.width)
                + " | seconds " + total.ToString("0") + " | times hurt " + hurts + (where.Length > 0 ? " at" + where : "") + " | beads " + game.Beads + "/" + game.BeadTotal);
            if (w == 0 && l == 0) Shot("screen_LevelComplete");
            yield return null;
        }

        void FixedUpdate()
        {
            var game = GameManager.I;
            if (!playing || game == null || game.State != GameState.Playing) return;
            clock += Time.fixedDeltaTime;
            if (game.Lives < lastLives)
            {
                hurts++;
                where += " " + lastX.ToString("0.0") + "/" + lastY.ToString("0.0");
                brain.Forget();
            }
            lastLives = game.Lives;
            if (game.Down != DownKind.None) return; // she is lying on the ground and cannot do anything

            var s = game.Player.CopyState();
            s.time = game.LevelTime;
            furthest = Mathf.Max(furthest, s.x);
            lastX = s.x;
            lastY = s.y;
            foreach (var p in game.Paintings)
            {
                if (!p.IsAwake || p.data.power == PaintingPower.DogDistract) continue;
                for (int i = 0; i < sim.paints.Count; i++)
                    if (Mathf.Abs(sim.paints[i].x - p.transform.position.x) < 0.1f)
                    {
                        s.awake = i;
                        s.awakeLeft = p.TimeLeft;
                        s.awakeSince = game.LevelTime - (p.data.awakeSeconds - p.TimeLeft);
                    }
            }
            for (int i = 0; i < sim.hunters.Count; i++)
                foreach (var h in game.Hunters)
                {
                    if (Mathf.Abs(h.startX - sim.hunters[i].start) > 0.1f) continue;
                    if (h.Finished) s.passed = Mathf.Max(s.passed, i + 1);
                    else if (h.Hunting) { s.hunter = i; s.hunterX = h.X; }
                }

            if (brain.WakeWanted(s) && game.WakeTarget != null) game.WakeTarget.Wake(game.Player);
            float dir; bool jump;
            brain.Think(s, out dir, out jump);
            GameInput.LeftHeld = dir < 0f;
            GameInput.RightHeld = dir > 0f;
            if (jump) game.Player.RobotJump();
        }

        /// <summary>Saves what the camera sees, menus included, as a 1600 x 720 picture.</summary>
        void Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var target = RenderTexture.GetTemporary(1600, 720, 24);
            var canvases = UiKit.Canvases.FindAll(c => c != null);
            var before = cam.targetTexture;
            cam.targetTexture = target;
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = 1f;
            }
            var follow = cam.GetComponent<CameraFollow>();
            if (follow != null) follow.Refit(); // the picture is wider than the test window
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = target;
            var tex = new Texture2D(1600, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = before;
            foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.ReleaseTemporary(target);
            Destroy(tex);
        }

        void Finish(string why)
        {
            bool ok = failed == 0 && passed > 0 && errors == 0;
            Debug.Log("GEEDDI-TEST RESULT: " + (ok ? "PASS" : "FAIL") + " (" + why + ") | levels finished " + passed + " of " + (passed + failed)
                + " | errors " + errors + (errors > 0 ? " | first error: " + firstError : ""));
            SaveGame.Frozen = false;
            SaveGame.Reload();
            UnityEditor.SessionState.SetBool(Flag, false);
            if (Application.isBatchMode) UnityEditor.EditorApplication.Exit(ok ? 0 : 1);
            else UnityEditor.EditorApplication.isPlaying = false;
        }
    }
}
#endif

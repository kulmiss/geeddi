using UnityEngine;

namespace Geeddi
{
    public enum GameState { Menu, Playing, Paused, GameOver, LevelComplete }

    /// <summary>How she lost her last life. Hit: an obstacle or enemy. Fell: into a gap or the sea.</summary>
    public enum DownKind { None, Hit, Fell }

    /// <summary>
    /// Runs the game: starts and ends levels, counts lives and beads, remembers the last
    /// checkpoint, and handles the Wake button. The screens around it are in Screens.cs.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Tooltip("Worlds, levels, paintings and movement settings.")]
        public GameDatabase database;

        public PlayerController Player { get; private set; }
        public GameState State { get; private set; }
        public int World { get; private set; }
        public int Level { get; private set; }
        public int Lives { get; private set; }
        public int Beads { get; private set; }
        public int BeadTotal { get; private set; }
        /// <summary>Seconds since the level started. Everything that moves by itself follows this clock.</summary>
        public float LevelTime { get; private set; }

        LevelBuilder level;
        Hud hud;
        Screens screens;
        CameraFollow cam;
        Transform darkness;
        Vector2 respawnPoint;
        float safeTime, hintTime, downTime;
        /// <summary>Not None during the short pause after she is hurt.</summary>
        public DownKind Down { get; private set; }
        const float HitPause = 1.15f, FallPause = 1.35f, FadeTime = 0.3f;
        /// <summary>Below this height she is in a gap. All ground is higher.</summary>
        public const float GapDepth = 0.2f;
        string timedHint = "";
        GameObject picture;
        int scenery;

        public WorldData CurrentWorld { get { return database.worlds[World]; } }
        public LevelData CurrentLevel { get { return CurrentWorld.levels[Level]; } }
        PlayerTuning Tuning { get { return database.tuning; } }

        void Awake()
        {
            I = this;
            gameObject.AddComponent<PerformanceGuard>();
            Time.maximumDeltaTime = 0.1f; // when the phone stops for a moment, the game waits instead of running on unseen
        }

        void Start()
        {
            if (database == null || database.worlds == null || database.worlds.Length == 0)
            {
                Debug.LogError("Geeddi: the GameManager has no GameDatabase. Run the menu item Geeddi > Set Up Project.");
                enabled = false;
                return;
            }
            var data = SaveGame.Data; // loads the save, including the language
            var camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam = camera.GetComponent<CameraFollow>();
            if (cam == null) cam = camera.gameObject.AddComponent<CameraFollow>();
            hud = Hud.Create(this);
            screens = Screens.Create(this);
            State = GameState.Menu;
            hud.Show(false);
            screens.Open(Page.Main);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Time.timeScale = 1f;
        }

        // ---------- starting and leaving ----------

        void Clear()
        {
            if (level != null && level.Root != null) Destroy(level.Root.gameObject);
            if (Player != null) Destroy(Player.gameObject);
            if (picture != null) Destroy(picture);
            if (darkness != null) Destroy(darkness.gameObject);
            level = null;
            Player = null;
            picture = null;
            darkness = null;
            GameInput.Reset();
        }

        public void StartLevel(int world, int number)
        {
            Clear();
            World = Mathf.Clamp(world, 0, database.worlds.Length - 1);
            Level = Mathf.Clamp(number, 0, CurrentWorld.levels.Length - 1);

            level = new LevelBuilder();
            level.Build(CurrentLevel, CurrentWorld, database);
            Lives = Tuning.lives;
            Beads = 0;
            BeadTotal = level.BeadCount;
            LevelTime = 0f;
            respawnPoint = level.PlayerStart;
            safeTime = hintTime = 0f;
            Down = DownKind.None;
            cam.Tint(Color.clear);
            Player = PlayerController.Create(Tuning, respawnPoint);
            cam.Setup(Player, level.Bounds, CurrentWorld);
            if (CurrentWorld.dark)
            {
                Color night = Color.Lerp(CurrentWorld.ground, Color.black, 0.4f);
                night.a = 0.74f;
                darkness = Shapes.Make("Darkness", null, Shapes.Darkness, night, respawnPoint, new Vector2(48f, 48f), 40).transform;
            }
            scenery = World;
            Sound.Music(World);
            SetState(GameState.Playing);
            hud.Refresh();
        }

        public void RestartLevel() { StartLevel(World, Level); }

        /// <summary>Leaves the level. The menu then shows its own picture.</summary>
        public void LeaveLevel()
        {
            Clear();
            State = GameState.Menu;
            Down = DownKind.None;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            cam.Tint(Color.clear);
            Time.timeScale = 1f;
            hud.Show(false);
        }

        /// <summary>Shows a world as a picture behind a menu. actors, if given, is destroyed with it.</summary>
        public void ShowPicture(int world, float drift, GameObject actors)
        {
            if (picture != null && picture != actors) Destroy(picture);
            picture = actors;
            cam.ShowPicture(database.worlds[Mathf.Clamp(world, 0, database.worlds.Length - 1)], new Vector2(40f, 1.6f), drift);
            scenery = Mathf.Clamp(world, 0, database.worlds.Length - 1);
            Sound.Music(world);
        }

        /// <summary>For a menu that covers everything. The old scenery stays, because drawing a new one takes a moment.</summary>
        public void HidePicture()
        {
            if (picture != null) Destroy(picture);
            picture = null;
            cam.ShowPicture(database.worlds[scenery], new Vector2(40f, 1.6f), 0f);
            Sound.Music(0);
        }

        // ---------- playing ----------

        void FixedUpdate()
        {
            if (State == GameState.Playing) LevelTime += Time.fixedDeltaTime;
        }

        void Update()
        {
            if (State != GameState.Playing || Player == null)
            {
                GameInput.ConsumeWake(); // throw away presses made while a screen is open
                return;
            }
            if (GameInput.ConsumeBack()) { Pause(); return; }
            if (Down != DownKind.None) { WaitWhileDown(); return; }
            safeTime -= Time.deltaTime;
            hintTime -= Time.deltaTime;
            cam.Tint(new Color(0f, 0f, 0f, Mathf.Clamp01((safeTime - Tuning.invulnerableTime + FadeTime) / FadeTime))); // the picture comes back

            // Falling into a gap always costs a life.
            if (Player.transform.position.y < GapDepth) { LoseLife(DownKind.Fell); return; }

            Painting near = NearestPainting();
            if (GameInput.ConsumeWake())
            {
                if (near != null) near.Wake(Player);
                else
                {
                    timedHint = Loc.T("Nothing to wake here");
                    hintTime = 1.2f;
                    Sound.Play("nothing");
                }
            }

            string hint = "";
            if (near != null) hint = Loc.T(near.data.hintKey);
            else if (Hunted) hint = Loc.T("Qori Ismaris is behind you. Run!");
            else if (hintTime > 0f) hint = timedHint;
            else if (World == 0 && Level == 0 && Player.transform.position.x < 7f) hint = Loc.T("Hold the arrows to walk");
            else if (World == 0 && Level == 0 && Player.transform.position.x < 16f) hint = Loc.T("Tap Jump to clear it");
            hud.SetHint(hint);
            hud.SetWakeReady(near != null);
        }

        void LateUpdate()
        {
            if (darkness != null && Player != null)
                darkness.position = Player.transform.position + new Vector3(0f, 1f, 0f);
        }

        public float GroundTop(float x) { return level != null ? level.GroundTop(x) : float.NaN; }

        /// <summary>True while Qori Ismaris is after the player.</summary>
        public bool Hunted
        {
            get
            {
                if (level == null) return false;
                for (int i = 0; i < level.Chasers.Count; i++)
                    if (level.Chasers[i].Hunting) return true;
                return false;
            }
        }

        public void DistractHunters()
        {
            for (int i = 0; i < level.Chasers.Count; i++) level.Chasers[i].Distract();
        }

        /// <summary>The painting the Wake button would wake right now, or null.</summary>
        public Painting WakeTarget { get { return Player != null && level != null ? NearestPainting() : null; } }

        /// <summary>The paintings in this level, from left to right on the map.</summary>
        public System.Collections.Generic.List<Painting> Paintings { get { return level != null ? level.Paintings : null; } }

        public System.Collections.Generic.List<Chaser> Hunters { get { return level != null ? level.Chasers : null; } }
        public Screens ScreensForTest { get { return screens; } }

        Painting NearestPainting()
        {
            Vector2 feet = Player.transform.position;
            for (int i = 0; i < level.Paintings.Count; i++)
                if (level.Paintings[i].CanWake(feet)) return level.Paintings[i];
            return null;
        }

        public void CollectBead()
        {
            Beads++;
            Sound.Play("bead");
            hud.Refresh();
        }

        public void ReachCheckpoint(Checkpoint cp)
        {
            respawnPoint = cp.SpawnPoint;
            Sound.Play("fire");
        }

        /// <summary>An obstacle or enemy touched her. Nothing happens in the short safe time after the last hit.</summary>
        public void Hurt()
        {
            if (State != GameState.Playing) return;
            if (safeTime > 0f || Down != DownKind.None) return;
            LoseLife(DownKind.Hit);
        }

        /// <summary>
        /// Takes a life and shows what happened. A hit knocks her onto her back with a red flash.
        /// In a gap she sinks away into the mist or the sea while the picture slowly darkens.
        /// </summary>
        void LoseLife(DownKind kind)
        {
            Lives--;
            Down = kind;
            downTime = 0f;
            GameInput.ForgetPresses(); // a thumb that stays on an arrow still counts afterwards
            hud.SetHint("");
            hud.SetWakeReady(false);
            hud.Refresh();
            bool sea = CurrentWorld.sea;
            Player.GoDown(kind, sea);
            if (kind == DownKind.Hit) cam.Shake();
            Sound.Play(kind == DownKind.Hit ? "hurt" : sea ? "splash" : "fall");
        }

        void WaitWhileDown()
        {
            GameInput.ForgetPresses();
            downTime += Time.deltaTime;
            bool hit = Down == DownKind.Hit;
            float left = (hit ? HitPause : FallPause) - downTime;
            float dark = 1f - Mathf.Clamp01(left / FadeTime);
            if (hit && downTime < 0.3f) cam.Tint(new Color(0.85f, 0.12f, 0.06f, 0.45f * (1f - downTime / 0.3f)));
            else cam.Tint(new Color(0f, 0f, 0f, hit ? dark : Mathf.Max(dark, 0.45f * downTime / FallPause)));
            if (left <= 0f) TryAgain();
        }

        void TryAgain()
        {
            Down = DownKind.None;
            if (Lives <= 0)
            {
                cam.Tint(Color.clear);
                SetState(GameState.GameOver);
                return;
            }
            safeTime = Tuning.invulnerableTime;
            for (int i = 0; i < level.Paintings.Count; i++) level.Paintings[i].Sleep();
            for (int i = 0; i < level.Chasers.Count; i++) level.Chasers[i].ResetChase(respawnPoint.x);
            Player.Respawn(respawnPoint, Tuning.invulnerableTime);
            cam.Snap();
        }

        public void CompleteLevel()
        {
            if (State != GameState.Playing || Down != DownKind.None) return;
            SaveGame.Finish(World, Level, Beads);
            Sound.Play("win");
            SetState(GameState.LevelComplete);
        }

        public void Pause() { if (State == GameState.Playing) SetState(GameState.Paused); }
        public void Resume() { if (State == GameState.Paused) SetState(GameState.Playing); }

        void SetState(GameState s)
        {
            State = s;
            bool playing = s == GameState.Playing;
            Time.timeScale = playing ? 1f : 0f;
            Screen.sleepTimeout = playing ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting; // menus may let the phone sleep
            if (Player != null) Player.frozen = !playing || Down != DownKind.None;
            if (!playing) GameInput.Reset();
            hud.Show(playing);
            if (playing) screens.Close();
            else if (s == GameState.Paused) screens.Open(Page.Pause);
            else if (s == GameState.GameOver) screens.Open(Page.GameOver);
            else if (s == GameState.LevelComplete) screens.Open(Page.LevelComplete);
        }

#if !UNITY_EDITOR
        /// <summary>Another window, such as the notifications, lies over the game: wait for the player.</summary>
        void OnApplicationFocus(bool focused)
        {
            if (!focused) Pause();
        }
#endif

        void OnApplicationPause(bool paused)
        {
            if (paused && !SaveGame.Frozen) Pause(); // the automatic test must not stop when its window has no focus
        }
    }
}

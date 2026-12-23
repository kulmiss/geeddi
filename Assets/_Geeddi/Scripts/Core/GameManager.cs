using UnityEngine;

namespace Geeddi
{
    public enum GameState { Playing, Paused, GameOver, LevelComplete }

    /// <summary>
    /// Runs one level: builds it, counts lives and beads, remembers the last checkpoint,
    /// handles the Wake button, and shows the pause, game over and level complete screens.
    /// Put one of these in the Game scene. The menu item Geeddi > Set Up Project does that for you.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Tooltip("How the girl moves.")]
        public PlayerTuning tuning;
        [Tooltip("The levels, in play order.")]
        public LevelData[] levels = new LevelData[0];
        [Tooltip("Which level to start. 0 is the first.")]
        public int levelIndex = 0;

        public PlayerController Player { get; private set; }
        public GameState State { get; private set; }
        public int Lives { get; private set; }
        public int Beads { get; private set; }
        public int BeadTotal { get; private set; }

        LevelBuilder level;
        Hud hud;
        CameraFollow cam;
        Vector2 respawnPoint;
        float safeTime, hintTime;
        string timedHint = "";

        void Awake()
        {
            I = this;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        void Start()
        {
            if (tuning == null) tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            hud = Hud.Create(this);
            StartLevel();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Time.timeScale = 1f;
        }

        public LevelData CurrentLevel
        {
            get { return levels != null && levels.Length > 0 ? levels[Mathf.Clamp(levelIndex, 0, levels.Length - 1)] : null; }
        }

        /// <summary>Builds the current level from the start, with full lives.</summary>
        public void StartLevel()
        {
            if (level != null && level.Root != null) Destroy(level.Root.gameObject);
            if (Player != null) Destroy(Player.gameObject);
            GameInput.Reset();
            Time.timeScale = 1f;

            var data = CurrentLevel;
            if (data == null)
            {
                Debug.LogError("Geeddi: the GameManager has no levels. Run the menu item Geeddi > Set Up Project.");
                return;
            }

            level = new LevelBuilder();
            level.Build(data);
            Lives = tuning.lives;
            Beads = 0;
            BeadTotal = level.BeadCount;
            respawnPoint = level.PlayerStart;
            safeTime = 0f;

            Player = PlayerController.Create(tuning, respawnPoint);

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
            cam.Setup(Player, level.Bounds, data.world);

            SetState(GameState.Playing);
            hud.Refresh();
        }

        void Update()
        {
            if (State != GameState.Playing || Player == null)
            {
                // Throw away presses made while a screen is open.
                GameInput.ConsumeWake();
                return;
            }
            safeTime -= Time.deltaTime;
            hintTime -= Time.deltaTime;

            // Falling out of the level always costs a life.
            if (Player.transform.position.y < -4f) Hurt(true);
            if (State != GameState.Playing) return;

            Painting near = NearestPainting();
            if (GameInput.ConsumeWake())
            {
                if (near != null) near.Wake(Player);
                else { timedHint = Loc.T("hint.nothing"); hintTime = 1.2f; }
            }

            string hint = "";
            if (near != null) hint = Loc.T(near.data.hintKey);
            else if (hintTime > 0f) hint = timedHint;
            else if (levelIndex == 0 && Player.transform.position.x < 7f) hint = Loc.T("hint.walk");
            hud.SetHint(hint);
            hud.SetWakeReady(near != null);
        }

        /// <summary>The painting the Wake button would wake right now, or null.</summary>
        public Painting WakeTarget { get { return Player != null && level != null ? NearestPainting() : null; } }

        Painting NearestPainting()
        {
            Vector2 feet = Player.transform.position;
            for (int i = 0; i < level.Paintings.Count; i++)
                if (level.Paintings[i] != null && level.Paintings[i].CanWake(feet)) return level.Paintings[i];
            return null;
        }

        public void CollectBead()
        {
            Beads++;
            hud.Refresh();
        }

        public void ReachCheckpoint(Checkpoint cp)
        {
            respawnPoint = cp.SpawnPoint;
        }

        /// <summary>Takes one life. force ignores the short safe time after an earlier hit.</summary>
        public void Hurt(bool force)
        {
            if (State != GameState.Playing) return;
            if (!force && safeTime > 0f) return;
            Lives--;
            hud.Refresh();
            if (Lives <= 0)
            {
                SetState(GameState.GameOver);
                return;
            }
            safeTime = tuning.invulnerableTime;
            for (int i = 0; i < level.Paintings.Count; i++) level.Paintings[i].Sleep();
            Player.Respawn(respawnPoint, tuning.invulnerableTime);
            cam.Snap();
        }

        public void CompleteLevel()
        {
            if (State == GameState.Playing) SetState(GameState.LevelComplete);
        }

        public void Pause() { if (State == GameState.Playing) SetState(GameState.Paused); }
        public void Resume() { if (State == GameState.Paused) SetState(GameState.Playing); }

        void SetState(GameState s)
        {
            State = s;
            Time.timeScale = s == GameState.Playing ? 1f : 0f;
            if (Player != null) Player.frozen = s != GameState.Playing;
            if (s != GameState.Playing) GameInput.Reset();
            hud.ShowScreen(s);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }
    }
}

using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Geeddi.EditorTools
{
    /// <summary>
    /// Sets the whole project up from code, so nothing has to be clicked together by hand:
    /// Android settings, the 2D URP renderer, the data assets and the Game scene.
    /// It runs by itself the first time the project opens. Run it again any time from the menu
    /// Geeddi > Set Up Project. It never overwrites data assets that already exist.
    /// </summary>
    public static class GeeddiProjectSetup
    {
        public const string Root = "Assets/_Geeddi";
        public const string ScenePath = Root + "/Scenes/Game.unity";
        const string SettingsDir = Root + "/Settings";
        const string DataDir = Root + "/Data";
        const string PipelinePath = SettingsDir + "/Geeddi_URP.asset";
        const string RendererPath = SettingsDir + "/Geeddi_Renderer2D.asset";

        // Change this before the first Google Play upload if you want another id. It cannot change after release.
        const string ApplicationId = "com.kulmiss.geeddi";

        [InitializeOnLoadMethod]
        static void AutoRunOnce()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ScenePath) || SessionState.GetBool("Geeddi.SetupTried", false)) return;
                SessionState.SetBool("Geeddi.SetupTried", true);
                Run();
            };
        }

        [MenuItem("Geeddi/Set Up Project", priority = 0)]
        public static void Run()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(Root + "/Scenes");

            Step("player settings", ApplyPlayerSettings);
            Step("2D URP renderer", CreateRenderPipeline);
            Step("data assets", CreateData);
            AssetDatabase.SaveAssets();
            Step("Game scene", CreateGameScene);
            Step("Android platform", SwitchToAndroid);
            Debug.Log("Geeddi: project set up. Open " + ScenePath + " and press Play.");
        }

        [MenuItem("Geeddi/Rebuild Default Data (overwrites)", priority = 20)]
        public static void RebuildData()
        {
            foreach (var name in new[] { "PlayerTuning", "World1_DryPlain", "Enemy_Scorpion", "Painting_Cow", "Level_1_1" })
                AssetDatabase.DeleteAsset(DataDir + "/" + name + ".asset");
            Run();
        }

        /// <summary>Opens the Game scene and presses Play. Also used with -executeMethod.</summary>
        [MenuItem("Geeddi/Open Game Scene And Play", priority = 1)]
        public static void OpenAndPlay()
        {
            if (!File.Exists(ScenePath)) Run();
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                EditorApplication.isPlaying = true;
            };
        }

        static void Step(string what, Action action)
        {
            try { action(); }
            catch (Exception e) { Debug.LogWarning("Geeddi setup: could not finish '" + what + "'. " + e); }
        }

        // ---------- settings ----------

        static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Kulmiss";
            PlayerSettings.productName = "Geeddi";
#if UNITY_2021_2_OR_NEWER
            var android = UnityEditor.Build.NamedBuildTarget.Android;
#else
            var android = BuildTargetGroup.Android;
#endif
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        }

        /// <summary>
        /// Makes a URP asset with the 2D renderer and turns it on for every quality level.
        /// Reflection is used so that a change in the URP package cannot stop the scripts compiling.
        /// If this step fails the game still runs, on Unity's built-in renderer.
        /// </summary>
        static void CreateRenderPipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                Type rendererType = FindType("UnityEngine.Rendering.Universal.Renderer2DData");
                Type pipelineType = FindType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
                if (rendererType == null || pipelineType == null)
                    throw new Exception("The Universal RP package was not found.");

                var renderer = ScriptableObject.CreateInstance(rendererType);
                AssetDatabase.CreateAsset(renderer, RendererPath);

                MethodInfo create = pipelineType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static);
                if (create == null) throw new Exception("UniversalRenderPipelineAsset.Create was not found.");
                pipeline = (RenderPipelineAsset)create.Invoke(null, new object[] { renderer });
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = assembly.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) return;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogWarning("Geeddi: Android Build Support is not installed. Add it in Unity Hub > Installs > the gear icon > Add modules.");
                return;
            }
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        // ---------- data ----------

        static T LoadOrCreate<T>(string name, Action<T> fill) where T : ScriptableObject
        {
            string path = DataDir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void CreateData()
        {
            LoadOrCreate<PlayerTuning>("PlayerTuning", t => { });

            var world = LoadOrCreate<WorldData>("World1_DryPlain", w =>
            {
                w.displayName = "Dry Plain";
                w.sky = new[] { Shapes.Hex("#2b1247"), Shapes.Hex("#8c3a6b"), Shapes.Hex("#ff8d3f"), Shapes.Hex("#ffe0b0") };
                w.sun = Shapes.Hex("#fff0c9");
                w.showSun = true;
                w.ground = Shapes.Hex("#16061f");
                w.hazard = Shapes.Hex("#16061f");
                w.hazardTip = Shapes.Hex("#ff6a3a");
            });

            var scorpion = LoadOrCreate<EnemyData>("Enemy_Scorpion", e =>
            {
                e.displayName = "Scorpion";
                e.speed = 1.4f;
                e.patrolTiles = 3f;
                e.size = new Vector2(0.9f, 0.45f);
                e.flies = false;
                e.body = Shapes.Hex("#16061f");
                e.accent = Shapes.Hex("#ff8d3f");
            });

            var cow = LoadOrCreate<PaintingData>("Painting_Cow", p =>
            {
                p.displayName = "Cow";
                p.power = PaintingPower.CowBridge;
                p.awakeSeconds = 8f;
                p.warningSeconds = 1.6f;
                p.wakeRadius = 2.5f;
                p.hintKey = "hint.cow";
                p.rock = Shapes.Hex("#dfa063");
                p.paint = Shapes.Hex("#8f2418");
                p.awake = Shapes.Hex("#ffd27a");
            });

            LoadOrCreate<LevelData>("Level_1_1", l =>
            {
                l.displayName = "First steps";
                l.world = world;
                l.enemy = scorpion;
                l.painting = cow;
                l.map = string.Join("\n", new[]
                {
                "....................................................................................................................",
                "....................................................................................................................",
                "....................................................................................................................",
                "....................................................................................................................",
                "....................................................................................................................",
                "....................................................................................................................",
                "................oo...............oo...ooo.......oo...oo...................................................oo........",
                "...............o..o....oo..................................o.o.o....o......o.....................o.o.o..............",
                "..............................o.####....................................................o.o.o.......................",
                "...P....ooo.....^^...........#######........C...^^.o.^^......S.........oo.......C...W..............S......^^....E...",
                "#######################..#############...##########################...####...##########~~~~~~~######################",
                "#######################..#############...##########################...####...##########.......######################",
                });
            });
        }

        // ---------- scene ----------

        static void CreateGameScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0f, 5f, -10f);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Shapes.Hex("#2b1247");
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<CameraFollow>();

                var game = new GameObject("Game").AddComponent<GameManager>();
                // Opening a new scene can unload assets, so the data is loaded only now.
                ConnectData(game);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            else RepairGameScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Fills in missing links to the data assets, and leaves everything else in the scene alone.</summary>
        static void RepairGameScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                var game = root.GetComponent<GameManager>();
                if (game == null || !ConnectData(game)) continue;
                EditorUtility.SetDirty(game);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        /// <summary>Returns true when something was missing and has been connected.</summary>
        static bool ConnectData(GameManager game)
        {
            bool changed = false;
            if (game.tuning == null)
            {
                game.tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(DataDir + "/PlayerTuning.asset");
                changed = true;
            }
            if (game.levels == null || game.levels.Length == 0 || game.levels[0] == null)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelData>(DataDir + "/Level_1_1.asset");
                if (level == null) throw new Exception("Level_1_1.asset could not be loaded.");
                game.levels = new[] { level };
                changed = true;
            }
            return changed;
        }
    }
}

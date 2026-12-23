using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Geeddi.EditorTools
{
    /// <summary>
    /// Opens every screen and lets a robot player play all 15 levels in the real game.
    /// Menu: Geeddi > Run Self Test. From a command line:
    ///   Unity -batchmode -projectPath . -executeMethod Geeddi.EditorTools.GeeddiSelfTest.Run -logFile test.log
    /// (no -quit: the test closes Unity itself, with exit code 0 for pass, 1 for fail, 2 for timeout).
    /// Results are the log lines that start with GEEDDI-TEST.
    /// </summary>
    public static class GeeddiSelfTest
    {
        public const string Flag = "Geeddi.SelfTest";
        const string StartKey = "Geeddi.SelfTest.Start";
        const double TimeoutSeconds = 1500.0;

        [MenuItem("Geeddi/Run Self Test", priority = 60)]
        public static void Run()
        {
            if (!System.IO.File.Exists(GeeddiProjectSetup.ScenePath)) GeeddiProjectSetup.Run();
            SessionState.SetBool(Flag, true);
            SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
            EditorApplication.delayCall += () =>
            {
                EditorSceneManager.OpenScene(GeeddiProjectSetup.ScenePath, OpenSceneMode.Single);
                EditorApplication.isPlaying = true;
            };
        }

        [InitializeOnLoadMethod]
        static void Watchdog()
        {
            // Always listening, because Play mode can start without reloading the scripts.
            EditorApplication.update += () =>
            {
                if (!SessionState.GetBool(Flag, false)) return;
                double start = SessionState.GetFloat(StartKey, 0f);
                if (EditorApplication.timeSinceStartup - start < TimeoutSeconds) return;
                SessionState.SetBool(Flag, false);
                Debug.LogError("GEEDDI-TEST RESULT: TIMEOUT. The test did not finish in " + TimeoutSeconds + " seconds.");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                else EditorApplication.isPlaying = false;
            };
        }
    }
}

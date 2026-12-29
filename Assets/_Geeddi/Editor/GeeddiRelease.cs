using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Geeddi.EditorTools
{
    /// <summary>
    /// Makes the signed .aab file that Google Play wants, but only when the game is ready for it.
    /// The passwords are typed into Unity (Project Settings > Player > Publishing Settings) for each
    /// session. They are never saved in the project or on GitHub.
    /// </summary>
    public static class GeeddiRelease
    {
        [MenuItem("Geeddi/Check Release Readiness", priority = 80)]
        public static bool Check()
        {
            bool ready = true;
            ready &= Need(!Store.TestMode, "Payments are not connected: Store.TestMode is still true, so everyone would get all worlds for free.");
            ready &= Need(PlayerSettings.Android.useCustomKeystore && !string.IsNullOrEmpty(PlayerSettings.Android.keystoreName),
                "No release keystore is chosen in Project Settings > Player > Publishing Settings.");
            if (Loc.MissingSomali > 0)
                Debug.LogWarning("Geeddi release: " + Loc.MissingSomali + " sentences have no Somali text yet. English is shown for them.");
            Debug.Log("Geeddi release: " + (ready ? "ready to build." : "not ready yet, see the warnings above."));
            return ready;
        }

        static bool Need(bool ok, string problem)
        {
            if (!ok) Debug.LogWarning("Geeddi release: " + problem);
            return ok;
        }

        [MenuItem("Geeddi/Build Google Play Release (.aab)", priority = 81)]
        public static void Build()
        {
            if (!Check())
            {
                EditorUtility.DisplayDialog("Geeddi", "The game is not ready for Google Play yet. The Console lists what is missing.", "OK");
                return;
            }
            const string path = "Builds/Android/Geeddi.aab";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            PlayerSettings.Android.bundleVersionCode += 1; // every upload needs a higher number
            EditorUserBuildSettings.buildAppBundle = true;
            try
            {
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { GeeddiProjectSetup.ScenePath },
                    locationPathName = path,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded) PlayerSettings.Android.bundleVersionCode -= 1;
                Debug.Log("Geeddi release: " + report.summary.result + ", " + path + ", version code " + PlayerSettings.Android.bundleVersionCode);
            }
            finally { EditorUserBuildSettings.buildAppBundle = false; }
        }
    }
}

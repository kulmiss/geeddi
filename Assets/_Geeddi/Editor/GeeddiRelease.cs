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
            int sdk = TargetSdk();
            ready &= Need(sdk == 0 || sdk >= NeededSdk, "Google Play wants Android API " + NeededSdk + " or higher, and this build would aim for " + sdk + ".");
            if (sdk == 0) Debug.LogWarning("Geeddi release: could not see which Android SDK is installed. Check that it is API " + NeededSdk + " or higher.");
#if UNITY_6000_0_OR_NEWER
            var android = UnityEditor.Build.NamedBuildTarget.Android;
#else
            var android = BuildTargetGroup.Android;
#endif
            ready &= Need(PlayerSettings.GetScriptingBackend(android) == ScriptingImplementation.IL2CPP
                && (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "Google Play wants a 64-bit game. Run Geeddi > Set Up Project.");
            ready &= Need(!EditorUserBuildSettings.development, "Development Build is on. Turn it off in the build settings.");
            if (Loc.MissingSomali > 0)
                Debug.LogWarning("Geeddi release: " + Loc.MissingSomali + " sentences have no Somali text yet. English is shown for them.");
            Debug.Log("Geeddi release: " + (ready ? "ready to build." : "not ready yet, see the warnings above."));
            return ready;
        }

        /// <summary>What Google Play asked of new apps in December 2026 (see docs/RELEASE.md).</summary>
        const int NeededSdk = 36;

        /// <summary>The Android version the build will aim for, or 0 when it cannot be seen.</summary>
        static int TargetSdk()
        {
            int chosen = (int)PlayerSettings.Android.targetSdkVersion;
            if (chosen > 0) return chosen;
            // Automatic: the newest one installed with Unity.
            string folder = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/SDK/platforms");
            int newest = 0, version;
            if (Directory.Exists(folder))
                foreach (string path in Directory.GetDirectories(folder, "android-*"))
                    if (int.TryParse(Path.GetFileName(path).Substring(8).Split('.')[0], out version)) newest = Mathf.Max(newest, version);
            return newest;
        }

        static bool Need(bool ok, string problem)
        {
            if (!ok) Debug.LogWarning("Geeddi release: " + problem);
            return ok;
        }

        [MenuItem("Geeddi/Build Google Play Release (.aab)", priority = 81)]
        public static void Build()
        {
            GeeddiProjectSetup.Run(); // the same settings as the test build
            if (!Check())
            {
                EditorUtility.DisplayDialog("Geeddi", "The game is not ready for Google Play yet. The Console lists what is missing.", "OK");
                return;
            }
            const string path = "Builds/Android/Geeddi.aab";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            int before = PlayerSettings.Android.bundleVersionCode;
            bool built = false;
            PlayerSettings.Android.bundleVersionCode = before + 1; // every upload needs a higher number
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
                built = report.summary.result == BuildResult.Succeeded;
                Debug.Log("Geeddi release: " + report.summary.result + ", " + path + ", version code " + PlayerSettings.Android.bundleVersionCode);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = false;
                if (!built) PlayerSettings.Android.bundleVersionCode = before; // no file, so the number was not used
            }
        }
    }
}

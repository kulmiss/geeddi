using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Geeddi.EditorTools
{
    /// <summary>
    /// Builds a test APK without anyone clicking in the Editor. GitHub Actions calls BuildAndroid
    /// (see .github/workflows/android.yml). On a PC, use the menu Geeddi > Build Test APK.
    /// The APK is signed with Unity's debug key. It is for testing, not for Google Play.
    /// </summary>
    public static class GeeddiCloudBuild
    {
        [MenuItem("Geeddi/Build Test APK", priority = 40)]
        public static void BuildAndroidFromMenu()
        {
            Build("Builds/Android/Geeddi.apk", false, BuildOptions.None);
        }

        /// <summary>Builds the APK, installs it on the phone connected by USB and starts it.</summary>
        [MenuItem("Geeddi/Build And Run On Phone", priority = 41)]
        public static void BuildAndRunOnPhoneFromMenu()
        {
            Build("Builds/Android/Geeddi.apk", false, BuildOptions.AutoRunPlayer);
        }

        public static void BuildAndRunOnPhone()
        {
            Build("Builds/Android/Geeddi.apk", true, BuildOptions.AutoRunPlayer);
        }

        public static void BuildAndroid()
        {
            string path = Argument("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/Android/Geeddi.apk";
            if (!path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) path += ".apk";
            Build(path, true, BuildOptions.None);
        }

        static void Build(string path, bool exitWhenDone, BuildOptions buildOptions)
        {
            GeeddiProjectSetup.Run();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions();
            options.scenes = new[] { GeeddiProjectSetup.ScenePath };
            options.locationPathName = path;
            options.target = BuildTarget.Android;
            options.options = buildOptions;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log("Geeddi build " + report.summary.result + ": " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            if (exitWhenDone) EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}

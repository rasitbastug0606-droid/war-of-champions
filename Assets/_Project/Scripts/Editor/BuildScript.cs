using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WarOfChampions.EditorTools
{
    /// <summary>
    /// Baut eine Test-APK (Development Build, Unitys Debug-Schlüssel, kein eigener Keystore).
    /// Kommandozeile: -executeMethod WarOfChampions.EditorTools.BuildScript.BuildAndroidDev [-buildOutput Pfad]
    /// </summary>
    public static class BuildScript
    {
        private const string DefaultOutput = "Builds/Android/WarOfChampions-dev.apk";

        [MenuItem("War of Champions/Test-APK bauen")]
        public static void BuildAndroidDev()
        {
            var output = GetArg("-buildOutput") ?? DefaultOutput;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.useCustomKeystore = false;

            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BuildScript] {report.summary.result}: {output} ({report.summary.totalSize / (1024 * 1024)} MB)");

            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Windows-Testversion nur für Vorschaubilder am PC (nicht zum Verteilen).</summary>
        public static void BuildWindowsPreview()
        {
            var output = GetArg("-buildOutput") ?? "Builds/Windows/WarOfChampions.exe";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            });
            Debug.Log($"[BuildScript] {report.summary.result}: {output}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Alle aktivierten Szenen aus den Build Settings, die erste ist die Start-Szene.</summary>
        private static string[] EnabledScenes()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) list.Add(s.path);
            if (list.Count == 0) list.Add(ProjectSetup.BootScenePath);
            return list.ToArray();
        }

        private static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}

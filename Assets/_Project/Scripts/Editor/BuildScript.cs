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
                scenes = new[] { ProjectSetup.BootScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BuildScript] {report.summary.result}: {output} ({report.summary.totalSize / (1024 * 1024)} MB)");

            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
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

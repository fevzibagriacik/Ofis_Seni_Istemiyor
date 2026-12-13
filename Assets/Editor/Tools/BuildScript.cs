using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OfisChibi.EditorTools
{
    // Windows standalone build of the scenes in the build settings (MainMenu, Kat 1, Kat 2).
    // Output: Build/Windows/OfisSeniIstemiyor.exe (the Build folder is git-ignored).
    // Unity.exe -batchmode -projectPath <p> -executeMethod OfisChibi.EditorTools.BuildScript.BuildWindows -quit
    public static class BuildScript
    {
        public const string OutputPath = "Build/Windows/OfisSeniIstemiyor.exe";

        [MenuItem("OfisChibi/Build/Windows")]
        public static void BuildWindows()
        {
            PlayerSettings.companyName = "Fevzi Bagriacik";
            PlayerSettings.productName = "Ofis Seni Istemiyor";
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Build] {summary.result}: {summary.totalErrors} errors, {summary.totalWarnings} warnings, " +
                      $"{summary.totalSize / (1024 * 1024)} MB, {summary.totalTime.TotalSeconds:0} s -> {OutputPath}");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}

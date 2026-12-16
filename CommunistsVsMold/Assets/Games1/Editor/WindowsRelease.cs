using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;

namespace Kommunisty.Games1
{
    internal static class WindowsRelease
    {
        // Explicit scene list leaves Sandbox and the user's active build profile intact.
        public static void Build()
        {
            string target = Environment.GetEnvironmentVariable("G1_BUILD");
            if (string.IsNullOrEmpty(target)) throw new ArgumentException("Set G1_BUILD to a fresh output directory");
            Directory.CreateDirectory(target);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { SliceSceneMenu.ScenePath },
                locationPathName = Path.Combine(target,"Games1.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Games1 " + report.summary.result);
        }
    }
}

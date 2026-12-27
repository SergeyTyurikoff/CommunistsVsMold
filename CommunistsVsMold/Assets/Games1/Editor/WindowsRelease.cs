using System;
using System.IO;
using System.Diagnostics;
using System.Text.RegularExpressions;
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
            target = Path.GetFullPath(target);
            if (Path.GetPathRoot(target) == target)
                throw new BuildFailedException("Use a player subdirectory.");
            target = target.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var version = Regex.Match(Path.GetFileName(target), @"^Win([1-9][0-9]{2,5})(?:r[1-9][0-9]*)?$");
            string project = Path.GetFullPath(Path.GetDirectoryName(UnityEngine.Application.dataPath));
            bool managed = version.Success && string.Equals(Path.GetDirectoryName(target),
                Path.Combine(project, "Captures", "Release" + version.Groups[1].Value),
                StringComparison.OrdinalIgnoreCase);
            if (managed && Directory.Exists(target) && Directory.GetFileSystemEntries(target).Length != 0)
                throw new BuildFailedException("Use a fresh WinN or WinNrX folder for each release.");
            Directory.CreateDirectory(target);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { SliceSceneMenu.ScenePath },
                locationPathName = Path.Combine(target,"Games1.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Games1 " + report.summary.result);
            if (managed)
            {
                string script = Path.Combine(Path.GetDirectoryName(project), "Games1", "Checks", "release_storage.py");
                var start = new ProcessStartInfo("python.exe", $"-B \"{script}\" --publish \"{target}\"")
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    WorkingDirectory = project, RedirectStandardError = true
                };
                using var process = Process.Start(start);
                string errors = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                    throw new BuildFailedException("Games1 packaging or retention failed. " + errors);
            }
        }
    }
}

using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Copied only into the isolated export project by Build.ps1.
public static class GamesWeb
{
    public static void Build()
    {
        if (!Application.isBatchMode || !System.IO.File.Exists("Games1Web.export"))
            throw new InvalidOperationException("Run the isolated Games1 Web build.");
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.runInBackground = false;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Games1/Games1_01_02.unity" },
            target = BuildTarget.WebGL,
            locationPathName = "Export",
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Games1 Web build failed: " + report.summary.result);
        Debug.Log("GAMES1 WEB OK " + report.summary.totalSize);
    }
}

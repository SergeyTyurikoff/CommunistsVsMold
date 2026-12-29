using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Kommunisty.Games1
{
    // Build with G1_ANDROID_BUILD set to a fresh output directory:
    // Unity.exe -batchmode -quit -projectPath <project> -executeMethod Kommunisty.Games1.AndroidRelease.Build
    // Optional paths are supplied only for this process with G1_ANDROID_SDK, G1_ANDROID_NDK,
    // and G1_ANDROID_JDK. They temporarily override Unity's External Tools preferences.
    // Unity Hub's Android Build Support module, SDK, NDK and OpenJDK must be installed
    // through Unity Hub > Installs > this Editor > Add modules. This method does not
    // edit project files or select a custom keystore. With custom signing disabled,
    // Unity produces a locally installable APK signed with its standard debug key.
    internal static class AndroidRelease
    {
        public static void Build()
        {
            string output = Environment.GetEnvironmentVariable("G1_ANDROID_BUILD");
            if (string.IsNullOrWhiteSpace(output))
                throw new ArgumentException("Set G1_ANDROID_BUILD to a fresh output directory");
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(output);
            string apk = Path.Combine(output, "Games1.apk");
            if (File.Exists(apk))
                throw new IOException("Refusing to overwrite an existing APK: " + apk);

            var oldOrientation = PlayerSettings.defaultInterfaceOrientation;
            bool oldPortrait = PlayerSettings.allowedAutorotateToPortrait;
            bool oldPortraitUpsideDown = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool oldLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeLeft;
            bool oldLandscapeRight = PlayerSettings.allowedAutorotateToLandscapeRight;
            var oldMinSdk = PlayerSettings.Android.minSdkVersion;
            var oldArchitectures = PlayerSettings.Android.targetArchitectures;
            bool oldCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            string oldApplicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            Action restoreExternalTools = () => { };

            try
            {
                restoreExternalTools = ApplyExternalToolOverrides();
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = false;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = true;
                PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                // Force the standard local debug signature. A release upload should
                // be signed separately and must never reuse this throwaway build.
                PlayerSettings.Android.useCustomKeystore = false;
                // Keep the native build separate from the existing WebView prototype.
                bool personal = Environment.GetEnvironmentVariable("G1_ANDROID_PERSONAL") == "1";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,
                    personal ? "ru.iskria.games1.personal" : "ru.iskria.games1.unity");

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { SliceSceneMenu.ScenePath },
                    locationPathName = apk,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Games1 Android " + report.summary.result);
                Debug.Log("Games1 Android APK built: " + apk);
            }
            finally
            {
                PlayerSettings.defaultInterfaceOrientation = oldOrientation;
                PlayerSettings.allowedAutorotateToPortrait = oldPortrait;
                PlayerSettings.allowedAutorotateToPortraitUpsideDown = oldPortraitUpsideDown;
                PlayerSettings.allowedAutorotateToLandscapeLeft = oldLandscapeLeft;
                PlayerSettings.allowedAutorotateToLandscapeRight = oldLandscapeRight;
                PlayerSettings.Android.minSdkVersion = oldMinSdk;
                PlayerSettings.Android.targetArchitectures = oldArchitectures;
                PlayerSettings.Android.useCustomKeystore = oldCustomKeystore;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, oldApplicationId);
                if (Environment.GetEnvironmentVariable("G1_ANDROID_KEEP_TOOLS") != "1")
                    restoreExternalTools();
            }
        }

        static Action ApplyExternalToolOverrides()
        {
            string[] variables = { "G1_ANDROID_SDK", "G1_ANDROID_NDK", "G1_ANDROID_JDK" };
            string[] properties = { "sdkRootPath", "ndkRootPath", "jdkRootPath" };
            string[] requested = Array.ConvertAll(variables, Environment.GetEnvironmentVariable);
            bool any = Array.Exists(requested, p => !string.IsNullOrWhiteSpace(p));
            if (!any) return () => { };

            // Reflection keeps Windows-only/editor installations compilable when the
            // optional Android module is absent. If any override is requested, fail
            // clearly when this Unity version doesn't expose the documented API.
            Type settings = Type.GetType(
                "UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions", false);
            if (settings == null)
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    settings = assembly.GetType("UnityEditor.Android.AndroidExternalToolsSettings", false);
                    if (settings != null) break;
                }
            if (settings == null)
                throw new BuildFailedException("Android External Tools API is unavailable. Install Unity Android Build Support or omit G1_ANDROID_* overrides.");

            var accessors = new PropertyInfo[properties.Length];
            var previous = new string[properties.Length];
            for (int i = 0; i < properties.Length; i++)
            {
                accessors[i] = settings.GetProperty(properties[i], BindingFlags.Public | BindingFlags.Static);
                if (accessors[i] == null || !accessors[i].CanRead || !accessors[i].CanWrite)
                    throw new BuildFailedException("Unity Android External Tools API is missing " + properties[i]);
                previous[i] = (string)accessors[i].GetValue(null, null);
            }
            try
            {
                for (int i = 0; i < requested.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(requested[i])) continue;
                    string path = Path.GetFullPath(requested[i]);
                    if (!Directory.Exists(path)) throw new DirectoryNotFoundException(variables[i] + " path does not exist: " + path);
                    accessors[i].SetValue(null, path, null);
                }
            }
            catch
            {
                for (int i = 0; i < accessors.Length; i++)
                    try { accessors[i].SetValue(null, previous[i], null); } catch { }
                throw;
            }
            return () =>
            {
                for (int i = 0; i < accessors.Length; i++)
                {
                    // Unity rejects restoration of a default embedded tool path when
                    // that optional tool is not installed. Keep the valid override.
                    if (string.IsNullOrEmpty(previous[i]) || !Directory.Exists(previous[i]))
                    {
                        Debug.LogWarning("Previous Android tool path is unavailable: " + properties[i]);
                        continue;
                    }
                    try { accessors[i].SetValue(null, previous[i], null); }
                    catch (Exception ex) { Debug.LogWarning("Could not restore " + properties[i] + ": " + ex.Message); }
                }
            };
        }
    }
}

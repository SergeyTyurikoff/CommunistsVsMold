using System.IO;
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Kommunisty.EditorTools
{
    /// <summary>Одной командой запускает ручной preview вступления в Мавзолее.</summary>
    public static class MausoleumPreviewLauncher
    {
        [InitializeOnLoadMethod]
        static void ResumePendingPreview()
        {
            EnsureUnityMcp();
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(RequestPath()) || EditorApplication.isPlayingOrWillChangePlaymode)
                    return;
                EditorApplication.EnterPlaymode();
            };
        }

        [MenuItem("Tools/Kommunisty/Enable Unity MCP")]
        public static void EnsureUnityMcp()
        {
            EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
            EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
            EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
            EditorPrefs.SetString("MCPForUnity.HttpUrl", "http://127.0.0.1:8080");

            EditorApplication.delayCall += () =>
            {
                Type handler = Type.GetType(
                    "MCPForUnity.Editor.Services.HttpAutoStartHandler, MCPForUnity.Editor");
                MethodInfo onEditorReady = handler?.GetMethod(
                    "OnEditorReady",
                    BindingFlags.NonPublic | BindingFlags.Static);

                if (onEditorReady == null)
                {
                    Debug.LogWarning("Unity MCP auto-start handler was not found.");
                    return;
                }

                onEditorReady.Invoke(null, null);
                Debug.Log("Unity MCP auto-start requested for CommunistsVsMold.");
            };
        }

        [MenuItem("Tools/Kommunisty/Play Mausoleum Intro")]
        public static void PlayMausoleumIntro()
        {
            string request = RequestPath();
            Directory.CreateDirectory(Path.GetDirectoryName(request));
            File.WriteAllText(request, "play");
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.EnterPlaymode();
        }

        static string RequestPath()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "MausoleumPreview.request"));
        }
    }
}

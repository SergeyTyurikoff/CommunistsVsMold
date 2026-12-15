#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace Kommunisty.Games1
{
    [InitializeOnLoad]
    public sealed class LinocutPreviewMenu : AssetPostprocessor
    {
        private const string MenuPath = "Tools/Игры1/Проба линогравюры";
        private static LinocutPreview activePreview;

        static LinocutPreviewMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += DestroyPreview;
        }

        [MenuItem(MenuPath, true)]
        private static bool CanOpen()
        {
            return EditorApplication.isPlaying;
        }

        [MenuItem(MenuPath)]
        private static void Open()
        {
            if (!CanOpen() || activePreview != null)
                return;

            EnsureImported(LinocutPreview.RunResource);
            EnsureImported(LinocutPreview.PosesResource);
            EnsureImported(LinocutPreview.RailResource);

            var host = new GameObject("Linocut Preview")
            {
                hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };
            activePreview = host.AddComponent<LinocutPreview>();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
                DestroyPreview();
        }

        private static void DestroyPreview()
        {
            if (activePreview != null)
                UnityEngine.Object.DestroyImmediate(activePreview.gameObject);
            activePreview = null;
        }

        private static void EnsureImported(string resource)
        {
            UnityEngine.Object asset = Resources.Load(resource);
            if (asset == null)
                return;

            string path = AssetDatabase.GetAssetPath(asset);
            if (IsPreviewTexture(path, resource) &&
                AssetImporter.GetAtPath(path) is TextureImporter importer && ConfigureImporter(importer))
                importer.SaveAndReimport();
        }

        private void OnPreprocessTexture()
        {
            if (IsPreviewTexture(assetPath, LinocutPreview.RunResource) ||
                IsPreviewTexture(assetPath, LinocutPreview.PosesResource) ||
                IsPreviewTexture(assetPath, LinocutPreview.RailResource) ||
                assetPath.StartsWith("Assets/Games1/Resources/Games1Art/", StringComparison.OrdinalIgnoreCase))
            {
                ConfigureImporter((TextureImporter)assetImporter);
            }
        }

        private static bool IsPreviewTexture(string path, string resource)
        {
            return path.EndsWith("/Resources/" + resource + ".png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ConfigureImporter(TextureImporter importer)
        {
            bool sheet = importer.assetPath.EndsWith("/foes.png", StringComparison.OrdinalIgnoreCase) ||
                         importer.assetPath.EndsWith("/officer.png", StringComparison.OrdinalIgnoreCase) ||
                         importer.assetPath.EndsWith("/moldlenin.png", StringComparison.OrdinalIgnoreCase);
            if ((!sheet || importer.maxTextureSize >= 4096) &&
                !importer.mipmapEnabled &&
                importer.textureCompression == TextureImporterCompression.Uncompressed &&
                importer.wrapMode == TextureWrapMode.Clamp &&
                importer.textureType == TextureImporterType.Default &&
                importer.textureShape == TextureImporterShape.Texture2D &&
                importer.npotScale == TextureImporterNPOTScale.None &&
                importer.alphaSource == TextureImporterAlphaSource.FromInput)
            {
                return false;
            }

            if (sheet) importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            return true;
        }
    }
}
#endif

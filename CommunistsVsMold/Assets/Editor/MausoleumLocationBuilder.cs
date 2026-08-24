using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Kommunisty;

namespace Kommunisty.EditorTools
{
    /// <summary>
    /// Собирает первый художественный проход Мавзолея поверх существующего intro-stage.
    /// Повторный запуск безопасен: объекты обновляются по имени, а не дублируются.
    /// </summary>
    public static class MausoleumLocationBuilder
    {
        const string ScenePath = "Assets/Scenes/Sandbox.unity";
        const string ArtFolder = "Assets/Art/Locations/Mausoleum/";
        const string LocationRootName = "MausoleumLocationRoot";
        const string BuildMarkerName = "FlatGalleryBuild_v2";

        [InitializeOnLoadMethod]
        static void QueueFirstBuild()
        {
            EditorApplication.delayCall += BuildWhenReady;
        }

        static void BuildWhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                return;

            Transform stage = FindInScene(scene, "MausoleumIntroStage");
            if (stage == null || FindDirectChild(stage, LocationRootName + "/" + BuildMarkerName) != null)
                return;

            Build();
        }

        [MenuItem("Tools/Kommunisty/Rebuild Mausoleum color linocut")]
        public static void Build()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            ConfigureSprite("mausoleum-background-color-linocut.png", 100f, false);
            ConfigureSprite("mausoleum-catafalque-color-linocut.png", 256f, true);
            ConfigureSprite("mausoleum-gallery-flat-color-linocut.png", 256f, true);
            ConfigureSprite("delorean-obrez-color-linocut.png", 256f, true);

            Transform stage = FindInScene(scene, "MausoleumIntroStage");
            if (stage == null)
                throw new InvalidOperationException("MausoleumIntroStage was not found in Sandbox.");

            Transform locationRoot = GetOrCreateChild(stage, LocationRootName);
            locationRoot.localPosition = Vector3.zero;
            locationRoot.localRotation = Quaternion.identity;
            locationRoot.localScale = Vector3.one;

            Transform marker = GetOrCreateChild(locationRoot, BuildMarkerName);
            marker.gameObject.hideFlags = HideFlags.HideInHierarchy;

            SpriteRenderer backdrop = RequireRenderer(stage, "MausoleumBackdrop");
            backdrop.transform.SetParent(locationRoot, false);
            backdrop.sprite = LoadSprite("mausoleum-background-color-linocut.png");
            backdrop.transform.localPosition = new Vector3(4.3f, 3f, 5f);
            backdrop.transform.localRotation = Quaternion.identity;
            backdrop.transform.localScale = Vector3.one;
            backdrop.sortingOrder = -20;

            SpriteRenderer coffin = RequireRenderer(stage, "Coffin");
            coffin.transform.SetParent(locationRoot, false);
            coffin.sprite = LoadSprite("mausoleum-catafalque-color-linocut.png");
            coffin.transform.localPosition = new Vector3(1.8f, 0f, 0f);
            coffin.transform.localRotation = Quaternion.identity;
            coffin.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            coffin.sortingOrder = 90;

            Transform sleepingLenin = FindRecursive(stage, "SleepingLenin");
            if (sleepingLenin != null)
            {
                sleepingLenin.localPosition = new Vector3(1.8f, 0.82f, -0.05f);
                sleepingLenin.localScale = new Vector3(0.88f, 0.88f, 1f);
            }

            ConfigureActorStaging(stage);

            SpriteRenderer architecture = GetOrCreateRenderer(locationRoot, "ArchitecturalGallery");
            architecture.sprite = LoadSprite("mausoleum-gallery-flat-color-linocut.png");
            architecture.transform.localPosition = new Vector3(5.75f, 0.48f, 1f);
            architecture.transform.localRotation = Quaternion.identity;
            architecture.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            architecture.sortingOrder = 55;
            ConfigureArchitectureColliders(architecture.transform);

            Transform hiddenPoint = GetOrCreateChild(locationRoot, "DeloreanHiddenPoint");
            hiddenPoint.localPosition = new Vector3(5.2f, 7.7f, 0f);
            Transform aimPoint = GetOrCreateChild(locationRoot, "DeloreanAimPoint");
            aimPoint.localPosition = new Vector3(5.2f, 4.35f, 0f);

            SpriteRenderer delorean = GetOrCreateRenderer(locationRoot, "DeloreanWithObrez");
            delorean.sprite = LoadSprite("delorean-obrez-color-linocut.png");
            delorean.transform.localPosition = hiddenPoint.localPosition;
            delorean.transform.localRotation = Quaternion.identity;
            delorean.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            delorean.sortingOrder = 120;
            delorean.gameObject.SetActive(false);

            IntroCutscene intro = FindInSceneComponent<IntroCutscene>(scene);
            if (intro == null)
                throw new InvalidOperationException("IntroCutscene was not found in Sandbox.");

            SerializedObject serializedIntro = new SerializedObject(intro);
            SetReference(serializedIntro, "deloreanRenderer", delorean);
            SetReference(serializedIntro, "deloreanHiddenPoint", hiddenPoint);
            SetReference(serializedIntro, "deloreanAimPoint", aimPoint);
            serializedIntro.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(backdrop);
            EditorUtility.SetDirty(coffin);
            EditorUtility.SetDirty(architecture);
            EditorUtility.SetDirty(delorean);
            EditorUtility.SetDirty(intro);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("Mausoleum color linocut location assembled in Sandbox. Press F2 in Play Mode to preview the intro.");
        }

        /// <summary>Entrypoint for CI/batch verification and a static composition preview.</summary>
        public static void BuildValidateAndCapture()
        {
            Build();
            ValidateScene();
            CapturePreview();
        }

        [MenuItem("Tools/Kommunisty/Validate Mausoleum color linocut")]
        public static void ValidateScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Transform stage = FindInScene(scene, "MausoleumIntroStage");
            Transform locationRoot = stage != null ? FindRecursive(stage, LocationRootName) : null;
            if (locationRoot == null)
                throw new InvalidOperationException("MausoleumLocationRoot is missing.");

            SpriteRenderer backdrop = RequireRenderer(locationRoot, "MausoleumBackdrop");
            SpriteRenderer coffin = RequireRenderer(locationRoot, "Coffin");
            SpriteRenderer architecture = RequireRenderer(locationRoot, "ArchitecturalGallery");
            SpriteRenderer delorean = RequireRenderer(locationRoot, "DeloreanWithObrez");
            if (backdrop.sprite == null || coffin.sprite == null || architecture.sprite == null || delorean.sprite == null)
                throw new InvalidOperationException("One or more Mausoleum production sprites are missing.");
            if (architecture.GetComponentInChildren<BoxCollider2D>(true) == null)
                throw new InvalidOperationException("Architectural platform collider is missing.");

            IntroCutscene intro = FindInSceneComponent<IntroCutscene>(scene);
            SerializedObject serializedIntro = intro != null ? new SerializedObject(intro) : null;
            if (serializedIntro == null
                || serializedIntro.FindProperty("deloreanRenderer").objectReferenceValue == null
                || serializedIntro.FindProperty("deloreanHiddenPoint").objectReferenceValue == null
                || serializedIntro.FindProperty("deloreanAimPoint").objectReferenceValue == null)
                throw new InvalidOperationException("IntroCutscene DeLorean references are missing.");

            Debug.Log("Mausoleum color linocut validation passed: background, catafalque, architectural platform, colliders and DeLorean intro references are present.");
        }

        [MenuItem("Tools/Kommunisty/Capture Mausoleum color linocut preview")]
        public static void CapturePreview()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Transform stage = FindInScene(scene, "MausoleumIntroStage");
            Transform delorean = stage != null ? FindRecursive(stage, "DeloreanWithObrez") : null;
            Transform aimPoint = stage != null ? FindRecursive(stage, "DeloreanAimPoint") : null;
            Transform obrezPickup = stage != null ? FindRecursive(stage, "ObrezPickup") : null;
            if (stage == null || delorean == null || aimPoint == null)
                throw new InvalidOperationException("Mausoleum preview objects are missing.");

            GameObject[] roots = scene.GetRootGameObjects();
            bool[] rootStates = new bool[roots.Length];
            for (int i = 0; i < roots.Length; i++)
            {
                rootStates[i] = roots[i].activeSelf;
                roots[i].SetActive(roots[i].transform == stage);
            }

            bool deloreanWasActive = delorean.gameObject.activeSelf;
            Vector3 deloreanPosition = delorean.position;
            bool obrezWasActive = obrezPickup != null && obrezPickup.gameObject.activeSelf;
            stage.gameObject.SetActive(true);
            delorean.position = aimPoint.position;
            delorean.gameObject.SetActive(true);
            if (obrezPickup != null) obrezPickup.gameObject.SetActive(false);

            GameObject cameraObject = new GameObject("MausoleumPreviewCamera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.4f;
            camera.transform.position = new Vector3(4.3f, 3f, -10f);
            camera.transform.rotation = Quaternion.identity;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.012f, 0.01f, 1f);

            RenderTexture target = new RenderTexture(1600, 900, 24);
            Texture2D image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string outputFolder = Path.Combine(repoRoot, "_ImportArt", "Previews");
            Directory.CreateDirectory(outputFolder);
            string outputPath = Path.Combine(outputFolder, "mausoleum-color-linocut-first-pass.png");
            File.WriteAllBytes(outputPath, image.EncodeToPNG());

            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraObject);

            delorean.position = deloreanPosition;
            delorean.gameObject.SetActive(deloreanWasActive);
            if (obrezPickup != null) obrezPickup.gameObject.SetActive(obrezWasActive);
            for (int i = 0; i < roots.Length; i++)
                roots[i].SetActive(rootStates[i]);

            Debug.Log("Mausoleum preview captured: " + outputPath);
        }

        static void ConfigureSprite(string fileName, float pixelsPerUnit, bool alpha)
        {
            string path = ArtFolder + fileName;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new FileNotFoundException("Texture importer was not found.", path);

            bool changed = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Single
                || Math.Abs(importer.spritePixelsPerUnit - pixelsPerUnit) > 0.01f
                || importer.mipmapEnabled
                || importer.maxTextureSize != 4096
                || importer.alphaIsTransparency != alpha;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = alpha;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (changed) importer.SaveAndReimport();
        }

        static Sprite LoadSprite(string fileName)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + fileName);
            if (sprite == null)
                throw new FileNotFoundException("Sprite was not imported.", ArtFolder + fileName);
            return sprite;
        }

        static void ConfigureArchitectureColliders(Transform architecture)
        {
            Transform top = GetOrCreateChild(architecture, "WalkableGalleryTop");
            top.localPosition = new Vector3(0f, 0.48f, 0f);
            BoxCollider2D topCollider = top.GetComponent<BoxCollider2D>();
            if (topCollider == null) topCollider = top.gameObject.AddComponent<BoxCollider2D>();
            topCollider.size = new Vector2(7.85f, 0.18f);
            topCollider.offset = Vector2.zero;

            Transform stairs = architecture.Find("WalkableStairs");
            if (stairs != null) UnityEngine.Object.DestroyImmediate(stairs.gameObject);
        }

        static void ConfigureActorStaging(Transform stage)
        {
            SetLocalPosition(stage, "OfficerStart", new Vector3(0.35f, 1.93f, 0f));
            SetLocalPosition(stage, "OfficerWakePoint", new Vector3(2.95f, 1.93f, 0f));
            SetLocalPosition(stage, "OfficerExitPoint", new Vector3(5.65f, 1.93f, 0f));
            SetLocalPosition(stage, "PlayerRiseStart", new Vector3(1.8f, 0.86f, 0f));
            SetLocalPosition(stage, "PlayerStandPoint", new Vector3(2.45f, 1f, 0f));
            SetLocalPosition(stage, "PlayerFollowPoint", new Vector3(5.15f, 1f, 0f));
            SetLocalPosition(stage, "ObrezPickup", new Vector3(4.85f, 1.15f, 0f));
            SetLocalPosition(stage, "Corpse", new Vector3(5.65f, 1.18f, 0f));
        }

        static void SetLocalPosition(Transform root, string name, Vector3 position)
        {
            Transform target = FindRecursive(root, name);
            if (target == null)
                throw new InvalidOperationException(name + " was not found in MausoleumIntroStage.");
            target.localPosition = position;
        }

        static void SetReference(SerializedObject target, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property == null)
                throw new MissingFieldException(target.targetObject.GetType().Name, propertyName);
            property.objectReferenceValue = value;
        }

        static SpriteRenderer RequireRenderer(Transform root, string name)
        {
            Transform found = FindRecursive(root, name);
            SpriteRenderer renderer = found != null ? found.GetComponent<SpriteRenderer>() : null;
            if (renderer == null)
                throw new InvalidOperationException(name + " SpriteRenderer was not found.");
            return renderer;
        }

        static SpriteRenderer GetOrCreateRenderer(Transform parent, string name)
        {
            Transform transform = GetOrCreateChild(parent, name);
            SpriteRenderer renderer = transform.GetComponent<SpriteRenderer>();
            return renderer != null ? renderer : transform.gameObject.AddComponent<SpriteRenderer>();
        }

        static Transform GetOrCreateChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            GameObject created = new GameObject(name);
            created.transform.SetParent(parent, false);
            return created.transform;
        }

        static Transform FindDirectChild(Transform root, string relativePath)
        {
            return root != null ? root.Find(relativePath) : null;
        }

        static Transform FindInScene(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform found = FindRecursive(root.transform, name);
                if (found != null) return found;
            }
            return null;
        }

        static T FindInSceneComponent<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        static Transform FindRecursive(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindRecursive(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
